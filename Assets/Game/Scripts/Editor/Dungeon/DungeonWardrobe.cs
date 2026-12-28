using System;
using System.Collections.Generic;
using System.Linq;
using Game.Scripts.Battle;
using Game.Scripts.Dungeon;
using UnityEngine;

namespace Game.Scripts.Editor.Dungeon
{
    /// The class clothes (two sets for each class), the cloaks and the rings. A garment's name is one for everything: the mesh in the FBX of its
    /// set (Tools/ClothGen), its OutfitPart and its ArmorVisual. Rings have no look on the body.
    internal static class DungeonWardrobe
    {
        public const string Rings = "Rings";
        public const string Cloaks = "Cloaks";

        internal readonly struct Garment
        {
            public readonly string Set;
            public readonly string Mesh;
            public readonly string Name;
            public readonly EquipSlot Slot;
            public readonly ArmorType Type;
            public readonly string Class;
            public readonly float Armor;
            public readonly float MagicResist;
            /// Move speed it gives; negative for what weighs.
            public readonly float Move;
            /// Own stat at Common; the rarity multiplies it (ItemConfig.NativeScale).
            public readonly StatModifier Native;
            public readonly string Sounds;
            public readonly BodyRegion Covers;
            public readonly string Description;
            public readonly StatModifier[] Modifiers;

            public bool IsRing => Set == Rings;

            public Garment(string set, string mesh, string name, EquipSlot slot, ArmorType type, string @class, float armor, float magicResist, float move, StatModifier native,
                string sounds, BodyRegion covers, string description, params StatModifier[] modifiers)
            {
                Set = set;
                Mesh = mesh;
                Name = name;
                Slot = slot;
                Type = type;
                Class = @class;
                Armor = armor;
                MagicResist = magicResist;
                Move = move;
                Native = native;
                Sounds = sounds;
                Covers = covers;
                Description = description;
                Modifiers = modifiers;
            }
        }

        public static IEnumerable<Garment> Worn => Garments.Where(garment => !garment.IsRing);

