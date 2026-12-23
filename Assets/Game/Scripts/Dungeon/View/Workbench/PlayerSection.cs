using System;
using System.Collections.Generic;
using Game.Scripts.Battle;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Scripts.Dungeon
{
    /// The adventurer as they are right now: any gear in any slot, any perks of the class, health and level.
    public sealed class PlayerSection : WorkbenchSection
    {
        private const int EquipmentPage = 0;
        private const int PerksPage = 1;
        private const int StatePage = 2;
        /// One line each, in the order of the values in RefreshState.
        private const string StatNames = "Health\nSpeed now\nMove speed\nSlow of the action\nAction speed\nPhysical / magical power\nPhysical / magical reduction\nCombat state";

        public override string Title => "Player";

        private static readonly string[] s_pages = { "Equipment", "Perks", "State" };

        private static readonly (string, EquipSlot, string)[] s_slots =
        {
            ("Weapons", EquipSlot.Weapon1Main, "Set 1"), ("Weapons", EquipSlot.Weapon1Off, "Set 1 off"),
            ("Weapons", EquipSlot.Weapon2Main, "Set 2"), ("Weapons", EquipSlot.Weapon2Off, "Set 2 off"),
            ("Armour", EquipSlot.Head, "Head"), ("Armour", EquipSlot.Chest, "Chest"), ("Armour", EquipSlot.Hands, "Hands"),
            ("Armour", EquipSlot.Legs, "Legs"), ("Armour", EquipSlot.Feet, "Feet"), ("Armour", EquipSlot.Back, "Back"),
            ("Jewellery", EquipSlot.Necklace, "Necklace"), ("Jewellery", EquipSlot.Ring1, "Ring 1"), ("Jewellery", EquipSlot.Ring2, "Ring 2"),
            ("Jewellery", EquipSlot.Ring3, "Ring 3"), ("Jewellery", EquipSlot.Ring4, "Ring 4"),
            ("Belt", EquipSlot.Utility1, "Belt 1"), ("Belt", EquipSlot.Utility2, "Belt 2"), ("Belt", EquipSlot.Utility3, "Belt 3"),
            ("Belt", EquipSlot.Utility4, "Belt 4"), ("Belt", EquipSlot.Utility5, "Belt 5"), ("Belt", EquipSlot.Utility6, "Belt 6"),
            ("Belt", EquipSlot.Pouch1, "Pouch 1"), ("Belt", EquipSlot.Pouch2, "Pouch 2")
        };

        private readonly List<Button> _pageTabs = new();
        private readonly VisualElement[] _pageRoots = new VisualElement[s_pages.Length];
        private readonly Dictionary<EquipSlot, Button> _slotTiles = new();
        private readonly List<Button> _rarityChips = new();
        private readonly List<(int Index, Button Line)> _perkLines = new();
        private VisualElement _pickList;
        private Label _pickTitle;
        private TextField _search;
        private ScrollView _perkList;
        private Label _perkCount;
        private Button _maxLevel;
        private Button _immortal;
        private Label _stats;
        private EquipSlot _slot = EquipSlot.Weapon1Main;
        private int _rarity = -1;
        private InventoryComponent _shownInventory;
        private int _shownVersion;
        private ClassConfig _shownClass;

        private ItemDatabase Items => Context.Items;

        public PlayerSection(DungeonContext context) : base(context)
        {
            VisualElement pages = WorkbenchUi.Box("wb-chips", Root);

            for (int i = 0; i < s_pages.Length; i++)
            {
                int page = i;
                _pageTabs.Add(WorkbenchUi.Action(s_pages[i], "wb-chip", () => SetPage(page), pages));
                _pageRoots[i] = WorkbenchUi.Box("wb-page", Root);
            }

            BuildEquipment(_pageRoots[EquipmentPage]);
            BuildPerks(_pageRoots[PerksPage]);
            BuildState(_pageRoots[StatePage]);
            SetPage(EquipmentPage);
        }

        public override void Refresh()
        {
            RefreshEquipment();
            RefreshPerks();
            RefreshState();
        }

        private void SetPage(int page)
        {
            for (int i = 0; i < s_pages.Length; i++)
            {
                WorkbenchUi.SetOn(_pageTabs[i], i == page);
                WorkbenchUi.SetShown(_pageRoots[i], i == page);
            }
        }

        private void BuildEquipment(VisualElement page)
        {
            ScrollView worn = WorkbenchUi.Scroll("wb-worn", page);
            string title = null;
            VisualElement group = null;

            foreach ((string groupTitle, EquipSlot slot, string name) in s_slots)
            {
                if (groupTitle != title)
                {
                    title = groupTitle;
                    WorkbenchUi.Text(title, "wb-group-title", worn);
                    group = WorkbenchUi.Box("wb-tiles", worn);
                }

                Button tile = WorkbenchUi.Tile(null, string.Empty, name, () => SelectSlot(slot), group);
                Describe(tile, () => _shownInventory != null && _shownInventory.GetConfig(_shownInventory.GetEquipped(slot)) is { } item ? $"{name}: {item.DisplayName}" : $"{name}: empty");
                _slotTiles[slot] = tile;
            }

            VisualElement picker = WorkbenchUi.Box("wb-card", page);
            picker.AddToClassList("wb-pick");
            VisualElement bar = WorkbenchUi.Box("wb-bar", picker);
            _pickTitle = WorkbenchUi.Text(string.Empty, "wb-group-title", bar);
            _search = new TextField();
            _search.AddToClassList("wb-search");
            _search.textEdition.placeholder = "search";
            _search.RegisterValueChangedCallback(_ => ShowItems());
            bar.Add(_search);
            WorkbenchUi.Action("Take off", "wb-button", () => Session.RpcWear(_slot, 0, ItemRarity.Common), bar);
            VisualElement rarities = WorkbenchUi.Box("wb-chips", picker);

            for (int i = -1; i <= (int)ItemRarity.Unique; i++)
            {
                int rarity = i;
                Button chip = WorkbenchUi.Action(i < 0 ? "Own" : ((ItemRarity)i).ToString(), "wb-chip", () => SetRarity(rarity), rarities);
                chip.AddToClassList("wb-chip--small");

                if (i >= 0)
                    chip.style.color = Items.GetRarityColor((ItemRarity)i);

                _rarityChips.Add(chip);
            }

            Describe(rarities, () => "Rarity of the next item put on; above Common it rolls random modifiers");
            _pickList = WorkbenchUi.Box("wb-tiles", WorkbenchUi.Scroll("wb-list", picker));
            SetRarity(_rarity);
            SelectSlot(_slot);
        }

        private void SetRarity(int rarity)
        {
            _rarity = rarity;

            for (int i = 0; i < _rarityChips.Count; i++)
                WorkbenchUi.SetOn(_rarityChips[i], i - 1 == rarity);
        }

        private void SelectSlot(EquipSlot slot)
        {
            _slot = slot;
            _pickTitle.text = Array.Find(s_slots, entry => entry.Item2 == slot).Item3;
            _search.SetValueWithoutNotify(string.Empty);

            foreach ((EquipSlot key, Button tile) in _slotTiles)
                WorkbenchUi.SetOn(tile, key == slot);

            ShowItems();
        }

        private void ShowItems()
        {
            _pickList.Clear();

            foreach (ItemConfig item in Items.Items)
            {
                if (item == null || !item.CanEquip(_slot) || item.DisplayName.IndexOf(_search.value, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                Button tile = WorkbenchUi.Tile(item.Icon, item.IconGlyph, item.DisplayName, () => Wear(item), _pickList);
                Describe(tile, () => string.IsNullOrEmpty(item.Description) ? item.DisplayName : $"{item.DisplayName}: {item.Description}");
            }
        }

        private void Wear(ItemConfig item)
        {
            Session.RpcWear(_slot, item.Id, _rarity < 0 ? item.BaseRarity : (ItemRarity)_rarity);
        }

        private void RefreshEquipment()
        {
            InventoryComponent inventory = Session.WornInventory;

            if (inventory == null || (inventory == _shownInventory && inventory.Version == _shownVersion))
                return;

            _shownInventory = inventory;
            _shownVersion = inventory.Version;

            foreach ((string _, EquipSlot slot, string name) in s_slots)
            {
                ItemStack stack = inventory.GetEquipped(slot);
                ItemConfig item = inventory.GetConfig(stack);
                Button tile = _slotTiles[slot];
                WorkbenchUi.SetTile(tile, item != null ? item.Icon : null, item != null ? item.IconGlyph : string.Empty, item != null ? item.DisplayName : name);
                WorkbenchUi.SetBorder(tile.Q(className: "wb-tile-icon"), item != null ? Items.GetRarityColor(stack.RarityValue) : new StyleColor(StyleKeyword.Null));
                tile.EnableInClassList("wb-tile--empty", item == null);
            }
        }

        private void BuildPerks(VisualElement page)
        {
            VisualElement bar = WorkbenchUi.Box("wb-bar", page);
            _perkCount = WorkbenchUi.Text(string.Empty, "wb-group-title", bar);
            WorkbenchUi.Action("Take all off", "wb-button", () => Session.RpcSetPerks(0), bar);
            _perkList = WorkbenchUi.Scroll("wb-list", page);
        }

        private void RefreshPerks()
        {
            ClassConfig config = Session.Class;

            if (config != _shownClass)
            {
                _shownClass = config;
                _perkList.Clear();
                _perkLines.Clear();

                for (int i = 0; i < config.Perks.Length; i++)
                {
                    if (config.Perks[i].Subclass != ClassConfig.Retired)
                        AddPerk(i, config.Perks[i]);
                }
            }

            int worn = 0;

            foreach ((int index, Button line) in _perkLines)
            {
                bool isOn = (Session.PerkMask & (1 << index)) != 0;
                worn += isOn ? 1 : 0;
                WorkbenchUi.SetOn(line, isOn);
                line.EnableInClassList("wb-perk--unlearned", ClassConfig.RankOf(Session.PerkRanks, index) == 0);
            }

            int slots = ClassConfig.PerkCountForLevel(Session.Level);
            _perkCount.text = $"{config.DisplayName}: {worn} on, {slots} {(slots == 1 ? "slot" : "slots")} at level {Session.Level}";
        }

        private void AddPerk(int index, PerkDefinition perk)
        {
            Button line = WorkbenchUi.Action(string.Empty, "wb-perk", () => Session.RpcSetPerks(Session.PerkMask ^ (1 << index)), _perkList);
            VisualElement icon = WorkbenchUi.Box("wb-perk-icon", line);
            icon.pickingMode = PickingMode.Ignore;
            icon.style.backgroundImage = new StyleBackground(perk.Icon);
            VisualElement text = WorkbenchUi.Box("wb-perk-text", line);
            text.pickingMode = PickingMode.Ignore;
            WorkbenchUi.Text(perk.Name, "wb-perk-name", text);
            WorkbenchUi.Text(perk.Description, "wb-perk-description", text);
            Describe(line, () => ClassConfig.RankOf(Session.PerkRanks, index) == 0 ? "Not learned in the class tree: works at full rank until the build is loaded again" : "Learned in the class tree");
            _perkLines.Add((index, line));
        }

        private void BuildState(VisualElement page)
        {
            VisualElement bar = WorkbenchUi.Box("wb-bar", page);
            WorkbenchUi.Action("Heal", "wb-button", () => Session.RpcHeal(), bar);
            _immortal = WorkbenchUi.Action("Immortal", "wb-button", () => Session.RpcSetImmortal(!Session.IsImmortal), bar);
            Describe(_immortal, () => "Damage never takes the last point of health; nobody dies in the hub anyway");
            _maxLevel = WorkbenchUi.Action("Max level", "wb-button", () => Session.RpcMaxLevel(), bar);
            Describe(_maxLevel, () => "Level cap and all tree points; hub only, stays with the character");
            VisualElement card = WorkbenchUi.Box("wb-card", page);
            card.AddToClassList("wb-stat-card");
            WorkbenchUi.Text(StatNames, "wb-stats", card).AddToClassList("wb-stat-names");
            _stats = WorkbenchUi.Text(string.Empty, "wb-stats", card);
        }

        private void RefreshState()
        {
            WorkbenchUi.SetOn(_immortal, Session.IsImmortal);
            WorkbenchUi.SetShown(_maxLevel, Session.State == SessionState.Lobby);

            if (Adventurer == null || Adventurer.Stats == null)
                return;

            AdventurerStats stats = Adventurer.Stats;
            FighterComponent fighter = Adventurer.Fighter;
            Vector3 velocity = fighter.Move.Velocity;
            _stats.text = FormattableString.Invariant($"{fighter.Health.CurrentHealth} / {fighter.Health.MaxHealth}\n")
                          + FormattableString.Invariant($"{new Vector2(velocity.x, velocity.z).magnitude:0.00} m/s\n")
                          + FormattableString.Invariant($"{stats.MoveSpeedRating:0}  (×{stats.MoveSpeedMultiplier:0.00})\n")
                          + FormattableString.Invariant($"×{fighter.Combat.MoveMultiplier:0.00}\n")
                          + FormattableString.Invariant($"×{stats.ActionSpeed:0.00}\n")
                          + FormattableString.Invariant($"{stats.PhysicalPower:0} / {stats.MagicalPower:0}\n")
                          + FormattableString.Invariant($"{stats.PhysicalReduction * 100f:0}% / {stats.MagicalReduction * 100f:0}%\n")
                          + FormattableString.Invariant($"{fighter.Combat.State}  {fighter.Combat.StateTime:0.00} s");
        }
    }
}
