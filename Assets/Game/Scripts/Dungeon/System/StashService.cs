using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// Local persistence of the account's characters between runs (PlayerPrefs, prototype scope). Each of the SlotCount character slots
    /// keeps its own stash, kit, profile and build; the parameterless calls work on the slot picked on the character select screen.
    public static class StashService
    {
        public const int SlotCount = 2;
        public const int MaxNameLength = 16;

        private const string KitKey = "kit";
        private const string StashKey = "stash";
        private const string LevelKey = "level";
        private const string ExperienceKey = "xp";
        private const string ClassKey = "class";
        private const string NameKey = "name";
        private const string SkillAKey = "skillA";
        private const string SkillBKey = "skillB";
        private const string PerksKey = "perks";
        private const string SpellsKey = "spells";
        private const string SpellSlotsKey = "spellSlots";
        private const string SubclassKey = "subclass";
        /// Ranks of the class tree nodes (base64). A character saved before the tree has none: its build starts over.
        private const string TreeKey = "tree";
        /// Version of the item list the saves refer to, see Migrate.
        private const int ItemsVersion = 5;
        /// Stash pages saves had before the stash became fewer, bigger pages; see MergeLegacyPages.
        private const int LegacyStashPages = 4;

        public static int Slot => s_slot;

        private static string SlotKey => GameServer.Account + "dad.slot";
        private static string ItemsKey => GameServer.Account + "dad.items";

        /// Ids of the items removed by version 3 (weapons) and version 4 (every outfit but one, all jewelry), in ascending order.
        private static readonly int[] s_removedWeapons = { 2, 3, 4, 6, 7, 8, 9, 12, 15, 16, 39, 40, 41, 42, 44, 45, 46, 47, 48, 49, 50, 97, 98, 109 };
        private static readonly int[] s_removedOutfits = { 7, 8, 9, 30, 31, 32, 33, 34, 35, 36, 37, 51, 52, 53, 54, 55, 56, 57, 58, 59, 60, 61, 62, 63, 64, 65, 66, 67, 68, 69, 70,
            71, 72, 73, 74, 75, 76, 77, 78, 79, 80, 81, 82, 83, 84, 85, 86, 87, 88, 89, 90 };
        /// Version 5: every clothing piece but the head ones (veinworker shirt, wraps, trousers, boots and the plate harness).
        private static readonly int[] s_removedClothes = { 36, 37, 38, 39, 79 };

        private static readonly byte[] s_buffer = new byte[(InventoryComponent.Capacity + InventoryComponent.EquipmentCapacity) * ItemStack.ByteSize + 2];
        private static int s_slot = Mathf.Clamp(PlayerPrefs.GetInt(SlotKey, 0), 0, SlotCount - 1);

        static StashService()
        {
            Migrate();
            MergeLegacyPages();
        }

        public static bool HasCharacter(int slot) => PlayerPrefs.HasKey(Key(slot, ClassKey));
        public static byte LoadClass(int slot) => (byte)PlayerPrefs.GetInt(Key(slot, ClassKey), 0);
        public static int LoadLevel(int slot) => PlayerPrefs.GetInt(Key(slot, LevelKey), 1);
        public static string LoadName(int slot) => PlayerPrefs.GetString(Key(slot, NameKey), string.Empty);

        /// A character that has not been to the hub yet has no kit: there it gets the starting one of its class.
        public static bool HasKit(int slot) => Load(Key(slot, KitKey)).Length > 0;
        public static byte[] LoadKit() => Load(Key(s_slot, KitKey));

        /// The equipped items of a slot's saved kit, by EquipSlot, read without an inventory (the character select).
        public static ItemConfig[] LoadEquipment(int slot, ItemDatabase database)
        {
            ItemConfig[] equipment = new ItemConfig[InventoryComponent.EquipmentCapacity];
            byte[] data = Load(Key(slot, KitKey));

            if (data.Length < 2)
                return equipment;

            int count = data[0] + data[1];
            int size = count > 0 && data.Length - 2 < count * ItemStack.ByteSize ? ItemStack.LegacyByteSize : ItemStack.ByteSize;

            for (int i = 0, offset = 2 + data[0] * size; i < data[1] && offset + size <= data.Length; i++, offset += size)
            {
                ItemStack stack = ItemStack.Read(data, offset, size);

                if (stack.X < equipment.Length)
                    equipment[stack.X] = database.Get(stack.ItemId);
            }

            return equipment;
        }
        public static byte[] LoadStash(int page) => Load(StashPageKey(page));
        public static int LoadLevel() => LoadLevel(s_slot);
        public static int LoadExperience() => PlayerPrefs.GetInt(Key(s_slot, ExperienceKey), 0);
        public static byte LoadClass() => LoadClass(s_slot);
        public static string LoadName() => LoadName(s_slot);
        public static byte LoadSkillA() => HasTree ? (byte)PlayerPrefs.GetInt(Key(s_slot, SkillAKey), 0) : (byte)0;
        public static byte LoadSkillB() => HasTree ? (byte)PlayerPrefs.GetInt(Key(s_slot, SkillBKey), 1) : (byte)1;
        public static int LoadPerkMask() => HasTree ? PlayerPrefs.GetInt(Key(s_slot, PerksKey), 1) : 0;
        public static long LoadSpellLayout() => !HasTree ? ClassConfig.DefaultSpellLayout : long.TryParse(PlayerPrefs.GetString(Key(s_slot, SpellSlotsKey), string.Empty), out long layout) ? layout
            : PlayerPrefs.HasKey(Key(s_slot, SpellsKey)) ? LayoutFromMask(PlayerPrefs.GetInt(Key(s_slot, SpellsKey))) : ClassConfig.DefaultSpellLayout;
        public static byte[] LoadTree()
        {
            string text = PlayerPrefs.GetString(Key(s_slot, TreeKey), string.Empty);

            try
            {
                return Convert.FromBase64String(text);
            }
            catch (FormatException)
            {
                return Array.Empty<byte>();
            }
        }

        /// A build saved before the class tree named subclass entries: it is dropped with the subclasses.
        private static bool HasTree => PlayerPrefs.HasKey(Key(s_slot, TreeKey));

        public static void SelectSlot(int slot)
        {
            s_slot = slot;
            PlayerPrefs.SetInt(SlotKey, slot);
            PlayerPrefs.Save();
        }

        /// A new character is only its class and nickname; the kit, stash and build start from the class defaults on the first hub visit.
        public static void CreateCharacter(int slot, byte classId, string name)
        {
            DeleteCharacter(slot);
            PlayerPrefs.SetInt(Key(slot, ClassKey), classId);
            PlayerPrefs.SetString(Key(slot, NameKey), name);
            PlayerPrefs.SetInt(Key(slot, LevelKey), 1);
            PlayerPrefs.Save();
        }

        public static void DeleteCharacter(int slot)
        {
            foreach (string name in new[] { KitKey, LevelKey, ExperienceKey, ClassKey, NameKey, SkillAKey, SkillBKey, PerksKey, SpellsKey, SpellSlotsKey, SubclassKey, TreeKey })
                PlayerPrefs.DeleteKey(Key(slot, name));

            for (int page = 0; page < PlayerSessionComponent.SharedStashPage; page++)
                PlayerPrefs.DeleteKey(StashPageKey(slot, page));

            PlayerPrefs.Save();
        }

        public static void SaveBuild(int skillA, int skillB, int perkMask, long spellLayout, byte[] tree)
        {
            PlayerPrefs.SetString(Key(s_slot, TreeKey), Convert.ToBase64String(tree));
            PlayerPrefs.SetInt(Key(s_slot, SkillAKey), skillA);
            PlayerPrefs.SetInt(Key(s_slot, SkillBKey), skillB);
            PlayerPrefs.SetInt(Key(s_slot, PerksKey), perkMask);
            PlayerPrefs.SetString(Key(s_slot, SpellSlotsKey), spellLayout.ToString());
        }

        public static void SaveKit(InventoryComponent inventory) => Save(Key(s_slot, KitKey), inventory);
        public static void SaveStash(int page, InventoryComponent inventory) => Save(StashPageKey(page), inventory);

        public static void SaveProfile(int level, int experience, int classId, string name)
        {
            PlayerPrefs.SetInt(Key(s_slot, LevelKey), level);
            PlayerPrefs.SetInt(Key(s_slot, ExperienceKey), experience);
            PlayerPrefs.SetInt(Key(s_slot, ClassKey), classId);
            PlayerPrefs.SetString(Key(s_slot, NameKey), name);
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(Key(s_slot, KitKey));
            for (int page = 0; page < PlayerSessionComponent.SharedStashPage; page++)
                PlayerPrefs.DeleteKey(StashPageKey(page));

            PlayerPrefs.DeleteKey(Key(s_slot, LevelKey));
            PlayerPrefs.DeleteKey(Key(s_slot, ExperienceKey));
        }

        /// Layout: [bagCount][equipmentCount][items...]
        public static byte[] Serialize(InventoryComponent inventory)
        {
            inventory.Serialize(s_buffer, out int bagCount, out int equipmentCount);
            int length = (bagCount + equipmentCount) * ItemStack.ByteSize;
            byte[] data = new byte[length + 2];
            data[0] = (byte)bagCount;
            data[1] = (byte)equipmentCount;
            Array.Copy(s_buffer, 0, data, 2, length);

            return data;
        }

        public static void Deserialize(InventoryComponent inventory, byte[] data, int length)
        {
            if (data == null || length < 2)
            {
                inventory.Clear();

                return;
            }

            // The exact payload size tells the item format apart, see InventoryComponent.Deserialize.
            byte[] items = new byte[length - 2];
            Array.Copy(data, 2, items, 0, items.Length);
            inventory.Deserialize(items, data[0], data[1]);
        }

        /// Every account (see GameServer.Account) has its own keys. The first slot keeps the keys of the single character the account used to have, so old saves load into it.
        private static string Key(int slot, string name)
        {
            return GameServer.Account + (slot == 0 ? "dad." + name : $"dad{slot + 1}.{name}");
        }

        /// The shared page has one key for the whole account; a character's own pages are kept under its slot.
        private static string StashPageKey(int page) => page == PlayerSessionComponent.SharedStashPage ? GameServer.Account + "dad.shared" : StashPageKey(s_slot, page);

        /// The first page keeps the key of the single stash it used to be, so old saves load into it.
        private static string StashPageKey(int slot, int page)
        {
            return Key(slot, page == 0 ? StashKey : StashKey + (page + 1));
        }

        /// Item ids are positions in the item list. Version 2 cut the old clothes out of it, version 3 every weapon but eight,
        /// version 4 every outfit but the veinworker one and all jewelry, version 5 every clothing piece but the head ones;
        /// everything behind a cut moved up: older saves get their ids shifted and lose the items that no longer exist.
        private static void Migrate()
        {
            int version = PlayerPrefs.GetInt(ItemsKey, 1);

            if (version >= ItemsVersion)
                return;

            for (int slot = 0; slot < SlotCount; slot++)
            {
                Migrate(Key(slot, KitKey), version);

                for (int page = 0; page < LegacyStashPages; page++)
                    Migrate(StashPageKey(slot, page), version);
            }

            PlayerPrefs.SetInt(ItemsKey, ItemsVersion);
            PlayerPrefs.Save();
        }

        private static void Migrate(string key, int version)
        {
            byte[] data = Load(key);
            int count = data.Length < 2 ? 0 : data[0] + data[1];

            if (count == 0)
                return;

            int size = (data.Length - 2) / count;
            List<byte> result = new() { 0, 0 };

            for (int i = 0; i < count; i++)
            {
                int offset = 2 + i * size;
                int id = data[offset] | (data[offset + 1] << 8);

                for (int step = version; step < ItemsVersion && id != 0; step++)
                    id = step == 1 ? MigrateClothes(id) : Remove(id, step == 2 ? s_removedWeapons : step == 3 ? s_removedOutfits : s_removedClothes);

                if (id == 0)
                    continue;

                data[offset] = (byte)id;
                data[offset + 1] = (byte)(id >> 8);
                result.AddRange(new ArraySegment<byte>(data, offset, size));
                result[i < data[0] ? 0 : 1]++;
            }

            PlayerPrefs.SetString(key, Convert.ToBase64String(result.ToArray()));
        }

        /// Items of the pages past the current count move onto the remaining pages in turn (the bigger pages take them, overlapping
        /// spots are repacked on load); the old keys are deleted.
        private static void MergeLegacyPages()
        {
            for (int slot = 0; slot < SlotCount; slot++)
            {
                for (int page = PlayerSessionComponent.SharedStashPage; page < LegacyStashPages; page++)
                {
                    string key = StashPageKey(slot, page);

                    if (!PlayerPrefs.HasKey(key))
                        continue;

                    string target = StashPageKey(slot, page % PlayerSessionComponent.SharedStashPage);
                    byte[] merged = AppendBag(Load(target), Load(key));

                    if (merged != null)
                        PlayerPrefs.SetString(target, Convert.ToBase64String(merged));

                    PlayerPrefs.DeleteKey(key);
                }
            }

            PlayerPrefs.Save();
        }

        /// Bag items of both (equipment-free) saves; null when the second adds nothing or the two use different item formats.
        private static byte[] AppendBag(byte[] first, byte[] second)
        {
            int firstCount = first.Length < 2 ? 0 : first[0];
            int secondCount = second.Length < 2 ? 0 : second[0];

            if (secondCount == 0)
                return null;

            int size = (second.Length - 2) / secondCount;

            if (firstCount > 0 && (first.Length - 2) / firstCount != size)
                return null;

            byte[] result = new byte[2 + (firstCount + secondCount) * size];
            result[0] = (byte)(firstCount + secondCount);
            Array.Copy(first, 2, result, 2, firstCount * size);
            Array.Copy(second, 2, result, 2 + firstCount * size, secondCount * size);

            return result;
        }

        /// The removed clothes sat in three runs of the old list: 17-36, 59 and 72-97.
        private static int MigrateClothes(int id)
        {
            return id switch
            {
                <= 16 => id,
                <= 36 => 0,
                <= 58 => id - 20,
                59 => 0,
                <= 71 => id - 21,
                <= 97 => 0,
                _ => id - 47
            };
        }

        private static int Remove(int id, int[] removed)
        {
            int index = Array.BinarySearch(removed, id);

            return index >= 0 ? 0 : id + index + 1;
        }

        /// Old saves kept only which spells sat in which wheel: they take its slots in spell order.
        private static long LayoutFromMask(int mask)
        {
            long layout = 0;

            for (int wheel = 0; wheel < ClassConfig.WheelCount; wheel++)
            {
                for (int spell = 0, slot = wheel * ClassConfig.SpellWheelSize; spell < ClassConfig.WheelBits && slot < (wheel + 1) * ClassConfig.SpellWheelSize; spell++)
                {
                    if ((mask & ClassConfig.WheelBit(wheel, spell)) != 0)
                        layout = ClassConfig.SetSlotSpell(layout, slot++, spell);
                }
            }

            return layout;
        }

        private static void Save(string key, InventoryComponent inventory)
        {
            PlayerPrefs.SetString(key, Convert.ToBase64String(Serialize(inventory)));
            PlayerPrefs.Save();
        }

        private static byte[] Load(string key)
        {
            string text = PlayerPrefs.GetString(key, string.Empty);

            if (string.IsNullOrEmpty(text))
                return Array.Empty<byte>();

            try
            {
                return Convert.FromBase64String(text);
            }
            catch (FormatException)
            {
                return Array.Empty<byte>();
            }
        }
    }
}