        /// In the order of OutfitPart; new ones go at the end of the item list, never in the middle (saved ids).
        public static readonly Garment[] Garments =
        {
            // Company: Mercenary, plate.
            new("Company", "CompanyHead", "Company Kettle Hat", EquipSlot.Head, ArmorType.Plate, "Mercenary", 30f, 0f, -6f, new StatModifier(StatType.Vitality, 1f), "treasure_l", BodyRegion.None, "The regiment is gone. The dents are still on the roll.", new StatModifier(StatType.HeadshotReduction, 0.12f)),
            new("Company", "CompanyChest", "Company Brigandine", EquipSlot.Chest, ArmorType.Plate, "Mercenary", 66f, 0f, -14f, new StatModifier(StatType.Strength, 1f), "treasure_l", BodyRegion.UpperArms, "The red faded, the pay never came."),
            new("Company", "CompanyHands", "Company Gauntlets", EquipSlot.Hands, ArmorType.Plate, "Mercenary", 22f, 0f, -4f, new StatModifier(StatType.Strength, 1f), "treasure_l", BodyRegion.Hands, "Two hands on the hilt, no hand on the flag."),
            new("Company", "CompanyLegs", "Company Cuisses", EquipSlot.Legs, ArmorType.Plate, "Mercenary", 34f, 0f, -11f, new StatModifier(StatType.Vitality, 1f), "treasure_l", BodyRegion.Thighs | BodyRegion.Calves, "Made to stand in a line. There is no line any more."),
            new("Company", "CompanyFeet", "Company Greaves", EquipSlot.Feet, ArmorType.Plate, "Mercenary", 20f, 0f, 2f, new StatModifier(StatType.Agility, 1f), "treasure_l", BodyRegion.Feet, "They have marched home once. There was no one there."),
            // Hewer: Mercenary, leather.
            new("Hewer", "HewerHead", "Hewer's Cap", EquipSlot.Head, ArmorType.Leather, "Mercenary", 16f, 0f, -2f, new StatModifier(StatType.Vitality, 1f), "leather", BodyRegion.None, "The head is for deciding where to strike. One layer is enough.", new StatModifier(StatType.HeadshotReduction, 0.06f)),
            new("Hewer", "HewerChest", "Hewer's Jerkin", EquipSlot.Chest, ArmorType.Leather, "Mercenary", 40f, 0f, -6f, new StatModifier(StatType.Strength, 1f), "leather", BodyRegion.UpperArms, "Laced loose on the axe side."),
            new("Hewer", "HewerHands", "Hewer's Bracers", EquipSlot.Hands, ArmorType.Leather, "Mercenary", 12f, 0f, -1f, new StatModifier(StatType.Dexterity, 1f), "leather", BodyRegion.None, "Bare fingers know the haft better."),
            new("Hewer", "HewerLegs", "Hewer's Breeches", EquipSlot.Legs, ArmorType.Leather, "Mercenary", 22f, 0f, -4f, new StatModifier(StatType.Strength, 1f), "leather", BodyRegion.Thighs | BodyRegion.Calves, "Patched with the man before."),
            new("Hewer", "HewerFeet", "Hewer's Boots", EquipSlot.Feet, ArmorType.Leather, "Mercenary", 12f, 0f, 5f, new StatModifier(StatType.Agility, 1f), "leather", BodyRegion.Feet, "A step in, a blow, a step out."),
            // College: Archivist, cloth.
            new("College", "CollegeHead", "College Cap", EquipSlot.Head, ArmorType.Cloth, "Archivist", 9f, 8f, 0f, new StatModifier(StatType.Knowledge, 1f), "fabric", BodyRegion.None, "The rank was taken. The cap he kept."),
            new("College", "CollegeChest", "College Robe", EquipSlot.Chest, ArmorType.Cloth, "Archivist", 22f, 16f, -3f, new StatModifier(StatType.Knowledge, 1f), "fabric", BodyRegion.UpperArms, "The eye on the stole looks at what it was forbidden to read."),
            new("College", "CollegeHands", "College Cuffs", EquipSlot.Hands, ArmorType.Cloth, "Archivist", 7f, 5f, 0f, new StatModifier(StatType.Dexterity, 1f), "fabric", BodyRegion.None, "Ink does not come out. Neither does ash."),
            new("College", "CollegeLegs", "College Hose", EquipSlot.Legs, ArmorType.Cloth, "Archivist", 12f, 7f, -1f, new StatModifier(StatType.Spirit, 1f), "fabric", BodyRegion.Thighs | BodyRegion.Calves, "For long nights on a stone floor."),
            new("College", "CollegeFeet", "College Shoes", EquipSlot.Feet, ArmorType.Cloth, "Archivist", 8f, 4f, 6f, new StatModifier(StatType.Agility, 1f), "fabric", BodyRegion.Feet, "Soft enough for a sleeping library."),
            // Vault: Archivist, leather.
            new("Vault", "VaultHead", "Vault Keeper's Cap", EquipSlot.Head, ArmorType.Leather, "Archivist", 13f, 4f, -1f, new StatModifier(StatType.Knowledge, 1f), "leather", BodyRegion.None, "The glasses are for small script and flying dust.", new StatModifier(StatType.HeadshotReduction, 0.04f)),
            new("Vault", "VaultChest", "Vault Keeper's Coat", EquipSlot.Chest, ArmorType.Leather, "Archivist", 32f, 8f, -5f, new StatModifier(StatType.Vitality, 1f), "leather", BodyRegion.UpperArms, "Three scrolls on the strap: two to read, one to burn."),
            new("Vault", "VaultHands", "Vault Keeper's Gloves", EquipSlot.Hands, ArmorType.Leather, "Archivist", 10f, 3f, -1f, new StatModifier(StatType.Dexterity, 1f), "leather", BodyRegion.Hands, "Old paper does not forgive bare skin."),
            new("Vault", "VaultLegs", "Vault Keeper's Trousers", EquipSlot.Legs, ArmorType.Leather, "Archivist", 17f, 4f, -3f, new StatModifier(StatType.Spirit, 1f), "leather", BodyRegion.Thighs | BodyRegion.Calves, "Worn through at the lowest shelf."),
            new("Vault", "VaultFeet", "Vault Keeper's Boots", EquipSlot.Feet, ArmorType.Leather, "Archivist", 10f, 3f, 5f, new StatModifier(StatType.Agility, 1f), "leather", BodyRegion.Feet, "The ash of the archive never quite shakes off."),
            // Distiller: Alchemist, leather.
            new("Distiller", "DistillerHead", "Distiller's Headwrap", EquipSlot.Head, ArmorType.Leather, "Alchemist", 13f, 3f, -1f, new StatModifier(StatType.Knowledge, 1f), "leather", BodyRegion.None, "The brows burned off in the first year.", new StatModifier(StatType.HeadshotReduction, 0.04f)),
            new("Distiller", "DistillerChest", "Distiller's Apron", EquipSlot.Chest, ArmorType.Leather, "Alchemist", 36f, 5f, -6f, new StatModifier(StatType.Vitality, 1f), "leather", BodyRegion.UpperArms, "Every stain is a recipe that did not work."),
            new("Distiller", "DistillerHands", "Distiller's Gloves", EquipSlot.Hands, ArmorType.Leather, "Alchemist", 12f, 2f, -1f, new StatModifier(StatType.Dexterity, 1f), "leather", BodyRegion.Hands, "Count the fingers before and after."),
            new("Distiller", "DistillerLegs", "Distiller's Trousers", EquipSlot.Legs, ArmorType.Leather, "Alchemist", 18f, 2f, -3f, new StatModifier(StatType.Vitality, 1f), "leather", BodyRegion.Thighs | BodyRegion.Calves, "Holes by acid, patches by hand."),
            new("Distiller", "DistillerFeet", "Distiller's Boots", EquipSlot.Feet, ArmorType.Leather, "Alchemist", 10f, 2f, 5f, new StatModifier(StatType.Agility, 1f), "leather", BodyRegion.Feet, "When it hisses, they are quick."),
            // Fumer: Alchemist, leather.
            new("Fumer", "FumerHead", "Fumer's Hood", EquipSlot.Head, ArmorType.Leather, "Alchemist", 13f, 7f, -1f, new StatModifier(StatType.Spirit, 1f), "leather", BodyRegion.None, "Breathe through the cloth. Speak later.", new StatModifier(StatType.HeadshotReduction, 0.04f)),
            new("Fumer", "FumerChest", "Fumer's Coat", EquipSlot.Chest, ArmorType.Leather, "Alchemist", 32f, 10f, -6f, new StatModifier(StatType.Knowledge, 1f), "leather", BodyRegion.UpperArms, "Waxed in three coats. The fourth is what ran down it."),
            new("Fumer", "FumerHands", "Fumer's Gauntlets", EquipSlot.Hands, ArmorType.Leather, "Alchemist", 11f, 4f, -1f, new StatModifier(StatType.Strength, 1f), "leather", BodyRegion.Hands, "For a throw that must not slip."),
            new("Fumer", "FumerLegs", "Fumer's Leggings", EquipSlot.Legs, ArmorType.Leather, "Alchemist", 16f, 4f, -3f, new StatModifier(StatType.Vitality, 1f), "leather", BodyRegion.Thighs | BodyRegion.Calves, "Smoke lies low. So does he."),
            new("Fumer", "FumerFeet", "Fumer's Boots", EquipSlot.Feet, ArmorType.Leather, "Alchemist", 10f, 3f, 5f, new StatModifier(StatType.Dexterity, 1f), "leather", BodyRegion.Feet, "Tight at the top: nothing pours in."),
            // Burier: Confessor, cloth.
            new("Burier", "BurierHead", "Burier's Hood", EquipSlot.Head, ArmorType.Cloth, "Confessor", 10f, 8f, 0f, new StatModifier(StatType.Spirit, 1f), "fabric", BodyRegion.None, "He saw them off with his face covered, so none would know him if they came back."),
            new("Burier", "BurierChest", "Burier's Vestment", EquipSlot.Chest, ArmorType.Cloth, "Confessor", 24f, 15f, -4f, new StatModifier(StatType.Spirit, 1f), "fabric", BodyRegion.UpperArms, "It was white before the first funeral."),
            new("Burier", "BurierHands", "Burier's Gloves", EquipSlot.Hands, ArmorType.Cloth, "Confessor", 7f, 5f, 0f, new StatModifier(StatType.Knowledge, 1f), "fabric", BodyRegion.Hands, "The last hands that touched them."),
            new("Burier", "BurierLegs", "Burier's Hose", EquipSlot.Legs, ArmorType.Cloth, "Confessor", 13f, 6f, -1f, new StatModifier(StatType.Vitality, 1f), "fabric", BodyRegion.Thighs | BodyRegion.Calves, "The knees give out before the prayer."),
            new("Burier", "BurierFeet", "Burier's Shoes", EquipSlot.Feet, ArmorType.Cloth, "Confessor", 8f, 4f, 6f, new StatModifier(StatType.Agility, 1f), "fabric", BodyRegion.Feet, "Slow behind the coffin. Quick on the way back."),
            // Penitent: Confessor, plate.
            new("Penitent", "PenitentHead", "Penitent's Coif", EquipSlot.Head, ArmorType.Plate, "Confessor", 27f, 2f, -5f, new StatModifier(StatType.Vitality, 1f), "treasure_l", BodyRegion.None, "Iron hears no excuses.", new StatModifier(StatType.HeadshotReduction, 0.1f)),
            new("Penitent", "PenitentChest", "Penitent's Hauberk", EquipSlot.Chest, ArmorType.Plate, "Confessor", 60f, 3f, -13f, new StatModifier(StatType.Spirit, 1f), "treasure_l", BodyRegion.UpperArms, "Each ring is a name. He knows them all."),
            new("Penitent", "PenitentHands", "Penitent's Manacles", EquipSlot.Hands, ArmorType.Plate, "Confessor", 20f, 1f, -4f, new StatModifier(StatType.Strength, 1f), "treasure_l", BodyRegion.Hands, "He put them on himself."),
            new("Penitent", "PenitentLegs", "Penitent's Chausses", EquipSlot.Legs, ArmorType.Plate, "Confessor", 32f, 1f, -10f, new StatModifier(StatType.Vitality, 1f), "treasure_l", BodyRegion.Thighs | BodyRegion.Calves, "The weight is the point."),
            new("Penitent", "PenitentFeet", "Penitent's Greaves", EquipSlot.Feet, ArmorType.Plate, "Confessor", 18f, 1f, 2f, new StatModifier(StatType.Agility, 1f), "treasure_l", BodyRegion.Feet, "The way down is also a pilgrimage."),
            // Deadwood: Huntsman, leather.
            new("Deadwood", "DeadwoodHead", "Deadwood Hood", EquipSlot.Head, ArmorType.Leather, "Huntsman", 13f, 2f, 0f, new StatModifier(StatType.Agility, 1f), "leather", BodyRegion.None, "Green as the woods used to be.", new StatModifier(StatType.HeadshotReduction, 0.04f)),
            new("Deadwood", "DeadwoodChest", "Deadwood Jerkin", EquipSlot.Chest, ArmorType.Leather, "Huntsman", 34f, 3f, -4f, new StatModifier(StatType.Dexterity, 1f), "leather", BodyRegion.UpperArms, "Four teeth on the chest. The fifth beast left with his."),
            new("Deadwood", "DeadwoodHands", "Deadwood Bracers", EquipSlot.Hands, ArmorType.Leather, "Huntsman", 11f, 1f, 0f, new StatModifier(StatType.Dexterity, 1f), "leather", BodyRegion.None, "The string sings past, not into, the arm."),
            new("Deadwood", "DeadwoodLegs", "Deadwood Leggings", EquipSlot.Legs, ArmorType.Leather, "Huntsman", 17f, 1f, -2f, new StatModifier(StatType.Agility, 1f), "leather", BodyRegion.Thighs | BodyRegion.Calves, "Thorns taught him the cut."),
            new("Deadwood", "DeadwoodFeet", "Deadwood Boots", EquipSlot.Feet, ArmorType.Leather, "Huntsman", 10f, 1f, 6f, new StatModifier(StatType.Agility, 1f), "leather", BodyRegion.Feet, "Wrapped, so the ground keeps quiet."),
            // Beastskin: Huntsman, leather.
            new("Beastskin", "BeastskinHead", "Beastskin Hat", EquipSlot.Head, ArmorType.Leather, "Huntsman", 17f, 1f, -2f, new StatModifier(StatType.Vitality, 1f), "leather", BodyRegion.None, "The stag was young. So was he.", new StatModifier(StatType.HeadshotReduction, 0.07f)),
            new("Beastskin", "BeastskinChest", "Beastskin Coat", EquipSlot.Chest, ArmorType.Leather, "Huntsman", 42f, 2f, -7f, new StatModifier(StatType.Vitality, 1f), "leather", BodyRegion.UpperArms, "The last pelts out of the forest."),
            new("Beastskin", "BeastskinHands", "Beastskin Mitts", EquipSlot.Hands, ArmorType.Leather, "Huntsman", 13f, 1f, -1f, new StatModifier(StatType.Strength, 1f), "leather", BodyRegion.None, "The trap bites the fur first."),
            new("Beastskin", "BeastskinLegs", "Beastskin Chaps", EquipSlot.Legs, ArmorType.Leather, "Huntsman", 22f, 1f, -4f, new StatModifier(StatType.Dexterity, 1f), "leather", BodyRegion.Thighs | BodyRegion.Calves, "Kneel in the snow, wait till it comes."),
            new("Beastskin", "BeastskinFeet", "Beastskin Boots", EquipSlot.Feet, ArmorType.Leather, "Huntsman", 13f, 1f, 4f, new StatModifier(StatType.Agility, 1f), "leather", BodyRegion.Feet, "They leave a trail the prey takes for its own."),
            // Gravedigger: Knave, leather.
            new("Gravedigger", "GravediggerHead", "Gravedigger's Cowl", EquipSlot.Head, ArmorType.Leather, "Knave", 13f, 2f, 0f, new StatModifier(StatType.Agility, 1f), "leather", BodyRegion.None, "The rag is not against being seen. It is against the smell.", new StatModifier(StatType.HeadshotReduction, 0.04f)),
            new("Gravedigger", "GravediggerChest", "Gravedigger's Doublet", EquipSlot.Chest, ArmorType.Leather, "Knave", 34f, 2f, -4f, new StatModifier(StatType.Dexterity, 1f), "leather", BodyRegion.UpperArms, "Buckled askew: dressed in the dark, as always."),
            new("Gravedigger", "GravediggerHands", "Gravedigger's Wraps", EquipSlot.Hands, ArmorType.Leather, "Knave", 11f, 1f, 0f, new StatModifier(StatType.Dexterity, 1f), "leather", BodyRegion.None, "The fingers stay bare for the rings of others."),
            new("Gravedigger", "GravediggerLegs", "Gravedigger's Breeches", EquipSlot.Legs, ArmorType.Leather, "Knave", 17f, 1f, -2f, new StatModifier(StatType.Vitality, 1f), "leather", BodyRegion.Thighs | BodyRegion.Calves, "Clay from seven parishes."),
            new("Gravedigger", "GravediggerFeet", "Gravedigger's Boots", EquipSlot.Feet, ArmorType.Leather, "Knave", 11f, 1f, 5f, new StatModifier(StatType.Agility, 1f), "leather", BodyRegion.Feet, "Taken from a man who no longer walked."),
            // Shroud: Knave, cloth.
            new("Shroud", "ShroudHead", "Shroud Wrappings", EquipSlot.Head, ArmorType.Cloth, "Knave", 10f, 6f, 1f, new StatModifier(StatType.Dexterity, 1f), "fabric", BodyRegion.None, "The dead take him for one of theirs. Mostly."),
            new("Shroud", "ShroudChest", "Shroud Windings", EquipSlot.Chest, ArmorType.Cloth, "Knave", 24f, 10f, -1f, new StatModifier(StatType.Dexterity, 1f), "fabric", BodyRegion.UpperArms, "One shroud is not enough. He dug up nine."),
            new("Shroud", "ShroudHands", "Shroud Bindings", EquipSlot.Hands, ArmorType.Cloth, "Knave", 7f, 3f, 0f, new StatModifier(StatType.Strength, 1f), "fabric", BodyRegion.None, "Tied with the teeth."),
            new("Shroud", "ShroudLegs", "Shroud Leggings", EquipSlot.Legs, ArmorType.Cloth, "Knave", 12f, 5f, 0f, new StatModifier(StatType.Agility, 1f), "fabric", BodyRegion.Thighs | BodyRegion.Calves, "The owner did not object."),
            new("Shroud", "ShroudFeet", "Shroud Footwraps", EquipSlot.Feet, ArmorType.Cloth, "Knave", 7f, 3f, 7f, new StatModifier(StatType.Agility, 1f), "fabric", BodyRegion.Feet, "The quietest step in the vein."),
            // Cloaks: anyone.
            new("Cloaks", "SoldierCloak", "Soldier's Cloak", EquipSlot.Back, ArmorType.Cloth, null, 14f, 2f, -3f, new StatModifier(StatType.Strength, 1f), "fabric", BodyRegion.None, "Two swords crossed on the back, so the rear ranks know whom to follow.", new StatModifier(StatType.MaxHealth, 2f)),
            new("Cloaks", "ScholarCloak", "Scholar's Cloak", EquipSlot.Back, ArmorType.Cloth, null, 9f, 12f, -2f, new StatModifier(StatType.Knowledge, 1f), "fabric", BodyRegion.None, "The eye looks back, for he does not.", new StatModifier(StatType.CooldownRecovery, 3f)),
            new("Cloaks", "ForesterCloak", "Forester's Cloak", EquipSlot.Back, ArmorType.Cloth, null, 10f, 4f, 0f, new StatModifier(StatType.Agility, 1f), "fabric", BodyRegion.None, "Torn on every branch of a wood that is no more.", new StatModifier(StatType.ProjectileReduction, 0.04f)),
            new("Cloaks", "MournerCloak", "Mourner's Cloak", EquipSlot.Back, ArmorType.Cloth, null, 9f, 10f, -2f, new StatModifier(StatType.Spirit, 1f), "fabric", BodyRegion.None, "Worn by those who walk last.", new StatModifier(StatType.BonusHealing, 1f)),
            new("Cloaks", "WaxedCloak", "Waxed Cloak", EquipSlot.Back, ArmorType.Cloth, null, 12f, 6f, -2f, new StatModifier(StatType.Vitality, 1f), "fabric", BodyRegion.None, "What drips from the ceiling runs off. What drips from the knife too.", new StatModifier(StatType.DebuffReduction, 0.05f)),
            // Rings: anyone; the own stat is never an attribute (DD-042).
            new("Rings", "FistRing", "Ring of the Fist", EquipSlot.Ring1, ArmorType.Cloth, null, 0f, 0f, 0f, new StatModifier(StatType.PhysicalPower, 1f), "treasure_s", BodyRegion.None, "Broad iron. It has met more teeth than fingers."),
            new("Rings", "BoneSignet", "Bone Signet", EquipSlot.Ring1, ArmorType.Cloth, null, 0f, 0f, 0f, new StatModifier(StatType.MagicalPower, 1f), "treasure_s", BodyRegion.None, "The seal reads backwards, as seals do. Forwards it says nothing."),
            new("Rings", "WidowsBand", "Widow's Band", EquipSlot.Ring1, ArmorType.Cloth, null, 0f, 0f, 0f, new StatModifier(StatType.MaxHealth, 2f), "treasure_s", BodyRegion.None, "He came back. She had already sold the bed."),
            new("Rings", "HeadsmansRing", "Headsman's Ring", EquipSlot.Ring1, ArmorType.Cloth, null, 0f, 0f, 0f, new StatModifier(StatType.PhysicalDamageBonus, 0.01f), "treasure_s", BodyRegion.None, "One notch for each clean blow. There are few."),
            new("Rings", "CandleRing", "Candle Ring", EquipSlot.Ring1, ArmorType.Cloth, null, 0f, 0f, 0f, new StatModifier(StatType.MagicalDamageBonus, 0.01f), "treasure_s", BodyRegion.None, "The amber keeps a small flame that never lit anything."),
            new("Rings", "RunnersLoop", "Runner's Loop", EquipSlot.Ring1, ArmorType.Cloth, null, 0f, 0f, 0f, new StatModifier(StatType.MoveSpeed, 1f), "treasure_s", BodyRegion.None, "A courier's token: let him pass, do not ask."),
            new("Rings", "TricksterRing", "Trickster's Ring", EquipSlot.Ring1, ArmorType.Cloth, null, 0f, 0f, 0f, new StatModifier(StatType.ActionSpeed, 1f), "treasure_s", BodyRegion.None, "Now it is on this finger. Now it is not."),
            new("Rings", "MercyRing", "Ring of Mercy", EquipSlot.Ring1, ArmorType.Cloth, null, 0f, 0f, 0f, new StatModifier(StatType.BonusHealing, 1f), "treasure_s", BodyRegion.None, "Given to sisters who did not look away."),
            new("Rings", "FletchersRing", "Fletcher's Ring", EquipSlot.Ring1, ArmorType.Cloth, null, 0f, 0f, 0f, new StatModifier(StatType.RangedDamageBonus, 0.01f), "treasure_s", BodyRegion.None, "A thumb ring, worn smooth on the string side.")
        };

