using System;
using Fusion;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// Client requests for moving, equipping, using and dropping items. Validated and applied on the state authority.
    public sealed class InventoryActionsComponent : NetworkBehaviour
    {
        public interface IOwner
        {
            bool CanEquip(ItemConfig item, EquipSlot slot);
            bool CanAccess(InventoryComponent other);
            /// Whether the owner may take the stack out of another inventory: a soul heart is given only to the fallen one's party.
            bool CanTake(in ItemStack stack);
            /// The map was taken out of the slot of another inventory (the body of a fallen adventurer) and is gone from there.
            void OnStealMap(InventoryComponent from, ItemStack map);
            void OnUseItem(InventoryComponent source, int bagIndex);
            void OnDropItem(ItemStack stack);
            void OnLoadChunk(byte kind, byte chunk, byte chunkCount, byte[] data);
        }

        public const int ChunkItems = 16;

        public InventoryComponent Inventory => _inventory;

        [SerializeField]
        private InventoryComponent _inventory;

        private IOwner _owner;

        public void SetOwner(IOwner owner)
        {
            _owner = owner;
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcMove(NetworkBehaviourId source, int fromIndex, NetworkBehaviourId target, int x, int y)
        {
            if (!TryResolve(source, out InventoryComponent from) || !TryResolve(target, out InventoryComponent to))
                return;

            ItemStack stack = from.Bag[fromIndex];
            ItemConfig config = from.GetConfig(stack);

            if (config == null || IsLocked(from, stack))
                return;

            int occupied = to.FindBagIndexAt(x, y);

            if (from == to && occupied == fromIndex)
                occupied = -1;

            if (occupied >= 0)
            {
                ItemStack other = to.Bag[occupied];

                if (IsLocked(to, other))
                    return;

                // Coins dropped on a coin purse go inside, as many as fit.
                TreasureItemConfig purse = TreasureItemConfig.PurseOf(to.GetConfig(other));

                if (purse != null && purse.Coin == config && other.Coins < purse.CoinCapacity)
                {
                    int poured = Mathf.Min(purse.CoinCapacity - other.Coins, stack.Count);
                    to.RemoveAt(occupied);
                    to.TryPlaceAt(other.WithCoins(other.Coins + poured), other.X, other.Y);
                    from.RemoveAt(fromIndex, poured);

                    return;
                }

                if (other.CanStackWith(stack) && config.MaxStack > 1 && other.Count < to.MaxStackOf(config))
                {
                    int moved = Mathf.Min(to.MaxStackOf(config) - other.Count, stack.Count);
                    to.RemoveAt(occupied);
                    to.TryPlaceAt(other.WithCount(other.Count + moved), other.X, other.Y);
                    from.RemoveAt(fromIndex, moved);

                    return;
                }

                Swap(from, fromIndex, to, occupied, x, y);

                return;
            }

            if (!to.CanPlace(config, x, y, from == to ? fromIndex : -1))
                return;

            from.RemoveAt(fromIndex);
            to.TryPlaceAt(stack, x, y);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcSplit(NetworkBehaviourId source, int fromIndex, NetworkBehaviourId target, int x, int y, int count)
        {
            if (!TryResolve(source, out InventoryComponent from) || !TryResolve(target, out InventoryComponent to))
                return;

            ItemStack stack = from.Bag[fromIndex];
            ItemConfig config = from.GetConfig(stack);
            TreasureItemConfig purse = TreasureItemConfig.PurseOf(config);

            // Split off a coin purse: a full stack of coins (or what is left) comes out of it.
            if (purse != null && !stack.IsHidden && stack.Coins > 0 && to.CanPlace(purse.Coin, x, y))
            {
                int taken = Mathf.Min(stack.Coins, to.MaxStackOf(purse.Coin));
                from.RemoveAt(fromIndex);
                from.TryPlaceAt(stack.WithCoins(stack.Coins - taken), stack.X, stack.Y);
                to.TryPlaceAt(ItemStack.Create(purse.Coin, taken, purse.Coin.BaseRarity), x, y);

                return;
            }

            if (config == null || stack.IsHidden || count <= 0 || count >= stack.Count || !to.CanPlace(config, x, y))
                return;

            from.RemoveAt(fromIndex, count);
            to.TryPlaceAt(stack.WithCount(count), x, y);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcSort(NetworkBehaviourId target)
        {
            if (TryResolve(target, out InventoryComponent inventory))
                inventory.Sort();
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcEquip(NetworkBehaviourId source, int fromIndex, EquipSlot slot)
        {
            if (TryResolve(source, out InventoryComponent from))
                Equip(from, fromIndex, slot);
        }

        /// Left click on loot: on the body when a free slot takes it, else onto the belt or into the bag.
        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcLoot(NetworkBehaviourId source, int index)
        {
            if (!TryResolve(source, out InventoryComponent from) || from == _inventory)
                return;

            ItemStack stack = from.Bag[index];
            ItemConfig config = from.GetConfig(stack);

            if (config == null || IsLocked(from, stack))
                return;

            EquipSlot slot = FindFreeSlot(config);

            if (slot != EquipSlot.Count)
            {
                Equip(from, index, slot);

                return;
            }

            int count = stack.Count;

            if (_inventory.TryLoot(ref stack) || stack.Count < count)
                from.RemoveAt(index, count - stack.Count);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcUnequip(EquipSlot slot, NetworkBehaviourId target, int x, int y)
        {
            if (!TryResolve(target, out InventoryComponent to))
                return;

            ItemStack stack = _inventory.GetEquipped(slot);

            if (stack.IsEmpty || slot == EquipSlot.Map || !_inventory.CanTakeOff(slot, 0))
                return;

            // Off first: a pouch must not land on the cells it opens itself.
            _inventory.SetEquipment(slot, default);

            if (!(x >= 0 ? to.TryPlaceAt(stack, x, y) : to.TryAdd(stack)))
                _inventory.SetEquipment(slot, stack);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcSwapEquipment(EquipSlot first, EquipSlot second)
        {
            ItemStack a = _inventory.GetEquipped(first);
            second = InventoryComponent.GetHandSlot(_inventory.GetConfig(a), second);
            ItemStack b = _inventory.GetEquipped(second);

            if (first == second || !a.IsEmpty && !_inventory.CanEquip(a, second) || !b.IsEmpty && !_inventory.CanEquip(b, first) || _inventory.IsSlotBlocked(second))
                return;

            _inventory.SetEquipment(first, b);
            _inventory.SetEquipment(second, a);
            _inventory.OnMainHandEquipped(first, out ItemStack displacedFirst);
            _inventory.OnMainHandEquipped(second, out ItemStack displacedSecond);
            ReturnItem(_inventory, displacedFirst, -1, -1);
            ReturnItem(_inventory, displacedSecond, -1, -1);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcDrop(NetworkBehaviourId source, int index)
        {
            if (!TryResolve(source, out InventoryComponent from) || IsLocked(from, from.Bag[index]))
                return;

            ItemStack stack = from.RemoveAt(index);

            if (!stack.IsEmpty)
                _owner?.OnDropItem(stack);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcDropEquipment(EquipSlot slot)
        {
            ItemStack stack = _inventory.GetEquipped(slot);

            if (stack.IsEmpty || slot == EquipSlot.Map || !_inventory.CanTakeOff(slot, 0))
                return;

            _inventory.SetEquipment(slot, default);
            _owner?.OnDropItem(stack);
        }

        /// The one thing ever done with a map: taken out of the body of the fallen it is gone, and the taker learns what it
        /// showed (IOwner.OnStealMap). The own map never leaves its slot.
        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcStealMap(NetworkBehaviourId source)
        {
            if (TryResolve(source, out InventoryComponent from) && from != _inventory)
                StealMap(from);
        }

        /// A consumable from a bag or a container goes onto the belt; it is used only from the hand.
        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcUse(NetworkBehaviourId source, int index)
        {
            if (TryResolve(source, out InventoryComponent from) && !IsLocked(from, from.Bag[index]))
                _owner?.OnUseItem(from, index);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcTakeAll(NetworkBehaviourId source)
        {
            if (!TryResolve(source, out InventoryComponent from) || from == _inventory)
                return;

            for (int i = 0; i < InventoryComponent.Capacity; i++)
            {
                ItemStack stack = from.Bag[i];
                int count = stack.Count;

                if (!stack.IsEmpty && !IsLocked(from, stack) && (_inventory.TryLoot(ref stack) || stack.Count < count))
                    from.RemoveAt(i, count - stack.Count);
            }

            StealMap(from);

            for (int i = 0; i < InventoryComponent.EquipmentCapacity; i++)
            {
                ItemStack stack = from.Equipment[i];

                if (!stack.IsEmpty && i != (int)EquipSlot.Map)
                    from.SetEquipment((EquipSlot)i, _inventory.TryLoot(ref stack) ? default : stack);
            }
        }

        /// The whole bag goes into the target (a stash page) as far as it fits; what is worn stays on.
        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcStoreAll(NetworkBehaviourId target)
        {
            if (!TryResolve(target, out InventoryComponent to) || to == _inventory)
                return;

            for (int i = 0; i < InventoryComponent.Capacity; i++)
            {
                ItemStack stack = _inventory.Bag[i];

                // Room for a whole new stack first: TryAdd may top up stacks and still fail, which would copy the rest.
                if (!stack.IsEmpty && !stack.IsHidden && _inventory.GetConfig(stack) is { } config && to.HasRoom(config) && to.TryAdd(stack))
                    _inventory.RemoveAt(i);
            }
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcLoad(byte kind, byte chunk, byte chunkCount, byte[] data)
        {
            _owner?.OnLoadChunk(kind, chunk, chunkCount, data);
        }

        /// Splits the serialized inventory into RPC-sized chunks.
        public void SendLoad(byte kind, byte[] data)
        {
            int chunkBytes = ChunkItems * ItemStack.ByteSize;
            int chunkCount = Mathf.Max(1, Mathf.CeilToInt(data.Length / (float)chunkBytes));

            for (int i = 0; i < chunkCount; i++)
            {
                int length = Mathf.Min(chunkBytes, data.Length - i * chunkBytes);
                byte[] chunk = new byte[Mathf.Max(0, length)];
                Array.Copy(data, i * chunkBytes, chunk, 0, chunk.Length);
                RpcLoad(kind, (byte)i, (byte)chunkCount, chunk);
            }
        }

        private void StealMap(InventoryComponent from)
        {
            ItemStack map = from.GetEquipped(EquipSlot.Map);

            if (map.IsEmpty || _owner == null)
                return;

            from.SetEquipment(EquipSlot.Map, default);
            _owner.OnStealMap(from, map);
        }

        private void Equip(InventoryComponent from, int fromIndex, EquipSlot slot)
        {
            if (!_inventory.HasEquipment)
                return;

            ItemStack stack = from.Bag[fromIndex];
            ItemConfig config = from.GetConfig(stack);
            slot = InventoryComponent.GetHandSlot(config, slot);

            if (config == null || stack.IsHidden || !config.CanEquip(slot) || _inventory.IsSlotBlocked(slot))
                return;

            if (_owner != null && !_owner.CanEquip(config, slot))
                return;

            ItemStack previous = _inventory.GetEquipped(slot);

            if (!_inventory.CanTakeOff(slot, config is PouchItemConfig pouch ? pouch.Cells : 0))
                return;
            from.RemoveAt(fromIndex);
            _inventory.SetEquipment(slot, stack.At(0, 0));
            _inventory.OnMainHandEquipped(slot, out ItemStack displaced);

            ReturnItem(from, previous, stack.X, stack.Y);
            ReturnItem(from, displaced, -1, -1);
        }

        /// An empty slot the item goes to as it is; a two-hander needs its off hand empty too.
        private EquipSlot FindFreeSlot(ItemConfig config)
        {
            bool isTwoHanded = config is WeaponItemConfig { IsTwoHanded: true };

            for (EquipSlot slot = 0; _inventory.HasEquipment && slot < EquipSlot.Count; slot++)
            {
                if (config.CanEquip(slot) && InventoryComponent.GetHandSlot(config, slot) == slot && _inventory.GetEquipped(slot).IsEmpty && !_inventory.IsSlotBlocked(slot)
                    && (!isTwoHanded || _inventory.GetEquipped(slot + 1).IsEmpty) && (_owner == null || _owner.CanEquip(config, slot)))
                    return slot;
            }

            return EquipSlot.Count;
        }

        /// Unsearched loot stays where it lies, and so does what the owner may not take out of another inventory.
        private bool IsLocked(InventoryComponent from, in ItemStack stack)
        {
            return stack.IsHidden || (from != _inventory && _owner != null && !_owner.CanTake(stack));
        }

        private bool TryResolve(NetworkBehaviourId id, out InventoryComponent inventory)
        {
            inventory = null;

            if (!Runner.TryFindBehaviour(id, out NetworkBehaviour behaviour) || behaviour is not InventoryComponent found)
                return false;

            if (found != _inventory && (_owner == null || !_owner.CanAccess(found)))
                return false;

            inventory = found;

            return true;
        }

        private static void Swap(InventoryComponent from, int fromIndex, InventoryComponent to, int toIndex, int x, int y)
        {
            ItemStack a = from.Bag[fromIndex];
            ItemStack b = to.Bag[toIndex];
            ItemConfig configA = from.GetConfig(a);
            ItemConfig configB = to.GetConfig(b);

            from.RemoveAt(fromIndex);
            to.RemoveAt(toIndex);

            if (to.CanPlace(configA, x, y) && from.CanPlace(configB, a.X, a.Y))
            {
                to.TryPlaceAt(a, x, y);
                from.TryPlaceAt(b, a.X, a.Y);

                return;
            }

            from.TryPlaceAt(a, a.X, a.Y);
            to.TryPlaceAt(b, b.X, b.Y);
        }

        private static void ReturnItem(InventoryComponent target, ItemStack stack, int x, int y)
        {
            if (stack.IsEmpty)
                return;

            if (x < 0 || !target.TryPlaceAt(stack, x, y))
                target.TryAdd(stack);
        }
    }
}
