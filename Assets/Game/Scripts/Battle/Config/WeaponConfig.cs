using System;
using UnityEngine;

namespace Game.Scripts.Battle
{
    public enum WeaponKind
    {
        OneHanded,
        TwoHanded,
        Ranged
    }

    public enum HandSide
    {
        Right,
        Left
    }

    public enum WeaponSocket
    {
        RightHand,
        LeftHand,
        RightShield,
        LeftShield
    }

    /// How a guard takes a blow, by the Impact of the blow against the Stability of the block: less, equal, more.
    public enum BlockReaction : byte
    {
        None,
        Weak,
        Mid,
        Heavy
    }

    [Serializable]
    public sealed class WeaponAttachment
    {
        public GameObject Prefab => _prefab;
        public WeaponSocket Socket => _socket;

        [SerializeField]
        private GameObject _prefab;

        [SerializeField]
        private WeaponSocket _socket;
    }

    [Serializable]
    public sealed class MeleeAttackConfig
    {
        public float ActiveStart => _windupTime * _stretch.x;
        public float ActiveEnd => ActiveStart + _activeTime * _stretch.y;
        public float Duration => ActiveEnd + RecoveryTime;
        public float ComboWindowStart => _comboWindowStart;
        public float ComboWindowEnd => _comboWindowEnd;
        public int Damage => _damage;
        public float MoveMultiplier => _moveMultiplier;
        public float StaggerDuration => _staggerDuration;
        public float RecoveryTime => _recoveryTime * _stretch.z;
        /// Seconds of the recovery a queued swing waits out before it takes over from this one.
        public float ChainDelay => _chainDelay;
        /// How many times longer than in the clip the windup, the active phase and the recovery last.
        public Vector3 Stretch => _stretch;

        [SerializeField]
        private float _windupTime = 0.3f;

        [SerializeField]
        private float _activeTime = 0.2f;

        [SerializeField]
        private float _recoveryTime = 0.4f;

        [SerializeField]
        private float _comboWindowStart = 0.4f;

        [SerializeField]
        private float _comboWindowEnd = 0.75f;

        [SerializeField]
        private float _chainDelay;

        [SerializeField]
        private int _damage = 20;

        [SerializeField]
        private float _moveMultiplier = 0.6f;

        [SerializeField]
        private float _staggerDuration;

        [Header("Baked from animation clip (root space, standing, zero pitch)")]
        [SerializeField]
        private float _traceSampleRate = 60f;

        [SerializeField]
        private Vector3[] _traceBase = Array.Empty<Vector3>();

        [SerializeField]
        private Vector3[] _traceTip = Array.Empty<Vector3>();

        [NonSerialized]
        private Vector3 _stretch = Vector3.one;

        /// Tuning of the phases: the clip and the baked trace are played slower or faster along with them.
        public void SetStretch(Vector3 stretch)
        {
            _stretch = Vector3.Max(stretch, Vector3.one * 0.01f);
        }

        /// The moment of the attack clip shown at this time of the attack.
        public float ToClipTime(float time)
        {
            return time < ActiveStart ? time / _stretch.x
                : time < ActiveEnd ? _windupTime + (time - ActiveStart) / _stretch.y
                : _windupTime + _activeTime + (time - ActiveEnd) / _stretch.z;
        }

        /// The time of the attack at which the moment of its clip is shown.
        public float FromClipTime(float clipTime)
        {
            return clipTime < _windupTime ? clipTime * _stretch.x
                : clipTime < _windupTime + _activeTime ? ActiveStart + (clipTime - _windupTime) * _stretch.y
                : ActiveEnd + (clipTime - _windupTime - _activeTime) * _stretch.z;
        }

        /// How fast the clip runs at this time of the attack.
        public float GetClipPace(float time)
        {
            return 1f / (time < ActiveStart ? _stretch.x : time < ActiveEnd ? _stretch.y : _stretch.z);
        }

        public bool IsComboWindow(float time)
        {
            float clipTime = ToClipTime(time);

            return clipTime >= _comboWindowStart && clipTime <= _comboWindowEnd;
        }

