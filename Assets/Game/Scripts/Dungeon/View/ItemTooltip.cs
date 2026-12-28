using System.Text;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// The sections of an item card, each drawn on its own plate by ItemCardView; empty ones are hidden.
    public struct ItemCard
    {
        public Color Rarity;
        public string Header;
        public string Stats;
        public string Affixes;
        public string Notes;
        public string Description;
        public string Footer;
    }

    /// Item card of a stack: centred header (name in the rarity colour, rarity and kind), base numbers in white,
    /// random modifiers each in the colour of its stat, notes, description and price.
    /// Stats always go in StatType order, so a stat sits at the same place on every card.
    public static class ItemTooltip
    {
        private const string Base = "#e8e4dc";
        private const string Muted = "#9a9286";
        private const string Gold = "#ffd98c";

        /// One colour per StatType, by index.
        private static readonly string[] s_statColors =
        {
            "#e0604c", "#ff8a5c", "#c79bff", "#6fa8ff", "#7fe08a", "#f2d46b", "#ff7a8a", "#b9c4d6", "#8fb3ff", "#5fe0c0",
            "#ff9a4d", "#b07cff", "#ffe27a", "#ff6f4f", "#d98cff", "#62d6ff", "#ffb870", "#d8e66b", "#ff5f8f", "#a0d8b0",
            "#9ec8e8", "#ffd0a0", "#a8e0e0", "#c8b8a0", "#8cf0a8"
        };

        private static readonly StringBuilder s_builder = new();
        private static readonly StatModifier[] s_affixes = new StatModifier[ItemAffixes.MaxCount];
        private static readonly float[] s_base = new float[(int)StatType.Count];
        private static readonly bool[] s_hasBase = new bool[(int)StatType.Count];

        public static string StatColor(StatType stat) => s_statColors[(int)stat];

        /// The whole card as one text, sections parted by gaps (merchant details).
        public static string Build(ItemDatabase database, ItemConfig config, ItemStack stack)
        {
            ItemCard card = BuildCard(database, config, stack);
            s_builder.Clear();

            string description = card.Description == null ? null : $"<align=center><color={Muted}><size=85%><i>{card.Description}</i></size></color>";

            foreach (string section in new[] { card.Header, card.Stats, card.Affixes, card.Notes, description, card.Footer })
            {
                if (string.IsNullOrEmpty(section))
                    continue;

                if (s_builder.Length > 0)
                    s_builder.Append("\n<size=55%> </size>\n");

                s_builder.Append(section);
            }

            return s_builder.ToString();
        }

        public static ItemCard BuildCard(ItemDatabase database, ItemConfig config, ItemStack stack)
        {
            s_builder.Clear();

            if (stack.IsHidden)
            {
                Line("<b>Unknown item</b>", Base, 115);

                return new ItemCard { Rarity = Color.gray, Header = Cut(), Description = "Not searched yet. Keep the container open to discover it." };
            }

            Color rarityColor = database.GetRarityColor(stack.RarityValue);
            string rarity = ColorUtility.ToHtmlStringRGB(rarityColor);
            ItemCard card = new() { Rarity = rarityColor, Description = string.IsNullOrEmpty(config.Description) ? null : config.Description };
            Line($"<b>{config.DisplayName}</b>", $"#{rarity}", 120);

            if (config is MapItemConfig)
            {
                card.Header = Cut();
                Line(stack.IsCharted ? "Being charted" : "Not charted", stack.IsCharted ? "#8fd" : Gold);
                card.Notes = Cut();

                return card;
            }

            int tier = Mathf.Max(0, stack.Rarity - (int)ItemRarity.Common);
            System.Array.Clear(s_base, 0, s_base.Length);
            System.Array.Clear(s_hasBase, 0, s_hasBase.Length);
            string effect = null;
            int damage = 0;
            string damageLabel = null;

            switch (config)
            {
                case WeaponItemConfig weapon:
                    Line($"<color=#{rarity}>{stack.RarityValue}</color>  {(weapon.IsTwoHanded ? "Two-handed" : weapon.IsOffHand ? "Off-hand" : "One-handed")} {weapon.WeaponClass}", Muted, 85);
                    Classes(weapon.Classes);

                    if (weapon.LightRange > 0f)
                        Line("Light source", Muted, 85);

                    damage = weapon.Weapon == null ? 0 : weapon.Weapon.Attacks.Length > 0 ? weapon.Weapon.Attacks[0].Damage + tier : weapon.Weapon.Ranged.MaxDamage + tier;
                    damageLabel = $"{weapon.DamageType} Damage";
                    AddBase(StatType.MoveSpeed, -weapon.MoveSpeedPenalty);
                    break;
                case ArmorItemConfig armor:
                    Line($"<color=#{rarity}>{stack.RarityValue}</color>  {(armor.IsRing ? "Ring" : armor.Slot == EquipSlot.Back ? "Cloak" : $"{armor.ArmorType} {armor.Slot}")}", Muted, 85);
                    Classes(armor.Classes);
                    AddBase(StatType.ArmorRating, armor.ArmorAt(stack.Rarity));
                    AddBase(StatType.MagicResistance, armor.MagicResistance);
                    AddBase(StatType.MoveSpeed, armor.MoveSpeedPenalty);
                    break;
                case ConsumableItemConfig consumable:
                    Line($"<color=#{rarity}>{stack.RarityValue}</color>  {config.Kind}", Muted, 85);

                    if (consumable.HealingLabel.Length > 0)
                        Line(consumable.HealingLabel, Muted, 85);

                    effect = consumable.Effect switch
                    {
                        ConsumableEffect.HealInstant when consumable.IsFullHeal => $"Heals to full after {consumable.UseTime:0.#}s",
                        ConsumableEffect.HealInstant => $"Recovers up to {consumable.Magnitude + tier * 4f:0} lost health after {consumable.UseTime:0.#}s",
                        ConsumableEffect.HealOverTime => $"Heals {consumable.Magnitude:0} over {Mathf.Max(1f, consumable.Duration - tier * 2.5f):0.#}s",
                        ConsumableEffect.Protection => $"Absorbs {consumable.Magnitude + tier * 5f:0} damage for {consumable.Duration:0}s",
                        ConsumableEffect.Invisibility => $"Invisible for {consumable.Duration + tier * 2f:0}s",
                        ConsumableEffect.Light => $"Lights {consumable.Magnitude:0} m around, burns {consumable.Duration:0}s",
                        _ => $"+{consumable.Magnitude:0} move speed for {consumable.Duration:0}s"
                    };
                    break;
                case UtilityItemConfig utility:
                    Line($"<color=#{rarity}>{stack.RarityValue}</color>  {utility.UtilityKind}", Muted, 85);
                    damage = utility.Damage;
                    damageLabel = "Thrown Damage";
                    break;
                default:
                    Line($"<color=#{rarity}>{stack.RarityValue}</color>  {config.Kind}", Muted, 85);
                    break;
            }

            card.Header = Cut();

            foreach (StatModifier modifier in config.Modifiers)
                AddBase(modifier.Stat, modifier.Value);

            StatModifier native = config.NativeAt(stack.Rarity);
            AddBase(native.Stat, native.Value);

            // Base numbers in white.
            if (damage > 0)
                Row(damageLabel, damage.ToString(), Base);

            for (StatType stat = 0; stat < StatType.Count; stat++)
            {
                if (s_hasBase[(int)stat])
                    Row(ItemAffixes.Label(stat), stat == StatType.ArmorRating ? $"{s_base[(int)stat]:0}" : ItemAffixes.Value(new StatModifier(stat, s_base[(int)stat])), Base);
            }

            if (effect != null)
                Line(effect, Base);

            card.Stats = Cut();

            // Random modifiers: each stat in its own colour.
            int affixCount = ItemAffixes.Roll(config, stack, s_affixes);

            for (StatType stat = 0; stat < StatType.Count; stat++)
            {
                for (int i = 0; i < affixCount; i++)
                {
                    if (s_affixes[i].Stat == stat)
                        Row(ItemAffixes.Label(stat), ItemAffixes.Value(s_affixes[i]), StatColor(stat));
                }
            }

            card.Affixes = Cut();

            // Whose soul heart it is: several may be carried at once.
            if (database.IsSoulHeart(stack) && DungeonContext.Instance != null && DungeonContext.Instance.LocalSession is { } session
                && PlayerSessionComponent.Find(session.Runner, stack.Seed) is { } fallen)
                Line(fallen.DisplayName, Gold);

            if (TreasureItemConfig.PurseOf(config) is { } purse)
                Row("Coins", $"{stack.Coins} / {purse.CoinCapacity}", Gold);

            card.Notes = Cut();
            Row("Value", $"<color={Gold}>{config.Value}g</color>", Muted, 85);
            Row("Sells for", $"<color={Gold}>{DungeonFormulas.SellPrice(config, stack)}g</color>", Muted, 85);
            Row("Size", $"{config.Width}x{config.Height}", Muted, 85);
            card.Footer = Cut();

            return card;
        }

        private static void AddBase(StatType stat, float value)
        {
            if (value == 0f)
                return;

            s_base[(int)stat] += value;
            s_hasBase[(int)stat] = true;
        }

        private static void Classes(ClassConfig[] classes)
        {
            if (classes.Length > 0)
                Line(string.Join(", ", System.Array.ConvertAll(classes, c => c.DisplayName)), Muted, 85);
        }

        /// A centred line.
        private static void Line(string text, string color, int size = 100)
        {
            s_builder.Append($"<align=center><color={color}><size={size}%>{text}</size></color>\n");
        }

        /// Label on the left and value on the right of one line: the zero line height puts the value back on the label's line.
        private static void Row(string label, string value, string color, int size = 100)
        {
            s_builder.Append($"<color={color}><size={size}%><align=left>{label}<line-height=0>\n<align=right>{value}</line-height></size></color>\n");
        }

        /// The text written since the last cut, without its last line break; null when nothing was written.
        private static string Cut()
        {
            while (s_builder.Length > 0 && s_builder[s_builder.Length - 1] == '\n')
                s_builder.Length--;

            string text = s_builder.Length > 0 ? s_builder.ToString() : null;
            s_builder.Clear();

            return text;
        }
    }
}
