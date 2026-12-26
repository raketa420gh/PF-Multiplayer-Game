using System;
using System.Collections.Generic;
using System.Linq;
using Fusion;
using Game.Scripts.Battle;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    public enum SessionState : byte
    {
        Lobby,
        InDungeon,
        Dead,
        Extracted,
        /// Went down a way to the next floor: the owner leaves for that floor's session.
        Descending
    }

    /// Per-player object of a scene session: class, level, kit and stash. The hub edits them, the dungeon takes the kit
    /// in and hands the run result back; the owner's PlayerPrefs carry everything between the scenes.
    public sealed partial class PlayerSessionComponent : NetworkBehaviour, InventoryActionsComponent.IOwner
    {
        public const byte LoadKit = 0;
        /// Stash pages load as kinds LoadStash … LoadStash + StashPages - 1.
        public const byte LoadStash = 1;
        public const int StashPages = 3;
        /// Pages the player may use; the rest are shown locked.
        public const int OpenStashPages = 3;
        /// The last page is shared by every character of the account; the ones before it belong to the character.
        public const int SharedStashPage = 2;
        /// Skill slot left empty (Q or E binds nothing).
        public const byte NoSkill = byte.MaxValue;

        public event Action OnStateChanged;

        public InventoryComponent Kit => _kit;
        public InventoryComponent Stash => _stashes[0];
        public IReadOnlyList<InventoryComponent> Stashes => _stashes;
        public InventoryActionsComponent Actions => _actions;
        public string DisplayName => Name.ToString();
        public ClassConfig Class => FindClass(ClassId);
        public MerchantConfig[] Merchants => _merchants;
        public ItemConfig Currency => _currency;
        /// Coins the player can pay with: every open stash page and the kit bag together.
        public int Coins
        {
            get
            {
                int coins = _kit.CountCoins(_currency.Id);

                foreach (InventoryComponent stash in OpenStashes)
                    coins += stash.CountCoins(_currency.Id);

                return coins;
            }
        }

        public AdventurerComponent Adventurer => Runner != null && Runner.TryFindBehaviour(AdventurerId, out NetworkBehaviour b) ? b as AdventurerComponent : null;

        [Networked]
        public SessionState State { get; private set; }

        [Networked]
        public byte ClassId { get; private set; }

        [Networked]
        public int Level { get; private set; }

        [Networked]
        public int Experience { get; private set; }

        [Networked]
        public NetworkString<_32> Name { get; private set; }

        [Networked]
        public NetworkBehaviourId AdventurerId { get; private set; }

        /// Party the player entered the dungeon with (AdventurerComponent.Team); it outlives the body, so the fallen one's
        /// soul heart is known to its allies.
        [Networked]
        public int Team { get; private set; }

        [Networked]
        public int LastRunValue { get; private set; }

        [Networked]
        public int LastRunKills { get; private set; }

        [Networked]
        public int LastRunExperience { get; private set; }

        [Networked]
        public NetworkBool HasLoadedKit { get; private set; }

        [Networked]
        public HubArrival HubArrival { get; private set; }

        [Networked]
        public byte NextFloor { get; private set; }

        [Networked]
        public int CarriedHealth { get; private set; }

        /// What the adventurer brought from the floor above; null for a fresh run. Server only.
        public FloorTransfer.Carry Arrival => _arrival;

        [Networked]
        public byte SkillA { get; private set; }

        [Networked]
        public byte SkillB { get; private set; } = 1;

        [Networked]
        public int PerkMask { get; private set; } = 1;

        [Networked]
        public long SpellLayout { get; private set; } = ClassConfig.DefaultSpellLayout;

        /// Ranks of the learned perks, skills and spells (ClassConfig.EntryRanks) and the weapons the tree opened, derived from the tree.
        [Networked]
        public long PerkRanks { get; private set; }

        [Networked]
        public long SkillRanks { get; private set; }

        [Networked]
        public long SpellRanks { get; private set; }

        [Networked]
        public int WeaponMask { get; private set; }

        /// Changes whenever a rank does, for the views.
        [Networked]
        public int TreeVersion { get; private set; }

        /// Rank of every node of the class tree; a copy, refilled on every read.
        public byte[] TreeRanks
        {
            get
            {
                for (int i = 0; i < _treeCopy.Length; i++)
                    _treeCopy[i] = _tree[i];

                return _treeCopy;
            }
        }

        private IEnumerable<InventoryComponent> OpenStashes => _stashes.Take(OpenStashPages);

        [SerializeField]
        private InventoryComponent _kit;

        [SerializeField]
        private InventoryComponent[] _stashes = Array.Empty<InventoryComponent>();

        [SerializeField]
        private InventoryActionsComponent _actions;

        [SerializeField]
        private ClassConfig[] _classes;

        [SerializeField]
        private DungeonConfig _config;

        [SerializeField]
        private MerchantConfig[] _merchants = Array.Empty<MerchantConfig>();

        [SerializeField]
        private ItemConfig _currency;

        [SerializeField, Tooltip("Coins a player without a single one finds in the stash on entering a scene")]
        private int _pityCoins = 10;

        [Networked, Capacity(AdventurerComponent.AbilityCapacity)]
        private NetworkArray<byte> _carriedCharges => default;

        [Networked, Capacity(ClassConfig.TreeCapacity)]
        private NetworkArray<byte> _tree => default;

        private readonly byte[] _treeCopy = new byte[ClassConfig.TreeCapacity];

        private readonly byte[][][] _loadChunks = new byte[LoadStash + StashPages][][];
        private readonly byte[] _loadBuffer = new byte[InventoryComponent.Capacity * ItemStack.ByteSize * 2];
        private int _loadedChunks;
        private int _loadTarget;
        private SessionState _renderedState;
        private int _savedKitVersion = -1;
        private readonly int[] _savedStashVersions = { -1, -1, -1, -1 };
        private FloorTransfer.Carry _arrival;
        private bool _isDescending;

        public override void Spawned()
        {
            _actions.SetOwner(this);
            _renderedState = State;

            if (HasStateAuthority)
            {
                Level = Mathf.Max(1, Level);
                Name = "Player " + Object.InputAuthority.PlayerId;
            }

            if (!HasInputAuthority)
                return;

            if (DungeonContext.Instance != null)
                DungeonContext.Instance.SetLocalSession(this);

            FloorTransfer.Carry carry = FloorTransfer.Take();

            // Ahead of the kit: the dungeon spawns the adventurer as soon as the kit is in, with what came from above.
            if (carry != null)
                RpcArrive(carry.Floor, carry.Health, carry.Kills, carry.Experience, carry.Charges);

            if (NetworkLaunch.Arrival != HubArrival.Home)
            {
                RpcSetHubArrival(NetworkLaunch.Arrival);
                NetworkLaunch.Arrival = HubArrival.Home;
            }

            RpcSetProfile(StashService.LoadLevel(), StashService.LoadExperience(), StashService.LoadClass(), StashService.LoadName());
            RpcSetBuild(StashService.LoadTree(), StashService.LoadSkillA(), StashService.LoadSkillB(), StashService.LoadPerkMask(), StashService.LoadSpellLayout());
            SendInventory(LoadKit, StashService.LoadKit());

            for (int page = 0; page < StashPages; page++)
                SendInventory((byte)(LoadStash + page), StashService.LoadStash(page));
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (DungeonContext.Instance != null && DungeonContext.Instance.LocalSession == this)
                DungeonContext.Instance.SetLocalSession(null);
        }

        public override void Render()
        {
            if (_renderedState != State)
            {
                _renderedState = State;
                OnStateChanged?.Invoke();
            }

            // Inside the dungeon the kit is at stake: it is written back only when the run ends, emptied, extracted or carried down.
            if (State != SessionState.InDungeon)
                SaveLocal();

            if (State != SessionState.Descending || !HasInputAuthority || _isDescending)
                return;

            _isDescending = true;
            byte[] charges = new byte[_carriedCharges.Length];

            for (int i = 0; i < charges.Length; i++)
                charges[i] = _carriedCharges[i];

            FloorTransfer.Descend(Runner, new FloorTransfer.Carry(NextFloor, CarriedHealth, LastRunKills, LastRunExperience, charges));
        }

        /// The session of the player a soul heart belongs to (ItemStack.Seed keeps the PlayerId); null once the player has left.
        public static PlayerSessionComponent Find(NetworkRunner runner, int playerId)
        {
            foreach (PlayerRef player in runner.ActivePlayers)
            {
                if (player.PlayerId == playerId && runner.TryGetPlayerObject(player, out NetworkObject session))
                    return session.GetComponent<PlayerSessionComponent>();
            }

            return null;
        }

        /// A living adventurer of the party, who may carry the fallen one's soul heart to an altar; null for a lone or wiped party.
        public AdventurerComponent FindLivingAlly()
        {
            foreach (FighterComponent fighter in FighterComponent.All)
            {
                if (fighter != null && fighter.TryGetComponent(out AdventurerComponent ally) && ally.State == AdventurerState.Alive && ally.Team == Team)
                    return ally;
            }

            return null;
        }

        /// Stores the kit, stash, profile and build of the local player; they are what the next scene loads.
        public void SaveLocal()
        {
            if (!HasInputAuthority || !HasLoadedKit || DungeonContext.Instance == null)
                return;

            if (_savedKitVersion != _kit.Version)
            {
                _savedKitVersion = _kit.Version;
                StashService.SaveKit(_kit);
            }

            for (int page = 0; page < _stashes.Length; page++)
            {
                if (_savedStashVersions[page] == _stashes[page].Version)
                    continue;

                _savedStashVersions[page] = _stashes[page].Version;
                StashService.SaveStash(page, _stashes[page]);
            }

            StashService.SaveProfile(Level, Experience, ClassId, DisplayName);
            StashService.SaveBuild(SkillA, SkillB, PerkMask, SpellLayout, TreeRanks);
        }

        /// Nobody descends naked: an empty kit is replaced by the starting one; what is carried down from above stays as it is.
        public void EnsureKit()
        {
            if (_arrival == null && _kit.CountItems() == 0 && _kit.GetEquipped(EquipSlot.Weapon1Main).IsEmpty)
                GiveDefaultKit();
        }

        public void OnDied(AdventurerComponent adventurer)
        {
            // Only a run puts the kit at stake.
            if (State != SessionState.InDungeon)
                return;

            LastRunValue = 0;
            LastRunKills = adventurer.Kills;
            LastRunExperience = adventurer.RunExperience;
            _kit.Clear();
            State = SessionState.Dead;
            AdventurerId = default;
        }

        public void OnExtracted(AdventurerComponent adventurer)
        {
            LastRunValue = adventurer.Inventory.TotalValue();
            LastRunKills = adventurer.Kills;
            LastRunExperience = adventurer.RunExperience + 5;
            AddExperience(5);
            _kit.CopyFrom(adventurer.Inventory);
            DropSoulHearts();
            ResetMap();
            State = SessionState.Extracted;
            AdventurerId = default;
        }

        /// Down the way to the next floor: the kit is handed back like after an escape and the owner takes it to the deeper session.
        public void OnDescended(AdventurerComponent adventurer)
        {
            LastRunKills = adventurer.Kills;
            LastRunExperience = adventurer.RunExperience;
            NextFloor = (byte)(adventurer.Floor + 1);
            CarriedHealth = adventurer.Fighter.Health.CurrentHealth;

            for (int i = 0; i < _carriedCharges.Length; i++)
                _carriedCharges.Set(i, (byte)adventurer.GetCharges(i));

            _kit.CopyFrom(adventurer.Inventory);
            DropSoulHearts();
            State = SessionState.Descending;
            AdventurerId = default;
        }

        /// Hub: the body the player walks the settlement with; the session stays in the lobby state, the kit is not at stake.
        public void SetAdventurer(AdventurerComponent adventurer)
        {
            AdventurerId = adventurer.Id;
        }

        /// A fresh body in the dungeon: at the start of a run and when an altar of resurrection raises the fallen.
        public void OnAdventurerSpawned(AdventurerComponent adventurer)
        {
            AdventurerId = adventurer.Id;
            Team = adventurer.Team;
            State = SessionState.InDungeon;
            ApplyImmortality(adventurer);
        }

        public void AddExperience(int amount)
        {
            Experience += amount;

            while (Level < _config.MaxLevel && Experience >= _config.ExperienceForLevel(Level))
            {
                Experience -= _config.ExperienceForLevel(Level);
                Level++;
            }
        }

        /// Dev: the character jumps to the level cap from the hub.
        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcMaxLevel()
        {
            if (State != SessionState.Lobby)
                return;

            Level = _config.MaxLevel;
            Experience = 0;
        }

        /// The leader registers the party for a dungeon queue (alone it is a party of one); a solo queue takes nobody along.
        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcQueue(QueueMode mode)
        {
            int size = Runner.ActivePlayers.Count();

            if (Object.InputAuthority == Runner.LocalPlayer && (mode != QueueMode.Solo || size == 1))
                RpcDepart(mode, (byte)size);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RpcDepart(QueueMode mode, byte size)
        {
            PartyService.Depart(Runner, mode, size, HasInputAuthority);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcSelectClass(byte classId)
        {
            if (State != SessionState.Lobby || ClassId == classId)
                return;

            ClassId = classId;
            SetTree(new byte[ClassConfig.TreeCapacity]);
            SkillA = 0;
            SkillB = 1;
            PerkMask = 1;
            SpellLayout = ClassConfig.DefaultSpellLayout;
            FitBuild();
            StoreKit();
            GiveDefaultKit();
        }

        /// Spends a point on the next rank of a tree node; what the node teaches joins the pools at once.
        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcLearnNode(byte node)
        {
            byte[] ranks = TreeRanks;

            if (State != SessionState.Lobby || node >= Class.Tree.Length || !Class.CanLearn(ranks, node, Level))
                return;

            ranks[node]++;
            SetTree(ranks);
            FitBuild();
        }

        /// Takes a rank back, the point returns; a perk, skill or spell no longer learned leaves the build.
        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcForgetNode(byte node)
        {
            byte[] ranks = TreeRanks;

            if (State != SessionState.Lobby || node >= Class.Tree.Length || !Class.CanForget(ranks, node))
                return;

            ranks[node]--;
            SetTree(ranks);
            FitBuild();
        }

        /// Every point back at once.
        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcResetTree()
        {
            if (State != SessionState.Lobby)
                return;

            SetTree(new byte[ClassConfig.TreeCapacity]);
            FitBuild();
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcSelectSkill(byte slot, byte index)
        {
            if (State != SessionState.Lobby || slot >= ClassConfig.SkillSlotCountForLevel(Level) || (index != NoSkill && !Class.IsSkillAvailable(index, SkillRanks)))
                return;

            if (index == NoSkill)
            {
                if (slot == 0)
                    SkillA = NoSkill;
                else
                    SkillB = NoSkill;

                return;
            }

            bool isShared = IsSharedSkill(Class, index);

            if (slot == 0)
            {
                if (SkillB == index && !isShared)
                    SkillB = SkillA;

                SkillA = index;
            }
            else
            {
                if (SkillA == index && !isShared)
                    SkillA = SkillB;

                SkillB = index;
            }
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcTogglePerk(byte index)
        {
            if (State != SessionState.Lobby || index >= Class.Perks.Length || (Class.AvailablePerkMask(PerkRanks) & (1 << index)) == 0)
                return;

            int bit = 1 << index;

            if ((PerkMask & bit) != 0)
            {
                PerkMask &= ~bit;

                return;
            }

            if (CountBits(PerkMask) >= ClassConfig.PerkCountForLevel(Level))
                return;

            PerkMask |= bit;
        }

        /// Toggles a spell in one of the two spell wheels: it leaves the wheel it sits in or takes the first free slot of the other.
        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcToggleSpell(byte wheel, byte index)
        {
            if (State != SessionState.Lobby || wheel >= ClassConfig.WheelCount || !Class.HasSpellWheels || !Class.IsSpellAvailable(index, SpellRanks))
                return;

            int slot = ClassConfig.FindSlot(SpellLayout, index);
            int free = ClassConfig.FindSlot(SpellLayout, -1, wheel * ClassConfig.SpellWheelSize, ClassConfig.SpellWheelSize);
            bool isInWheel = slot >= 0 && slot / ClassConfig.SpellWheelSize == wheel;

            if (!isInWheel && free < 0)
                return;

            long layout = slot >= 0 ? ClassConfig.SetSlotSpell(SpellLayout, slot, -1) : SpellLayout;
            SpellLayout = isInWheel ? layout : ClassConfig.SetSlotSpell(layout, free, index);
        }

        /// A spell dropped on a wheel slot takes it; the spell the slot held moves to the place the dropped one left, or out of the wheels.
        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcPlaceSpell(byte slot, byte index)
        {
            if (State != SessionState.Lobby || slot >= ClassConfig.SlotCount || !Class.HasSpellWheels || !Class.IsSpellAvailable(index, SpellRanks))
                return;

            int from = ClassConfig.FindSlot(SpellLayout, index);
            long layout = from >= 0 ? ClassConfig.SetSlotSpell(SpellLayout, from, ClassConfig.GetSlotSpell(SpellLayout, slot)) : SpellLayout;
            SpellLayout = ClassConfig.SetSlotSpell(layout, slot, index);
        }

        /// Buys one ware (a full stack of stackables) into the stash; coins leave the stash first, then the kit bag.
        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcBuy(byte merchantIndex, short itemId)
        {
            if (State != SessionState.Lobby || merchantIndex >= _merchants.Length)
                return;

            MerchantConfig merchant = _merchants[merchantIndex];
            ItemConfig item = _kit.Database.Get(itemId);

            if (item == null || !merchant.Sells(item) || Coins < merchant.Price || !AddToStash(ItemStack.Create(item, item.MaxStack, merchant.Rarity)))
                return;

            int left = merchant.Price;

            foreach (InventoryComponent stash in OpenStashes)
                left -= stash.RemoveCoins(_currency.Id, left);

            _kit.RemoveCoins(_currency.Id, left);
        }

        /// Sells a bag item of the kit or of a stash page to the merchants; the coins go into the stash.
        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcSell(NetworkBehaviourId source, int index)
        {
            if (State != SessionState.Lobby || !Runner.TryFindBehaviour(source, out NetworkBehaviour behaviour) || behaviour is not InventoryComponent from
                || (from != _kit && !IsOpenStash(from)))
                return;

            ItemStack stack = from.Bag[index];

            if (CanSell(stack) && (from != _kit || HasRoomInStash(_currency)))
                GiveCoins(DungeonFormulas.SellPrice(from.GetConfig(from.RemoveAt(index)), stack));
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcSellEquipped(EquipSlot slot)
        {
            ItemStack stack = _kit.GetEquipped(slot);

            if (State != SessionState.Lobby || !CanSell(stack) || !HasRoomInStash(_currency) || !_kit.CanTakeOff(slot))
                return;

            _kit.SetEquipment(slot, default);
            GiveCoins(DungeonFormulas.SellPrice(_kit.GetConfig(stack), stack));
        }

        /// Coins themselves are not for sale, nor a coin purse with coins still inside, nor the map.
        public bool CanSell(in ItemStack stack)
        {
            return !stack.IsEmpty && !stack.IsHidden && stack.ItemId != _currency.Id && _kit.GetConfig(stack) != null && _kit.PurseCoins(stack) == 0
                && !_kit.Database.IsMap(stack);
        }

        public bool HasRoomInStash(ItemConfig item)
        {
            return Array.Exists(_stashes, stash => IsOpenStash(stash) && stash.HasRoom(item));
        }

        /// Puts a stack on the first page with a free spot for it, so a stack is never split over pages.
        public bool AddToStash(ItemStack stack)
        {
            ItemConfig config = _kit.GetConfig(stack);

            foreach (InventoryComponent stash in OpenStashes)
            {
                if (config != null && stash.HasRoom(config) && stash.TryAdd(stack))
                    return true;
            }

            return false;
        }

        /// Coins fill the stash's coin purses first, the rest lands as loose stacks.
        private void GiveCoins(int amount)
        {
            foreach (InventoryComponent stash in OpenStashes)
                amount -= stash.AddCoins(_currency.Id, amount);

            while (amount > 0)
            {
                int count = Mathf.Min(amount, _currency.MaxStack);

                if (!AddToStash(ItemStack.Create(_currency, count, _currency.BaseRarity)))
                    return;

                amount -= count;
            }
        }

        /// A soul heart is of use only by an altar of its dungeon: none is carried out.
        private void DropSoulHearts()
        {
            for (int index = _kit.FindSoulHeart(); index >= 0; index = _kit.FindSoulHeart(index))
                _kit.RemoveAt(index);
        }

        /// Every character has a map, always in its slot. Out of a run it is a blank sheet again: what the last run charted is
        /// not kept (the item reads "not charted").
        private void ResetMap()
        {
            MapItemConfig map = _kit.Database.Map;

            if (map != null)
                _kit.SetEquipment(EquipSlot.Map, ItemStack.Create(map, 1, map.BaseRarity));
        }

        /// Everything the kit carries but the map goes into the stash pages, grid positions of the kit ignored.
        private void StoreKit()
        {
            for (int i = 0; i < InventoryComponent.Capacity; i++)
            {
                if (!_kit.Bag[i].IsEmpty)
                    AddToStash(_kit.Bag[i]);
            }

            for (int i = 0; i < InventoryComponent.EquipmentCapacity; i++)
            {
                if (!_kit.Equipment[i].IsEmpty && i != (int)EquipSlot.Map)
                    AddToStash(_kit.Equipment[i]);
            }
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RpcSetBuild(byte[] tree, byte skillA, byte skillB, int perkMask, long spellLayout)
        {
            byte[] ranks = new byte[ClassConfig.TreeCapacity];
            Array.Copy(tree, ranks, Mathf.Min(tree.Length, ranks.Length));
            SetTree(ranks);
            SkillA = skillA;
            SkillB = skillB;
            PerkMask = perkMask;
            SpellLayout = spellLayout;
            FitBuild();
        }

        private void SetTree(byte[] ranks)
        {
            for (int i = 0; i < ranks.Length && i < _tree.Length; i++)
                _tree.Set(i, ranks[i]);

            TreeVersion++;
        }

        /// Keeps only what the class tree taught: a build saved for another class or an older tree may name perks that would take up
        /// slots unseen; a skill slot left empty takes the first free skill there is.
        private void FitBuild()
        {
            ClassConfig config = Class;
            byte[] ranks = TreeRanks;
            config.FitTree(ranks, Level);
            SetTree(ranks);
            PerkRanks = config.EntryRanks(ranks, TreeNodeKind.Perk);
            SkillRanks = config.EntryRanks(ranks, TreeNodeKind.Skill);
            SpellRanks = config.EntryRanks(ranks, TreeNodeKind.Spell);
            WeaponMask = config.WeaponMask(ranks);
            PerkMask = KeepBits(PerkMask & config.AvailablePerkMask(PerkRanks), ClassConfig.PerkCountForLevel(Level));
            FitSpells(config);

            // A slot emptied on purpose stays empty; a locked one is always empty.
            if (SkillA != NoSkill && !config.IsSkillAvailable(SkillA, SkillRanks))
                SkillA = FreeSkill(config, SkillB);

            if (ClassConfig.SkillSlotCountForLevel(Level) < 2)
                SkillB = NoSkill;
            else if (SkillB != NoSkill && (!config.IsSkillAvailable(SkillB, SkillRanks) || (SkillB == SkillA && !IsSharedSkill(config, SkillA))))
                SkillB = FreeSkill(config, SkillA);
        }

        /// The lowest count set bits of the value.
        private static int KeepBits(int value, int count)
        {
            int kept = 0;

            for (int bit = 0; bit < 32 && count > 0; bit++)
            {
                if ((value & (1 << bit)) == 0)
                    continue;

                kept |= 1 << bit;
                count--;
            }

            return kept;
        }

        /// Slots keep only spells of the class and subclass, each once; free places of the first wheel then take the spells that sit
        /// in no wheel yet, so a new subclass starts with its own.
        private void FitSpells(ClassConfig config)
        {
            long layout = 0;

            for (int slot = 0; config.HasSpellWheels && slot < ClassConfig.SlotCount; slot++)
            {
                int spell = ClassConfig.GetSlotSpell(SpellLayout, slot);

                if (config.IsSpellAvailable(spell, SpellRanks) && ClassConfig.FindSlot(layout, spell) < 0)
                    layout = ClassConfig.SetSlotSpell(layout, slot, spell);
            }

            for (int i = 0; config.HasSpellWheels && i < config.Spells.Length; i++)
            {
                int free = ClassConfig.FindSlot(layout, -1, 0, ClassConfig.SpellWheelSize);

                if (free >= 0 && config.IsSpellAvailable(i, SpellRanks) && ClassConfig.FindSlot(layout, i) < 0)
                    layout = ClassConfig.SetSlotSpell(layout, free, i);
            }

            SpellLayout = layout;
        }

        private bool IsOpenStash(InventoryComponent inventory)
        {
            int page = Array.IndexOf(_stashes, inventory);

            return page >= 0 && page < OpenStashPages;
        }

        /// A spell memory with no wheel of its own may sit in both skill slots: each opens its wheel.
        private static bool IsSharedSkill(ClassConfig config, int skill)
        {
            return skill < config.Skills.Length && config.Skills[skill].IsSlotMemory;
        }

        private byte FreeSkill(ClassConfig config, int taken)
        {
            for (int i = 0; i < config.Skills.Length; i++)
            {
                if (i != taken && config.IsSkillAvailable(i, SkillRanks))
                    return (byte)i;
            }

            return 0;
        }

        private static int CountBits(int value)
        {
            int count = 0;

            for (uint bits = (uint)value; bits != 0; bits >>= 1)
                count += (int)(bits & 1);

            return count;
        }

        /// Dungeon Test: calls a monster of DungeonDirector.TestMonsters in front of the adventurer; an index past the list clears them.
        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcSpawnTestMonster(byte index)
        {
            DungeonContext.Instance.Director.SpawnTestMonster(index, Adventurer);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcResetKit()
        {
            if (State != SessionState.Lobby)
                return;

            GiveDefaultKit();
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RpcSetHubArrival(HubArrival arrival)
        {
            HubArrival = arrival;
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RpcArrive(byte floor, int health, int kills, int experience, byte[] charges)
        {
            if (State == SessionState.Lobby)
                _arrival = new FloorTransfer.Carry(floor, health, kills, experience, charges);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RpcSetProfile(int level, int experience, byte classId, string name)
        {
            Level = Mathf.Clamp(level, 1, _config.MaxLevel);
            Experience = Mathf.Max(0, experience);
            ClassId = classId;

            if (!string.IsNullOrWhiteSpace(name))
                Name = name;
        }

        private void GiveDefaultKit()
        {
            ClassConfig config = Class;
            _kit.Clear();

            foreach (StartingItem entry in config.StartingKit)
            {
                if (entry.Item == null)
                    continue;

                ItemStack stack = ItemStack.Create(entry.Item, entry.Count, entry.Item.BaseRarity);

                if (entry.IsEquipped)
                    _kit.SetEquipment(entry.Slot, stack);
                else
                    _kit.TryAdd(stack);
            }

            ResetMap();
            HasLoadedKit = true;
        }

        private void SendInventory(byte kind, byte[] data)
        {
            _actions.SendLoad(kind, data ?? Array.Empty<byte>());
        }

        private ClassConfig FindClass(int id)
        {
            foreach (ClassConfig config in _classes)
            {
                if (config.Id == id)
                    return config;
            }

            return _classes[0];
        }

        bool InventoryActionsComponent.IOwner.CanEquip(ItemConfig item, EquipSlot slot)
        {
            ClassConfig config = Class;

            return item switch
            {
                WeaponItemConfig weapon => weapon.Fits(config, WeaponMask) || config.HasPerkEffect(PerkMask, PerkEffect.AnyWeapon),
                ArmorItemConfig armor => armor.Fits(config, config.HasPerkEffect(PerkMask, PerkEffect.PlateWear), WeaponMask),
                _ => true
            };
        }

        bool InventoryActionsComponent.IOwner.CanAccess(InventoryComponent other)
        {
            return IsOpenStash(other) && State == SessionState.Lobby;
        }

        bool InventoryActionsComponent.IOwner.CanTake(in ItemStack stack)
        {
            return true;
        }

        void InventoryActionsComponent.IOwner.OnStealMap(InventoryComponent from, ItemStack map)
        {
        }

        void InventoryActionsComponent.IOwner.OnUseItem(InventoryComponent source, int bagIndex)
        {
        }

        void InventoryActionsComponent.IOwner.OnDropItem(ItemStack stack)
        {
            AddToStash(stack);
        }

        void InventoryActionsComponent.IOwner.OnLoadChunk(byte kind, byte chunk, byte chunkCount, byte[] data)
        {
            if (kind >= LoadStash + _stashes.Length)
                return;

            if (_loadTarget != kind || _loadChunks[kind] == null || _loadChunks[kind].Length != chunkCount)
            {
                _loadChunks[kind] = new byte[chunkCount][];
                _loadTarget = kind;
                _loadedChunks = 0;
            }

            if (_loadChunks[kind][chunk] == null)
                _loadedChunks++;

            _loadChunks[kind][chunk] = data;

            if (_loadedChunks < chunkCount)
                return;

            int offset = 0;

            foreach (byte[] part in _loadChunks[kind])
            {
                Array.Copy(part, 0, _loadBuffer, offset, part.Length);
                offset += part.Length;
            }

            InventoryComponent target = kind == LoadKit ? _kit : _stashes[kind - LoadStash];
            StashService.Deserialize(target, _loadBuffer, offset);
            _loadChunks[kind] = null;

            if (kind == LoadKit)
            {
                if (offset == 0)
                    GiveDefaultKit();
                else
                    HasLoadedKit = true;

                // A kit carried down from the floor above keeps its map as it is, stolen or not; any other gets a blank one.
                if (_arrival == null)
                    ResetMap();
            }
            else if (kind == LoadStash + _stashes.Length - 1 && Coins == 0)
            {
                // The stash pages arrive after the kit, the last one last: a broke player still gets a few coins for the merchants.
                AddToStash(ItemStack.Create(_currency, _pityCoins, _currency.BaseRarity));
            }
        }
    }
}