        /// Screen-plane travel of the blade tip during the active phase (x right, y up), scaled by its share of the full
        /// motion: a short vector means the swing is mostly a thrust.
        public Vector2 GetSwingDirection(bool mirror)
        {
            if (!EvaluateTrace(ActiveStart, mirror, out _, out Vector3 from) || !EvaluateTrace(ActiveEnd, mirror, out _, out Vector3 to))
                return Vector2.zero;

            Vector3 delta = to - from;

            return delta.sqrMagnitude > 1e-6f ? new Vector2(delta.x, delta.y) / delta.magnitude : Vector2.zero;
        }

        public bool EvaluateTrace(float time, bool mirror, out Vector3 basePoint, out Vector3 tipPoint)
        {
            int count = Mathf.Min(_traceBase.Length, _traceTip.Length);

            if (count == 0)
            {
                basePoint = tipPoint = default;

                return false;
            }

            float sample = Mathf.Clamp(ToClipTime(time) * _traceSampleRate, 0f, count - 1);
            int index = Mathf.Min((int)sample, Mathf.Max(count - 2, 0));
            int next = Mathf.Min(index + 1, count - 1);
            float alpha = sample - index;

            basePoint = Vector3.LerpUnclamped(_traceBase[index], _traceBase[next], alpha);
            tipPoint = Vector3.LerpUnclamped(_traceTip[index], _traceTip[next], alpha);

            if (mirror)
            {
                basePoint.x = -basePoint.x;
                tipPoint.x = -tipPoint.x;
            }

            return true;
        }
    }

    [Serializable]
    public sealed class BlockConfig
    {
        public bool CanBlock => _canBlock;
        public float RaiseTime => _raiseTime;
        public int Stability => _stability;
        public float MoveMultiplier => _moveMultiplier;
        public float ReactionMoveMultiplier => _reactionMoveMultiplier;
        /// Seconds of the clip that brings the guard down after the block is let go; 0 = none, a crossfade does it.
        public float LowerTime => _lowerTime;
        /// The part of an attack's recovery a held block waits out before the guard may go up; 1 = the blow has to come to rest.
        public float AttackRecovery => _attackRecovery;

        [SerializeField]
        private bool _canBlock = true;

        [SerializeField]
        private float _raiseTime = 0.2f;

        [SerializeField, Tooltip("Clip seconds the weapon is knocked aside for; the reaction plays them at their own pace")]
        private float _impactDuration = 0.25f;

        [SerializeField, Tooltip("Clip seconds of the way back to the guard, stretched to the rest of the reaction")]
        private float _recoveryDuration = 0.35f;

        /// Impact Resistance of Dark and Darker, on the scale of WeaponConfig.Impact: it sets the reaction to a blocked blow.
        [SerializeField, Range(1, 10)]
        private int _stability = 3;

        [Header("Real seconds a blocked blow drives the guard away: the riposte window")]
        [SerializeField]
        private float _weakReaction = 0.45f;

        [SerializeField]
        private float _midReaction = 0.9f;

        [SerializeField]
        private float _heavyReaction = 1.3f;

        [SerializeField]
        private float _moveMultiplier = 0.55f;

        [SerializeField, Tooltip("Pace on foot while a blocked blow drives the guard away")]
        private float _reactionMoveMultiplier = 0.97f;

        [SerializeField]
        private float _lowerTime;

        [SerializeField, Range(0f, 1f), Tooltip("Part of an attack's recovery a held block waits out before the guard goes up")]
        private float _attackRecovery = 0.5f;

        public BlockReaction GetReaction(int impact)
        {
            return impact < _stability ? BlockReaction.Weak : impact == _stability ? BlockReaction.Mid : BlockReaction.Heavy;
        }

        public float GetReactionTime(BlockReaction reaction)
        {
            return reaction switch
            {
                BlockReaction.Weak => _weakReaction,
                BlockReaction.Mid => _midReaction,
                BlockReaction.Heavy => _heavyReaction,
                _ => 0f
            };
        }

        /// How fast the block impact clip runs at this time of the reaction.
        public float GetClipPace(BlockReaction reaction, float time)
        {
            return time < _impactDuration ? 1f : _recoveryDuration / Mathf.Max(GetReactionTime(reaction) - _impactDuration, 0.05f);
        }
    }

