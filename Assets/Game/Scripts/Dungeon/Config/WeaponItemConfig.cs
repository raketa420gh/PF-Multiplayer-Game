using System;
using Game.Scripts.Battle;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    [CreateAssetMenu(menuName = "Game/Dungeon/Weapon Item")]
    public sealed class WeaponItemConfig : ItemConfig
    {
        public override ItemKind Kind => ItemKind.Weapon;
        public WeaponConfig Weapon => _weapon;
        public override WeaponSoundConfig Sounds => _weapon != null ? _weapon.Sounds : null;
        /// Combat configs of the weapon with a shield in the off hand, indexed by the shield's ShieldIndex; null = none.
        public WeaponConfig[] WeaponsWithShield => _weaponsWithShield;
        /// Which entry of the main weapon's WeaponsWithShield a shield selects: shields differ in model and block.
        public int ShieldIndex => _shieldIndex;
        public WeaponClass WeaponClass => _weaponClass;
        public bool IsTwoHanded => _isTwoHanded;
        public bool IsOffHand => _isOffHand;
        public float MoveSpeedPenalty => _moveSpeedPenalty;
        public DamageType DamageType => _damageType;
        public float LightRange => _lightRange;
        /// Held to cast readied spells; a staff is a focus only when it is a magical one.
        public bool IsFocus => _isFocus;
        /// Classes that may wield the weapon on top of its weapon class; empty means every class allowed that weapon class.
        public ClassConfig[] Classes => _classes;
        /// Classes that wield the weapon without mastery of its weapon class.
        public ClassConfig[] OpenTo => _openTo;
        /// Ammunition taken from the bag in this order (loose arrows before a quiver); none means it never runs out.
        public ItemConfig[] Ammo => _ammo;
        /// Turn of the model lying on the ground (shields: face up).
        public Vector3 GroundEuler => _groundEuler;
        /// Shift of the turned model that sets it on the ground.
        public Vector3 GroundOffset => _groundOffset;
        /// Turn that brings the model to the frame it is carried on the back in: z along a weapon from its grip, x across its
        /// flat; a shield's face to -z, its top to y.
        public Vector3 CarryEuler => _carryEuler;
        /// The carried model's bounds in that frame.
        public Bounds CarryBounds => new(_carryCenter, _carrySize);

        [SerializeField]
        private WeaponConfig _weapon;

        [SerializeField]
        private WeaponConfig[] _weaponsWithShield = Array.Empty<WeaponConfig>();

        [SerializeField]
        private int _shieldIndex;

        [SerializeField]
        private WeaponClass _weaponClass;

        [SerializeField]
        private bool _isTwoHanded;

        [SerializeField]
        private bool _isOffHand;

        [SerializeField]
        private float _moveSpeedPenalty;

        [SerializeField]
        private DamageType _damageType = DamageType.Physical;

        [SerializeField]
        private float _lightRange;

        [SerializeField]
        private bool _isFocus;

        [SerializeField]
        private ClassConfig[] _classes = Array.Empty<ClassConfig>();

        [SerializeField]
        private ClassConfig[] _openTo = Array.Empty<ClassConfig>();

        [SerializeField]
        private ItemConfig[] _ammo = Array.Empty<ItemConfig>();

        [SerializeField]
        private Vector3 _groundEuler;

        [SerializeField]
        private Vector3 _groundOffset;

        [SerializeField]
        private Vector3 _carryEuler;

        [SerializeField]
        private Vector3 _carryCenter;

        [SerializeField]
        private Vector3 _carrySize;

        public override bool CanEquip(EquipSlot slot)
        {
            bool isMain = slot is EquipSlot.Weapon1Main or EquipSlot.Weapon2Main;
            bool isOff = slot is EquipSlot.Weapon1Off or EquipSlot.Weapon2Off;

            return _isOffHand ? isOff : isMain;
        }

        /// The combat config the weapon fights with when the off hand holds that item.
        public WeaponConfig GetWeapon(WeaponItemConfig off)
        {
            bool hasShield = off != null && off.WeaponClass == WeaponClass.Shield && off.ShieldIndex < _weaponsWithShield.Length;

            return hasShield && _weaponsWithShield[off.ShieldIndex] != null ? _weaponsWithShield[off.ShieldIndex] : _weapon;
        }

        /// The weapon mask (ClassConfig.WeaponMask) opens it by its weapon class, or by the magical trait for a focus; some classes need neither.
        public bool Fits(ClassConfig config, int weaponMask)
        {
            bool isOpen = (weaponMask & (1 << (int)_weaponClass)) != 0 || (_isFocus && (weaponMask & ClassConfig.MagicBit) != 0) || Array.IndexOf(_openTo, config) >= 0;

            return isOpen && (_classes.Length == 0 || Array.IndexOf(_classes, config) >= 0);
        }
    }
}
