using Fusion;
using Game.Scripts.Battle;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// What the workbench (F2) asks of the server: tuning of the game's feel and the state of the player's own adventurer.
    public sealed partial class PlayerSessionComponent
    {
        /// Open in the hub, in Dungeon Test and anywhere in the editor or a development build; a real run is not to be cheated in.
        public bool IsWorkbenchAllowed
        {
            get
            {
                MatchComponent match = DungeonContext.Instance != null ? DungeonContext.Instance.Match : null;

                return State == SessionState.Lobby || Debug.isDebugBuild || (match != null && match.IsTest);
            }
        }

        /// The gear the adventurer wears right now: in the hub the body copies the kit, on a run it has its own.
        public InventoryComponent WornInventory => State == SessionState.Lobby ? _kit : Adventurer != null ? Adventurer.Inventory : null;

        /// Damage leaves the adventurer at one health.
        [Networked]
        public NetworkBool IsImmortal { get; private set; }

        /// What the workbench put into each slot: it is thrown away when replaced, the player's own gear is not.
        private readonly ItemStack[] _benchGear = new ItemStack[InventoryComponent.EquipmentCapacity];

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcTuneFeel(short parameter, float value)
        {
            if (IsWorkbenchAllowed)
                RpcFeelTuned(parameter, value);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RpcFeelTuned(short parameter, float value)
        {
            DungeonContext.Instance.Feel.Set(parameter, value);
        }

        /// Puts any item that fits the slot on the adventurer, whatever the class; no item takes off what is there.
        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcWear(EquipSlot slot, short itemId, ItemRarity rarity)
        {
            InventoryComponent inventory = WornInventory;

            if (!IsWorkbenchAllowed || inventory == null || slot >= EquipSlot.Map)
                return;

            ItemConfig item = inventory.Database.Get(itemId);
            int cells = item is PouchItemConfig pouch ? pouch.Cells : 0;

            if (item != null && !item.CanEquip(slot) || !inventory.CanTakeOff(slot, cells) || !TakeOff(inventory, slot))
                return;

            // A two-handed weapon needs both hands of its set.
            EquipSlot other = slot is EquipSlot.Weapon1Main or EquipSlot.Weapon2Main ? slot + 1 : slot is EquipSlot.Weapon1Off or EquipSlot.Weapon2Off ? slot - 1 : slot;
            bool isTwoHanded = item is WeaponItemConfig { IsTwoHanded: true } || (item != null && inventory.IsSlotBlocked(slot));

            if (item == null || (isTwoHanded && !TakeOff(inventory, other)))
                return;

            bool hasAffixes = item.CanRollRarity && rarity > ItemRarity.Common;
            ItemStack stack = ItemStack.Create(item, item.MaxStack, rarity, hasAffixes ? Random.Range(1, ushort.MaxValue + 1) : 0);
            _benchGear[(int)slot] = stack;
            inventory.SetEquipment(slot, stack);

            if (item is WeaponItemConfig { Ammo: { Length: > 0 } ammo } && inventory.CountOf(ammo[0].Id) == 0)
                inventory.TryAdd(ItemStack.Create(ammo[0], ammo[0].MaxStack, ammo[0].BaseRarity));
        }

        /// Any perks of the class, learned or not and past the slots of the level; an unlearned one works at its full rank.
        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcSetPerks(int mask)
        {
            if (!IsWorkbenchAllowed)
                return;

            ClassConfig config = Class;

            for (int i = 0; i < config.Perks.Length; i++)
            {
                if ((mask & (1 << i)) == 0 || ClassConfig.RankOf(PerkRanks, i) > 0)
                    continue;

                int node = config.FindNode(TreeNodeKind.Perk, i);
                int rank = Mathf.Clamp(node >= 0 ? config.Tree[node].Ranks : 1, 1, (1 << ClassConfig.RankBits) - 1);
                PerkRanks |= (long)rank << (i * ClassConfig.RankBits);
            }

            PerkMask = mask;

            // The hub gives a new build a new body by itself; on a run the body stays.
            if (State != SessionState.Lobby && Adventurer != null)
                Adventurer.SetPerks(PerkMask, PerkRanks);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcHeal()
        {
            if (IsWorkbenchAllowed && Adventurer != null)
                Adventurer.Fighter.Health.Restore(Adventurer.Fighter.Health.MaxHealth);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcSetImmortal(NetworkBool isImmortal)
        {
            if (!IsWorkbenchAllowed)
                return;

            IsImmortal = isImmortal;

            if (State == SessionState.InDungeon && Adventurer != null)
                ApplyImmortality(Adventurer);
        }

        private void ApplyImmortality(AdventurerComponent adventurer)
        {
            adventurer.Fighter.Health.SetFloor(IsImmortal ? 1 : 0);
        }

        /// The player's own gear goes to the stash in the hub and into the bag, or on the floor, on a run. False: there is no room for it.
        private bool TakeOff(InventoryComponent inventory, EquipSlot slot)
        {
            ItemStack stack = inventory.GetEquipped(slot);
            ItemStack bench = _benchGear[(int)slot];
            _benchGear[(int)slot] = default;

            if (stack.IsEmpty)
                return true;

            bool isBenchGear = stack.ItemId == bench.ItemId && stack.Rarity == bench.Rarity && stack.Seed == bench.Seed;

            if (!isBenchGear && State == SessionState.Lobby && !AddToStash(stack))
                return false;

            inventory.SetEquipment(slot, default);

            if (!isBenchGear && State != SessionState.Lobby && !inventory.TryAdd(stack))
                ((InventoryActionsComponent.IOwner)Adventurer).OnDropItem(stack);

            return true;
        }
    }
}