    [Serializable]
    public sealed class RangedConfig
    {
        public float MinDrawTime => _minDrawTime;
        public float FullDrawTime => _fullDrawTime;
        public float ReloadTime => _reloadTime;
        public bool IsManualReload => _isManualReload;
        /// Arrows ready at the hip; zero = no quiver, every draw has an arrow.
        public int QuiverSize => _quiverSize;
        public float RestockTime => _restockTime;
        public float MinSpeed => _minSpeed;
        public float MaxSpeed => _maxSpeed;
        public int MinDamage => _minDamage;
        public int MaxDamage => _maxDamage;
        public float Gravity => _gravity;
        public float Lifetime => _lifetime;
        public float DrawMoveMultiplier => _drawMoveMultiplier;
        public float StaggerDuration => _staggerDuration;
        /// The muzzle in the body's bind space (as BodyConfig points); zero = shots leave from the eye (the crosshair).
        public Vector3 Muzzle => _muzzle;

        [SerializeField]
        private float _minDrawTime = 0.35f;

        [SerializeField, Tooltip("The muzzle in the body's bind space at rest; zero = shots leave from the eye")]
        private Vector3 _muzzle;

        [SerializeField]
        private float _fullDrawTime = 0.9f;

        [SerializeField]
        private float _reloadTime = 0.6f;

        [SerializeField, Tooltip("Crossbows: a press looses the bolt at once, the reload key loads the next one")]
        private bool _isManualReload;

        [SerializeField, Tooltip("Bows: arrows ready at the hip, the reload key refills them from the back quiver; 0 = never runs out")]
        private int _quiverSize;

        [SerializeField]
        private float _restockTime = 2.5f;

        [SerializeField]
        private float _minSpeed = 14f;

        [SerializeField]
        private float _maxSpeed = 30f;

        [SerializeField]
        private int _minDamage = 10;

        [SerializeField]
        private int _maxDamage = 35;

        [SerializeField]
        private float _gravity = -9.81f;

        [SerializeField]
        private float _lifetime = 5f;

        [SerializeField]
        private float _drawMoveMultiplier = 0.5f;

        [SerializeField]
        private float _staggerDuration = 0.15f;

        public float GetPower(float drawTime) => Mathf.Clamp01(drawTime / _fullDrawTime);
        public float GetSpeed(float power) => Mathf.Lerp(_minSpeed, _maxSpeed, power);
        public int GetDamage(float power) => Mathf.RoundToInt(Mathf.Lerp(_minDamage, _maxDamage, power));
    }

    [CreateAssetMenu(menuName = "Game/Battle/Weapon Config")]
    public sealed class WeaponConfig : ScriptableObject
    {
        /// Every riposte strikes with this Impact, as in Dark and Darker.
        public const int RiposteImpact = 4;
        /// Clip seconds by which the weapon of a bounce is thrown back.
        private const float DeflectBounce = 0.12f;

        public string DisplayName => _displayName;
        public WeaponKind Kind => _kind;
        public HandSide MainHand => _mainHand;
        public bool IsMirrored => _mainHand == HandSide.Left;
        public bool IsRanged => _kind == WeaponKind.Ranged;
        public string AnimationPrefix => _animationPrefix;
        public WeaponAttachment[] Attachments => _attachments;
        public float DeflectDuration => _deflectDuration;
        /// Real seconds the weapon is out of play after a guard stopped it.
        public float BlockedDuration => _blockedDuration > 0f ? _blockedDuration : _deflectDuration;
        public bool IsStoppedByWorld => !_ignoresWorld;
        public bool IsBareHands => _isBareHands;
        public float EquipTime => _equipTime;
        public float EquipShown => _equipShown;
        public float UnequipTime => _unequipTime;
        public float UnequipHidden => _unequipHidden;
        /// A spell cast with this weapon leaves it this far into its release clip, which the hands are busy for; 0 = at once.
        public float CastEmit => _castEmit;
        public float CastReleaseTime => _castReleaseTime;
        /// Where the spell leaves the weapon then, in the body's bind space (as BodyConfig points); zero = the casting hand.
        public Vector3 CastMuzzle => _castMuzzle;
        /// How far (degrees) the weapon arm rocks in step with a run while the weapon is at rest.
        public float IdleSway => _idleSway;
        /// Seconds one swing of a series fades into the next; 0 = as any weapon's. Short where the next clip sets off from the very pose.
        public float SwingFade => _swingFade;
        public float Reach => _reach;
        public MeleeAttackConfig[] Attacks => _attacks;
        public float ComboCooldown => _comboCooldown;
        public bool HasRiposte => _hasRiposte;
        public MeleeAttackConfig Riposte => _riposte;
        public BlockConfig Block => _block;
        public RangedConfig Ranged => _ranged;
        public DamageType DamageType => _damageType;
        public int Impact => _impact;
        public WeaponSoundConfig Sounds => _sounds;
        public byte SoundId => _sounds != null ? _sounds.Id : (byte)0;
        public bool HasShield => Array.Exists(_attachments, attachment => attachment.Socket is WeaponSocket.RightShield or WeaponSocket.LeftShield);