        public static ItemDef Item(Garment garment)
        {
            bool isTall = garment.Slot is EquipSlot.Chest or EquipSlot.Back;

            return new ItemDef
            {
                Name = garment.Name, Kind = ItemKind.Armor, Set = garment.Set == Cloaks || garment.IsRing ? garment.Set : "Class", Description = garment.Description,
                Slot = garment.Slot, ArmorType = garment.Type, Armor = garment.Armor, MagicResist = garment.MagicResist, MovePenalty = -garment.Move,
                Classes = garment.Class != null ? new[] { garment.Class } : null, Native = garment.Native, Modifiers = garment.Modifiers.ToList(),
                Parts = garment.IsRing ? null : new[] { Enum.Parse<OutfitPart>(garment.Mesh) }, Visual = garment.IsRing ? ArmorVisual.None : Enum.Parse<ArmorVisual>(garment.Mesh),
                Material = "Outfit" + garment.Set, Mesh = garment.Mesh, Width = garment.IsRing ? 1 : 2, Height = garment.IsRing ? 1 : isTall ? 3 : 2,
                Value = garment.IsRing ? 40 : Mathf.RoundToInt(garment.Armor + garment.MagicResist), Glyph = garment.Slot.ToString().Substring(0, 2), Color = Color.white,
                RollsRarity = true, Sounds = garment.Sounds
            };
        }
    }
}
