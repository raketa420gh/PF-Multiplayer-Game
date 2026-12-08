using System;
using Fusion;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// Networked grid inventory (bag) plus equipment slots. All mutations run on the state authority.
    public sealed class InventoryComponent : NetworkBehaviour
    {
        public const int Capacity = 100;
        public const int EquipmentCapacity = (int)EquipSlot.Count;
        /// The pouch cells under the bag form a block this many cells wide (a pouch of 4 = 2×2).
        public const int PouchWidth = 2;

        public event Action OnChanged;

        public int Width => _width;
        /// Rows of the bag itself; the pouch cells follow in a PouchWidth-wide block under it (see Rows).
        public int Height => _height;
        public int Rows => _height + (PouchCells + PouchWidth - 1) / PouchWidth;
        /// Bag cells the worn belt pouches add.
        public int PouchCells
        {
            get
            {
                int cells = 0;

                for (EquipSlot slot = EquipSlot.Pouch1; _hasEquipment && slot <= EquipSlot.Pouch2; slot++)
                    cells += GetEquippedConfig<PouchItemConfig>(slot) is { } pouch ? pouch.Cells : 0;

                return cells;
            }
        }
        public bool HasEquipment => _hasEquipment;
        public NetworkArray<ItemStack> Bag => _bag;
        public NetworkArray<ItemStack> Equipment => _equipment;
        public ItemDatabase Database => _database;

        [Networked]
        public int Version { get; private set; }

        [SerializeField]
        private ItemDatabase _database;

        [SerializeField]
        private int _width = 10;

        [SerializeField]
        private int _height = 4;

        [SerializeField]
        private bool _hasEquipment;

        [Networked, Capacity(Capacity)]
        private NetworkArray<ItemStack> _bag => default;

        [Networked, Capacity(EquipmentCapacity)]
        private NetworkArray<ItemStack> _equipment => default;

        private int _renderedVersion = -1;
        private System.Func<ItemConfig, int> _stackBonus;

        public override void Render()
        {
            if (_renderedVersion == Version)
                return;

            _renderedVersion = Version;
            OnChanged?.Invoke();
        }

        public ItemConfig GetConfig(in ItemStack stack)
        {
            return _database.Get(stack.ItemId);
        }

        public ItemStack GetEquipped(EquipSlot slot)
        {
            return _equipment[(int)slot];
        }

        public T GetEquippedConfig<T>(EquipSlot slot) where T : ItemConfig
        {
            return _database.Get<T>(_equipment[(int)slot].ItemId);
        }

        /// The item config in each equipment slot, by EquipSlot.
        public ItemConfig[] GetEquippedConfigs()
        {
            ItemConfig[] configs = new ItemConfig[EquipmentCapacity];

            for (int i = 0; i < EquipmentCapacity; i++)
                configs[i] = GetConfig(_equipment[i]);

            return configs;
        }

        public int CountItems()
        {
            int count = 0;

            for (int i = 0; i < Capacity; i++)
                count += _bag[i].IsEmpty ? 0 : 1;

            return count;
        }

        /// Bag cells the items cover.
        public int CountUsedCells()
        {
            int cells = 0;

            for (int i = 0; i < Capacity; i++)
                cells += !_bag[i].IsEmpty && GetConfig(_bag[i]) is { } config ? config.Width * config.Height : 0;

            return cells;
        }

        public int TotalValue()
        {
            int value = 0;

            for (int i = 0; i < Capacity; i++)
            {
                ItemStack stack = _bag[i];

                if (!stack.IsEmpty)
                    value += GetConfig(stack).Value * stack.Count + PurseCoins(stack);
            }

            for (int i = 0; i < EquipmentCapacity; i++)
            {
                ItemStack stack = _equipment[i];

                if (!stack.IsEmpty)
                    value += GetConfig(stack).Value * stack.Count;
            }

            return value;
        }

        public int FindBagIndexAt(int x, int y)
        {
            for (int i = 0; i < Capacity; i++)
            {
                ItemStack stack = _bag[i];

                if (stack.IsEmpty)
                    continue;

                ItemConfig config = GetConfig(stack);

                if (x >= stack.X && x < stack.X + config.Width && y >= stack.Y && y < stack.Y + config.Height)
                    return i;
            }

            return -1;
        }

        public bool IsCellOpen(int x, int y, int pouchCells)
        {
            return x >= 0 && y >= 0 && x < _width && (y < _height || (x < PouchWidth && (y - _height) * PouchWidth + x < pouchCells));
        }

        /// An item lies either in the bag or in the pouch cells, never across both.
        public bool CanPlace(ItemConfig config, int x, int y, int ignoreIndex = -1)
        {
            return CanPlace(config, x, y, ignoreIndex, PouchCells);
        }

        /// A pouch comes off (or gives way to one with the given cells) only while no item lies on the cells it would close.
        public bool CanTakeOff(EquipSlot slot, int replacementCells = 0)
        {
            int cells = GetEquippedConfig<PouchItemConfig>(slot) is { } pouch ? pouch.Cells : 0;

            return cells <= replacementCells || FitsPouchCells(PouchCells - cells + replacementCells);
        }

        /// False when some item would be left on pouch cells that the given count no longer opens.
        public bool FitsPouchCells(int pouchCells)
        {
            for (int i = 0; i < Capacity; i++)
            {
                ItemStack stack = _bag[i];

                if (!stack.IsEmpty && stack.Y + GetConfig(stack).Height > _height && !IsAreaOpen(GetConfig(stack), stack.X, stack.Y, pouchCells))
                    return false;
            }

            return true;
        }

        /// Class perks may let the owner carry bigger stacks of some items.
        public void SetStackBonus(System.Func<ItemConfig, int> stackBonus)
        {
            _stackBonus = stackBonus;
        }

        public int MaxStackOf(ItemConfig config)
        {
            return config.MaxStack > 1 && _stackBonus != null ? config.MaxStack + _stackBonus(config) : config.MaxStack;
        }

        public bool TryAdd(ItemStack stack)
        {
            ItemConfig config = GetConfig(stack);

            if (config == null)
                return false;

            int maxStack = MaxStackOf(config);

            if (maxStack > 1)
            {
                for (int i = 0; i < Capacity && stack.Count > 0; i++)
                {
                    ItemStack other = _bag[i];

                    if (!other.CanStackWith(stack) || other.Count >= maxStack)
                        continue;

                    int moved = Mathf.Min(maxStack - other.Count, stack.Count);
                    _bag.Set(i, other.WithCount(other.Count + moved));
                    stack.Count = (byte)(stack.Count - moved);
                }

                if (stack.Count == 0)
                {
                    Version++;

                    return true;
                }
            }

            int free = FindFreeIndex();

            if (free < 0 || !TryFindCell(config, out int cellX, out int cellY))
                return false;

            _bag.Set(free, stack.At(cellX, cellY));
            Version++;

            return true;
        }

        /// Belt items go onto a matching belt stack, then into a free belt slot. The stack keeps what did not fit.
        public bool TryAddToBelt(ref ItemStack stack)
        {
            ItemConfig config = GetConfig(stack);

            if (!_hasEquipment || config == null || !config.CanEquip(EquipSlot.Utility1))
                return false;

            for (EquipSlot slot = EquipSlot.Utility1; slot <= EquipSlot.Utility6 && stack.Count > 0; slot++)
            {
                ItemStack other = _equipment[(int)slot];

                if (!other.CanStackWith(stack) || other.Count >= MaxStackOf(config))
                    continue;

                int moved = Mathf.Min(MaxStackOf(config) - other.Count, stack.Count);
                SetEquipment(slot, other.WithCount(other.Count + moved));
                stack.Count = (byte)(stack.Count - moved);
            }

            for (EquipSlot slot = EquipSlot.Utility1; slot <= EquipSlot.Utility6 && stack.Count > 0; slot++)
            {
                if (!_equipment[(int)slot].IsEmpty)
                    continue;

                SetEquipment(slot, stack.At(0, 0));
                stack.Count = 0;
            }

            return stack.Count == 0;
        }

        /// Looted items: the belt first, then the bag. Count drops to 0 once everything is taken.
        public bool TryLoot(ref ItemStack stack)
        {
            if (!TryAddToBelt(ref stack) && !TryAdd(stack))
                return false;

            stack.Count = 0;

            return true;
        }

        /// True when a new stack of the item fits somewhere in the bag.
        public bool HasRoom(ItemConfig config)
        {
            return FindFreeIndex() >= 0 && TryFindCell(config, out _, out _);
        }

        /// Items of one kind lying in the bag, all stacks together.
        public int CountOf(int itemId)
        {
            int count = 0;

            for (int i = 0; i < Capacity; i++)
                count += _bag[i].ItemId == itemId ? _bag[i].Count : 0;

            return count;
        }

        /// Bag index of the first soul heart from the given index on, -1 when there is none.
        public int FindSoulHeart(int from = 0)
        {
            for (int i = from; i < Capacity; i++)
            {
                if (_database.IsSoulHeart(_bag[i]))
                    return i;
            }

            return -1;
        }

        /// Coins of the bag: loose stacks and what the coin purses hold.
        public int CountCoins(int coinId)
        {
            int count = CountOf(coinId);

            for (int i = 0; i < Capacity; i++)
                count += PurseCoins(_bag[i]);

            return count;
        }

        /// Takes up to the given number of coins, loose ones first, then out of the purses; returns how many were taken.
        public int RemoveCoins(int coinId, int count)
        {
            int left = count - Remove(coinId, count);

            for (int i = 0; i < Capacity && left > 0; i++)
            {
                int taken = Mathf.Min(left, PurseCoins(_bag[i]));

                if (taken == 0)
                    continue;

                left -= taken;
                _bag.Set(i, _bag[i].WithCoins(_bag[i].Coins - taken));
                Version++;
            }

            return count - left;
        }

        /// Pours up to the given number of coins into the purses of the bag that have room; returns how many went in.
        public int AddCoins(int coinId, int count)
        {
            int left = count;

            for (int i = 0; i < Capacity && left > 0; i++)
            {
                TreasureItemConfig purse = _bag[i].IsEmpty ? null : TreasureItemConfig.PurseOf(GetConfig(_bag[i]));
                int poured = purse != null && purse.Coin.Id == coinId ? Mathf.Min(left, purse.CoinCapacity - _bag[i].Coins) : 0;

                if (poured <= 0)
                    continue;

                left -= poured;
                _bag.Set(i, _bag[i].WithCoins(_bag[i].Coins + poured));
                Version++;
            }

            return count - left;
        }

        /// Coins a stack holds when it is a coin purse, else 0.
        public int PurseCoins(in ItemStack stack) => !stack.IsEmpty && TreasureItemConfig.PurseOf(GetConfig(stack)) != null ? stack.Coins : 0;

        /// Takes up to the given number of items out of the bag stacks; returns how many were taken.
        public int Remove(int itemId, int count)
        {
            int left = count;

            for (int i = 0; i < Capacity && left > 0; i++)
            {
                ItemStack stack = _bag[i];

                if (stack.ItemId != itemId)
                    continue;

                int taken = Mathf.Min(left, stack.Count);
                left -= taken;
                _bag.Set(i, stack.Count > taken ? stack.WithCount(stack.Count - taken) : default);
            }

            if (left < count)
                Version++;

            return count - left;
        }

        public bool TryPlaceAt(ItemStack stack, int x, int y)
        {
            ItemConfig config = GetConfig(stack);
            int free = FindFreeIndex();

            if (config == null || free < 0 || !CanPlace(config, x, y))
                return false;

            _bag.Set(free, stack.At(x, y));
            Version++;

            return true;
        }

        public ItemStack RemoveAt(int index, int count = 0)
        {
            ItemStack stack = _bag[index];

            if (stack.IsEmpty)
                return default;

            if (count > 0 && count < stack.Count)
            {
                _bag.Set(index, stack.WithCount(stack.Count - count));
                Version++;

                return stack.WithCount(count);
            }

            _bag.Set(index, default);
            Version++;

            return stack;
        }

        /// Bag index of the unsearched item closest to the top-left corner, -1 when everything is discovered.
        public int FindHidden()
        {
            int found = -1;
            int best = int.MaxValue;

            for (int i = 0; i < Capacity; i++)
            {
                ItemStack stack = _bag[i];
                int order = stack.Y * _width + stack.X;

                if (stack.IsEmpty || !stack.IsHidden || order >= best)
                    continue;

                best = order;
                found = i;
            }

            return found;
        }

        public void Reveal(int index)
        {
            _bag.Set(index, _bag[index].WithHidden(false));
            Version++;
        }

        public void SetEquipment(EquipSlot slot, ItemStack stack)
        {
            _equipment.Set((int)slot, stack);
            Version++;
        }

        public void Clear()
        {
            for (int i = 0; i < Capacity; i++)
                _bag.Set(i, default);

            for (int i = 0; i < EquipmentCapacity; i++)
                _equipment.Set(i, default);

            Version++;
        }

        public void CopyFrom(InventoryComponent other)
        {
            for (int i = 0; i < Capacity; i++)
                _bag.Set(i, other._bag[i]);

            for (int i = 0; i < EquipmentCapacity; i++)
                _equipment.Set(i, other._equipment[i]);

            Version++;
        }

        /// Drops everything the other inventory holds into this bag, ignoring grid positions of the source.
        public void TakeAllFrom(InventoryComponent other)
        {
            for (int i = 0; i < Capacity; i++)
            {
                ItemStack stack = other._bag[i];

                if (!stack.IsEmpty)
                    TryAdd(stack);
            }

            for (int i = 0; i < EquipmentCapacity; i++)
            {
                ItemStack stack = other._equipment[i];

                if (!stack.IsEmpty)
                    TryAdd(stack);
            }
        }

        /// Repacks the bag: biggest items first, stacks merged, top-left fill.
        public void Sort()
        {
            System.Collections.Generic.List<ItemStack> stacks = new();

            for (int i = 0; i < Capacity; i++)
            {
                if (!_bag[i].IsEmpty)
                    stacks.Add(_bag[i]);

                _bag.Set(i, default);
            }

            stacks.Sort((a, b) =>
            {
                ItemConfig configA = GetConfig(a);
                ItemConfig configB = GetConfig(b);
                int area = configB.Width * configB.Height - configA.Width * configA.Height;

                return area != 0 ? area : a.ItemId.CompareTo(b.ItemId);
            });

            foreach (ItemStack stack in stacks)
                TryAdd(stack);

            Version++;
        }

        /// Removes one lockpick (or other utility) from the belt or bag. Returns false when none is carried.
        public bool TryConsumeUtility(UtilityKind kind)
        {
            for (int i = 0; i < EquipmentCapacity; i++)
            {
                ItemStack stack = _equipment[i];

                if (GetConfig(stack) is UtilityItemConfig utility && utility.UtilityKind == kind)
                {
                    _equipment.Set(i, stack.Count > 1 ? stack.WithCount(stack.Count - 1) : default);
                    Version++;

                    return true;
                }
            }

            for (int i = 0; i < Capacity; i++)
            {
                if (GetConfig(_bag[i]) is UtilityItemConfig utility && utility.UtilityKind == kind)
                {
                    RemoveAt(i, 1);

                    return true;
                }
            }

            return false;
        }

        public bool CanEquip(ItemStack stack, EquipSlot slot)
        {
            ItemConfig config = GetConfig(stack);

            return config != null && config.CanEquip(slot);
        }

        /// Two-handed weapons occupy both hands of a set; off-hand items are blocked by them.
        public bool IsSlotBlocked(EquipSlot slot)
        {
            EquipSlot main = slot switch
            {
                EquipSlot.Weapon1Off => EquipSlot.Weapon1Main,
                EquipSlot.Weapon2Off => EquipSlot.Weapon2Main,
                _ => EquipSlot.Count
            };

            if (main == EquipSlot.Count)
                return false;

            WeaponItemConfig weapon = GetEquippedConfig<WeaponItemConfig>(main);

            return weapon != null && weapon.IsTwoHanded;
        }

        /// A two-handed weapon dropped on either hand of a set goes to its main hand.
        public static EquipSlot GetHandSlot(ItemConfig config, EquipSlot slot)
        {
            bool isTwoHanded = config is WeaponItemConfig { IsTwoHanded: true };

            return isTwoHanded && slot is EquipSlot.Weapon1Off or EquipSlot.Weapon2Off ? slot - 1 : slot;
        }

        public void OnMainHandEquipped(EquipSlot mainSlot, out ItemStack displaced)
        {
            displaced = default;
            WeaponItemConfig weapon = GetEquippedConfig<WeaponItemConfig>(mainSlot);
            EquipSlot off = mainSlot == EquipSlot.Weapon1Main ? EquipSlot.Weapon1Off : EquipSlot.Weapon2Off;

            if (weapon == null || !weapon.IsTwoHanded || _equipment[(int)off].IsEmpty)
                return;

            displaced = _equipment[(int)off];
            _equipment.Set((int)off, default);
            Version++;
        }

        public void Serialize(byte[] buffer, out int bagCount, out int equipmentCount)
        {
            int offset = 0;
            bagCount = 0;
            equipmentCount = 0;

            for (int i = 0; i < Capacity; i++)
            {
                ItemStack stack = _bag[i];

                if (stack.IsEmpty)
                    continue;

                stack.Write(buffer, offset);
                offset += ItemStack.ByteSize;
                bagCount++;
            }

            for (int i = 0; i < EquipmentCapacity; i++)
            {
                ItemStack stack = _equipment[i];

                if (stack.IsEmpty)
                    continue;

                stack.At(i, 0).Write(buffer, offset);
                offset += ItemStack.ByteSize;
                equipmentCount++;
            }
        }

        public void Deserialize(byte[] buffer, int bagCount, int equipmentCount)
        {
            Clear();
            int offset = 0;
            int count = bagCount + equipmentCount;
            int size = count > 0 && buffer.Length < count * ItemStack.ByteSize ? ItemStack.LegacyByteSize : ItemStack.ByteSize;

            // The equipment goes first: the pouches open the cells the bag items may lie on.
            for (int i = 0, equipmentOffset = bagCount * size; i < equipmentCount; i++, equipmentOffset += size)
            {
                ItemStack stack = ItemStack.Read(buffer, equipmentOffset, size);
                EquipSlot slot = (EquipSlot)stack.X;

                if (slot < EquipSlot.Count && CanEquip(stack, slot))
                    _equipment.Set((int)slot, stack.At(0, 0));
            }

            for (int i = 0; i < bagCount; i++, offset += size)
            {
                ItemStack stack = ItemStack.Read(buffer, offset, size);
                ItemConfig config = GetConfig(stack);

                if (config != null && !TryPlaceAt(stack, stack.X, stack.Y))
                    TryAdd(stack);
            }

            Version++;
        }

        private bool IsAreaOpen(ItemConfig config, int x, int y, int pouchCells)
        {
            if (y < _height && y + config.Height > _height)
                return false;

            for (int cy = y; cy < y + config.Height; cy++)
            {
                for (int cx = x; cx < x + config.Width; cx++)
                {
                    if (!IsCellOpen(cx, cy, pouchCells))
                        return false;
                }
            }

            return true;
        }

        private bool CanPlace(ItemConfig config, int x, int y, int ignoreIndex, int pouchCells)
        {
            if (!IsAreaOpen(config, x, y, pouchCells))
                return false;

            for (int i = 0; i < Capacity; i++)
            {
                if (i == ignoreIndex)
                    continue;

                ItemStack other = _bag[i];

                if (other.IsEmpty)
                    continue;

                ItemConfig otherConfig = GetConfig(other);

                if (x < other.X + otherConfig.Width && x + config.Width > other.X &&
                    y < other.Y + otherConfig.Height && y + config.Height > other.Y)
                    return false;
            }

            return true;
        }

        private bool TryFindCell(ItemConfig config, out int x, out int y)
        {
            int pouchCells = PouchCells;

            for (y = 0; y <= Rows - config.Height; y++)
            {
                for (x = 0; x <= _width - config.Width; x++)
                {
                    if (CanPlace(config, x, y, -1, pouchCells))
                        return true;
                }
            }

            x = -1;
            y = -1;

            return false;
        }

        private int FindFreeIndex()
        {
            for (int i = 0; i < Capacity; i++)
            {
                if (_bag[i].IsEmpty)
                    return i;
            }

            return -1;
        }
    }
}
