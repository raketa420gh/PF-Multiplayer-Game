using Game.Scripts.Battle;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// Derived character numbers: class attributes + gear + perks + buffs run through the hexagram curves.
    public sealed class AdventurerStats : ICombatStats, StatusEffectComponent.IResistance
    {
        public const float MaxHeadshotReduction = 0.5f;
        /// Points of physical damage reduction a fury takes per percent of action speed it gives.
        private const float FuryExposure = 0.5f;

        public ClassStats Attributes => _attributes;
        public int MaxHealth => _maxHealth;
        public float ArmorRating => _armorRating;
        public float MagicResistance => _magicResistance;
        public float PhysicalReduction => _physicalReduction;
        public float MagicalReduction => _magicalReduction;
        public float MoveSpeedRating => _moveSpeedRating;
        public float MoveSpeedMultiplier => _moveSpeedMultiplier;
        public float PhysicalPower => _physicalPower;
        public float MagicalPower => _magicalPower;
        public float ActionSpeed => _actionSpeed;
        public float HandlingSpeed => _handlingSpeed;
        public float InteractionSpeed => _interactionSpeed;
        public float MagicalInteractionSpeed => _magicalInteractionSpeed;
        public float Perception => _perception;
        public float CooldownSpeed => _cooldownSpeed;
        public float CastSpeed => _castSpeed;
        public float PhysicalHealing => _physicalHealing;
        public float MagicalHealing => _magicalHealing;
        public int BonusCharges => _bonusCharges;
        /// Arrows, bolts and thrown weapons: damage on top of the physical one.
        public float RangedDamageMultiplier => 1f + _flat[(int)StatType.RangedDamageBonus];
        public float ReloadSpeed => Mathf.Max(0.4f, 1f + _flat[(int)StatType.ReloadSpeed] / 100f);
        public float DrawSpeed => Mathf.Max(0.4f, 1f + _flat[(int)StatType.DrawSpeed] / 100f);
        public float HeadshotBonus => _flat[(int)StatType.HeadshotDamage];
        /// Share of the damage of arrows, bolts and thrown weapons removed, on top of the armor.
        public float ProjectileReduction => Mathf.Clamp01(_flat[(int)StatType.ProjectileReduction]);
        /// Buffs and war cries the adventurer casts last this many times longer.
        public float BuffDuration => Mathf.Max(0f, 1f + _flat[(int)StatType.BuffDuration]);
        /// Share of the duration of harmful effects on the adventurer taken off.
        public float DebuffReduction => Mathf.Clamp01(_flat[(int)StatType.DebuffReduction]);
        /// Points taken off every hit after the percent reductions.
        public int FlatReduction => Mathf.Max(0, Mathf.RoundToInt(_flat[(int)StatType.FlatReduction]));
        /// Share of the damage of hits on the head that helmets absorb.
        public float HeadshotReduction => Mathf.Clamp(_flat[(int)StatType.HeadshotReduction], 0f, MaxHeadshotReduction);
        /// Health added to every healing prayer cast.
        public float BonusHealing => Mathf.Max(0f, _flat[(int)StatType.BonusHealing]);

        private ClassStats _attributes;
        private int _maxHealth = 100;
        private float _armorRating;
        private float _magicResistance;
        private float _physicalReduction;
        private float _magicalReduction;
        private float _moveSpeedRating = DungeonFormulas.BaseMoveSpeed;
        private float _moveSpeedMultiplier = 1f;
        private float _physicalPower;
        private float _physicalWeakness;
        private float _magicalPower;
        private float _actionSpeed = 1f;
        private float _handlingSpeed = 1f;
        private float _interactionSpeed = 1f;
        private float _magicalInteractionSpeed = 1f;
        private float _perception = 1f;
        private float _cooldownSpeed = 1f;
        private float _castSpeed = 1f;
        private float _physicalHealing = 1f;
        private float _magicalHealing = 1f;
        private int _bonusCharges;
        private readonly float[] _flat = new float[(int)StatType.Count];
        private readonly StatModifier[] _affixes = new StatModifier[ItemAffixes.MaxCount];
        private float _poisonScale = 1f;

        public float GetDamageMultiplier(DamageType type)
        {
            return type switch
            {
                DamageType.Physical => Mathf.Max(0f, 1f + DungeonFormulas.PowerBonus(_physicalPower) + _flat[(int)StatType.PhysicalDamageBonus] - _physicalWeakness),
                DamageType.Magical => 1f + DungeonFormulas.PowerBonus(_magicalPower) + _flat[(int)StatType.MagicalDamageBonus],
                _ => 1f
            };
        }

        /// activeWeaponSet is -1 when the weapons are put away, heldBeltSlot is -1 when no belt item is in hand; stacks of the
        /// subclass resource multiply the per-stack perks.
        public void Recalculate(ClassConfig config, InventoryComponent inventory, StatusEffectComponent effects, int activeWeaponSet, long perkRanks,
            ShapeshiftForm form = ShapeshiftForm.None, int perkMask = 0, int heldBeltSlot = -1, int stacks = 0, float[] perks = null)
        {
            System.Array.Clear(_flat, 0, _flat.Length);
            float armor = 0f;
            float magicResistance = 0f;
            float moveAdd = 0f;
            float armorMove = 0f;
            bool isPlated = false;

            for (int i = 0; inventory != null && i < InventoryComponent.EquipmentCapacity; i++)
            {
                ItemStack stack = inventory.Equipment[i];
                ItemConfig item = inventory.GetConfig(stack);

                if (item == null || !IsInUse((EquipSlot)i, activeWeaponSet, heldBeltSlot))
                    continue;

                int tier = Mathf.Max(0, stack.Rarity - (int)ItemRarity.Common);

                foreach (StatModifier modifier in item.Modifiers)
                    Apply(modifier);

                int affixCount = ItemAffixes.Roll(item, stack, _affixes);

                for (int a = 0; a < affixCount; a++)
                    Apply(_affixes[a]);

                if (item is ArmorItemConfig armorItem)
                {
                    armor += armorItem.ArmorRating + tier * 2f;
                    magicResistance += armorItem.MagicResistance;
                    armorMove += armorItem.MoveSpeedPenalty;
                    isPlated |= armorItem.ArmorType == ArmorType.Plate;
                }
                else if (item is WeaponItemConfig weaponItem)
                {
                    moveAdd -= weaponItem.MoveSpeedPenalty * (weaponItem.WeaponClass is WeaponClass.Spellbook or WeaponClass.Staff ? 1f - Perk(perks, PerkEffect.Pilgrim) : 1f);
                }
            }

            // A soul heart weighs on whoever carries it in the bag, though it is not worn.
            if (inventory != null && inventory.FindSoulHeart() >= 0)
            {
                foreach (StatModifier modifier in inventory.Database.SoulHeart.Modifiers)
                    Apply(modifier);
            }

            // A perk gives its share of the full value by its rank in the class tree.
            for (int i = 0; i < config.Perks.Length; i++)
            {
                if ((perkMask & (1 << i)) == 0)
                    continue;

                PerkDefinition perk = config.Perks[i];
                float scale = config.PerkScale(i, perkRanks) * (perk.IsPerStack ? stacks : 1f);

                foreach (StatModifier modifier in perk.Modifiers)
                    Apply(new StatModifier(modifier.Stat, modifier.Value * scale));
            }

            // Plate and leather weigh on the feet; drilled bodies carry them lighter, the unarmoured step quicker.
            moveAdd += armorMove * (1f - Perk(perks, PerkEffect.HeavyArmorTraining)) + (isPlated ? 0f : Perk(perks, PerkEffect.LightStep));
            _poisonScale = Mathf.Max(0f, 1f - Perk(perks, PerkEffect.PoisonResistance));

            float rage = Effect(effects, StatusEffectKind.Rage);
            float all = Effect(effects, StatusEffectKind.AllAttributes) - Effect(effects, StatusEffectKind.Cursed);
            float strength = Attribute(StatType.Strength) + Effect(effects, StatusEffectKind.Strength) + Effect(effects, StatusEffectKind.BullBlood) + rage + all;
            float vitality = Attribute(StatType.Vitality) + Effect(effects, StatusEffectKind.Vitality) + all;
            float spirit = Attribute(StatType.Spirit) + Effect(effects, StatusEffectKind.Spirit) + all;
            float knowledge = Attribute(StatType.Knowledge) + Effect(effects, StatusEffectKind.Knowledge) + all;
            float agility = Attribute(StatType.Agility) + Effect(effects, StatusEffectKind.Agility) - Effect(effects, StatusEffectKind.Sluggish) + all;
            float dexterity = Attribute(StatType.Dexterity) + Effect(effects, StatusEffectKind.Dexterity) + all;

            _attributes = new ClassStats(Mathf.RoundToInt(strength), Mathf.RoundToInt(vitality), Mathf.RoundToInt(spirit),
                Mathf.RoundToInt(knowledge), Mathf.RoundToInt(agility), Mathf.RoundToInt(dexterity));

            // Strength and Spirit only raise the powers; the damage bonus grows from the power alone.
            float order = Effect(effects, StatusEffectKind.BattleOrder);
            _physicalPower = strength + _flat[(int)StatType.PhysicalPower] + Effect(effects, StatusEffectKind.Power) + order + ThresholdPower(StatType.Strength);
            _physicalWeakness = Effect(effects, StatusEffectKind.PhysicalWeakness) * 0.01f;

            // Vitality
            float healthBonus = _flat[(int)StatType.MaxHealth] + Effect(effects, StatusEffectKind.Fortify) + FormHealthBonus(form);
            _maxHealth = Mathf.CeilToInt(DungeonFormulas.BaseHealth * DungeonFormulas.Scale(vitality, 1f) * (1f + healthBonus / 100f));

            _magicalPower = spirit + _flat[(int)StatType.MagicalPower] + order + ThresholdPower(StatType.Spirit);

            // Knowledge
            _castSpeed = Mathf.Max(0.4f, DungeonFormulas.Scale(knowledge, 0.8f)) * (1f + Effect(effects, StatusEffectKind.CastSpeed) / 100f);
            _bonusCharges = DungeonFormulas.BonusCharges(knowledge);

            // Agility: the only attribute that moves the feet.
            float haste = Effect(effects, StatusEffectKind.Haste) - Effect(effects, StatusEffectKind.Slow);
            float rating = DungeonFormulas.BaseMoveSpeed * DungeonFormulas.Scale(agility, 0.2f) + moveAdd + _flat[(int)StatType.MoveSpeed] + FormMoveAdd(form);
            rating *= 1f + (haste + rage * 0.7f) / 100f;
            _moveSpeedRating = Mathf.Min(rating, DungeonFormulas.MaxMoveSpeed);
            _moveSpeedMultiplier = Effect(effects, StatusEffectKind.Root) > 0f ? 0f : Mathf.Max(0.3f, _moveSpeedRating / DungeonFormulas.BaseMoveSpeed);

            // Dexterity: the only attribute that speeds up the hands.
            float fury = Effect(effects, StatusEffectKind.Fury);
            float quickness = Effect(effects, StatusEffectKind.ActionSpeed) + Effect(effects, StatusEffectKind.Mercury) + Effect(effects, StatusEffectKind.Onslaught)
                + Effect(effects, StatusEffectKind.Retaliation) + fury;
            _actionSpeed = Mathf.Max(0.4f, DungeonFormulas.Scale(dexterity, 0.5f) + _flat[(int)StatType.ActionSpeed] / 100f + quickness / 100f);

            // Edges: geometric mean of two neighbours on the ring.
            _physicalHealing = Mathf.Max(0.3f, DungeonFormulas.Scale(DungeonFormulas.Edge(strength, vitality), 0.6f));
            _magicalHealing = Mathf.Max(0.3f, DungeonFormulas.Scale(DungeonFormulas.Edge(vitality, spirit), 0.6f));
            _magicalInteractionSpeed = Mathf.Max(0.4f, DungeonFormulas.Scale(DungeonFormulas.Edge(spirit, knowledge), 1.5f));
            _perception = Mathf.Max(0.3f, DungeonFormulas.Scale(DungeonFormulas.Edge(knowledge, agility), 1f));
            _interactionSpeed = Mathf.Max(0.4f, DungeonFormulas.Scale(DungeonFormulas.Edge(agility, dexterity), 1.5f));
            _handlingSpeed = Mathf.Max(0.4f, DungeonFormulas.Scale(DungeonFormulas.Edge(dexterity, strength), 1f));

            // Gear only.
            _cooldownSpeed = Mathf.Max(0.4f, 1f + _flat[(int)StatType.CooldownRecovery] / 100f);
            _armorRating = (armor + _flat[(int)StatType.ArmorRating] + Effect(effects, StatusEffectKind.Armor))
                * (1f + Perk(perks, PerkEffect.FrostSkin) + Effect(effects, StatusEffectKind.ArmorPercent) / 100f);
            _magicResistance = DungeonFormulas.BaseMagicResistance + magicResistance + _flat[(int)StatType.MagicResistance];
            float rot = Effect(effects, StatusEffectKind.Rotting);
            _physicalReduction = DungeonFormulas.ArmorReduction(_armorRating) + (Effect(effects, StatusEffectKind.PhysicalReduction) - rage - rot - fury * FuryExposure) * 0.01f;
            _magicalReduction = DungeonFormulas.MagicReduction(_magicResistance) + (Effect(effects, StatusEffectKind.MagicalReduction) - rot) * 0.01f;

            float Attribute(StatType stat) => config.BaseStats.Get(stat) + _flat[(int)stat];
            float ThresholdPower(StatType attribute) => HasThreshold(attribute) ? DungeonFormulas.ThresholdPower : 0f;
        }

        /// Agility 30 ignores slows; Debuff Reduction shortens every harmful effect.
        public float GetDurationScale(StatusEffectKind kind)
        {
            if (kind == StatusEffectKind.Slow && HasThreshold(StatType.Agility))
                return 0f;

            return StatusEffectComponent.IsHarmful(kind) ? 1f - DebuffReduction : 1f;
        }

        /// Poison resistance, then the flat cut once per application, never below 1.
        public float ScaleDamage(StatusEffectKind kind, float damage)
        {
            damage *= kind == StatusEffectKind.Poison ? _poisonScale : 1f;

            return damage > 0f ? Mathf.Max(1f, damage - FlatReduction) : damage;
        }

        /// Altars answer to magic; doors, levers, portals and the rest to the hands.
        public float GetInteractionSpeed(bool isMagical)
        {
            return isMagical ? _magicalInteractionSpeed : _interactionSpeed;
        }

        public bool HasThreshold(StatType attribute)
        {
            return _attributes.Get(attribute) >= DungeonFormulas.Threshold;
        }

        public int ModifyIncomingDamage(int damage, in HitRequest request)
        {
            float reduction = request.DamageType switch
            {
                DamageType.Physical => _physicalReduction,
                DamageType.Magical => _magicalReduction,
                _ => 0f
            };

            float head = request.Zone == HitZone.Head ? HeadshotReduction : 0f;

            return Mathf.RoundToInt(damage * (1f - request.Pierce(reduction)) * (1f - head));
        }

        private static float FormHealthBonus(ShapeshiftForm form) => form == ShapeshiftForm.Rat ? -95f : 0f;

        private static float FormMoveAdd(ShapeshiftForm form) => form == ShapeshiftForm.Rat ? 30f : 0f;

        private static float Perk(float[] perks, PerkEffect effect)
        {
            return perks != null ? perks[(int)effect] : 0f;
        }

        private static float Effect(StatusEffectComponent effects, StatusEffectKind kind)
        {
            return effects != null ? effects.GetMagnitude(kind) : 0f;
        }

        /// Weapons, shields and belt items only count while they are in the hands; everything else is worn.
        private static bool IsInUse(EquipSlot slot, int activeWeaponSet, int heldBeltSlot)
        {
            return slot switch
            {
                EquipSlot.Weapon1Main or EquipSlot.Weapon1Off => activeWeaponSet == 0,
                EquipSlot.Weapon2Main or EquipSlot.Weapon2Off => activeWeaponSet == 1,
                >= EquipSlot.Utility1 and <= EquipSlot.Utility6 => (int)slot == heldBeltSlot,
                _ => true
            };
        }

        private void Apply(in StatModifier modifier)
        {
            _flat[(int)modifier.Stat] += modifier.Value;
        }
    }
}
