using System;
using Game.Scripts.Battle;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    [CreateAssetMenu(menuName = "Game/Dungeon/Consumable Item")]
    public sealed class ConsumableItemConfig : ItemConfig
    {
        public override ItemKind Kind => ItemKind.Consumable;
        public ConsumableEffect Effect => _effect;
        /// Drunk from a bottle, unlike a bandage.
        public bool IsDrink => _effect is not (ConsumableEffect.HealInstant or ConsumableEffect.Light);
        /// A torch: shines Magnitude metres around, burns Duration seconds in hand or thrown down.
        public bool IsLight => _effect == ConsumableEffect.Light;
        public override bool IsAimed => IsLight;
        /// A marrow serum: heals to full instead of only the recoverable part a bandage brings back.
        public bool IsFullHeal => _effect == ConsumableEffect.HealInstant && _magnitude >= 100f;
        /// Bandages and serums heal by hand (physical healing), potions by magic; empty for what heals nothing.
        public string HealingLabel => _effect switch
        {
            ConsumableEffect.HealInstant => Healing(true),
            ConsumableEffect.HealOverTime => Healing(false),
            _ => string.Empty
        };
        public float Magnitude => _magnitude;
        public float Duration => _duration;
        public float UseTime => _useTime;

        [SerializeField]
        private ConsumableEffect _effect;

        [SerializeField]
        private float _magnitude = 20f;

        [SerializeField]
        private float _duration = 12f;

        [SerializeField]
        private float _useTime = 1f;

        public override bool CanEquip(EquipSlot slot)
        {
            return slot is >= EquipSlot.Utility1 and <= EquipSlot.Utility6;
        }
    }
}