        /// How fast the bounce clip runs at this time of a bounce: the weapon is thrown back at once, its way back fills the rest.
        public float GetDeflectPace(float duration, float time)
        {
            return time < DeflectBounce ? 1f : (_deflectDuration - DeflectBounce) / Mathf.Max(duration - DeflectBounce, 0.05f);
        }

        /// A weapon in the left hand alone strikes with the right button; one held in both hands keeps the left.
        public PlayerInputButtons AttackButton => IsLeftButtonAttack ? PlayerInputButtons.Primary : PlayerInputButtons.Secondary;
        public PlayerInputButtons BlockButton => IsLeftButtonAttack ? PlayerInputButtons.Secondary : PlayerInputButtons.Primary;

        private bool IsLeftButtonAttack => _mainHand == HandSide.Right || _kind == WeaponKind.TwoHanded;

        [SerializeField]
        private string _displayName;

        [SerializeField]
        private WeaponKind _kind;

        [SerializeField]
        private HandSide _mainHand;

        [SerializeField]
        private string _animationPrefix;

        [SerializeField]
        private WeaponAttachment[] _attachments = Array.Empty<WeaponAttachment>();

        [SerializeField]
        private float _deflectDuration = 0.6f;

        [SerializeField, Tooltip("Real seconds after a blow stopped by a guard, 0 = as off a wall")]
        private float _blockedDuration;

        [SerializeField, Tooltip("Walls neither deflect the trace nor sound: the body just comes up against them (a ramming head)")]
        private bool _ignoresWorld;

        [SerializeField, Tooltip("Empty hands: the weapon in the hand is put away only when switching to these")]
        private bool _isBareHands;

        [Header("Taking out and putting away (clip seconds; 0 = no clip of its own)")]
        [SerializeField]
        private float _equipTime;

        [SerializeField, Tooltip("The weapon appears in the hand this far into the equip clip")]
        private float _equipShown;

        [SerializeField]
        private float _unequipTime;

        [SerializeField, Tooltip("The weapon leaves the hand this far into the unequip clip")]
        private float _unequipHidden;

        [Header("Casting with it (clip seconds; 0 = the shared cast, the spell leaves the hand at once)")]
        [SerializeField, Tooltip("The spell leaves the weapon this far into the cast release clip")]
        private float _castEmit;

        [SerializeField]
        private float _castReleaseTime;

        [SerializeField, Tooltip("Where the spell leaves the weapon, in the body's bind space")]
        private Vector3 _castMuzzle;

        [SerializeField, Tooltip("Degrees the weapon arm rocks in step with a run at rest")]
        private float _idleSway;

        [SerializeField, Tooltip("Seconds one swing of a series fades into the next, 0 = the common 0.25")]
        private float _swingFade;

        [SerializeField]
        private float _reach = 1.6f;

        [SerializeField]
        private MeleeAttackConfig[] _attacks = Array.Empty<MeleeAttackConfig>();

        /// Pause after the last swing of the series before a new series may start.
        [SerializeField]
        private float _comboCooldown = 1f;

        [SerializeField]
        private bool _hasRiposte;

        /// The swing that answers a blocked hit; it is not a part of the series.
        [SerializeField]
        private MeleeAttackConfig _riposte = new();

        [SerializeField]
        private BlockConfig _block = new();

        [SerializeField]
        private RangedConfig _ranged = new();

        [SerializeField]
        private WeaponSoundConfig _sounds;

        [SerializeField]
        private DamageType _damageType = DamageType.Physical;

        /// DaD's Impact Power: how hard a blow knocks a block, compared with BlockConfig.Stability of the defender, and what it takes
        /// off a breakable prop's endurance, less the prop's resistance (a spider pot is 4/0).
        [SerializeField, Range(1, 10)]
        private int _impact = 3;
    }
}
