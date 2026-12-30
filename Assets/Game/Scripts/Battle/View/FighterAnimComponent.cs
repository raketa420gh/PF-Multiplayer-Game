using System.Collections.Generic;
using System.Linq;
using Fusion;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Scripts.Battle
{
    public sealed class FighterAnimComponent : NetworkBehaviour
    {
        public const string IdleSuffix = "_Idle";
        /// The legs at rest with a weapon that has a stance of its own: its clip and the parameter that blends it in.
        public const string StanceSuffix = "_Stance";
        public const string AttackSuffix = "_Attack";
        public const string AttackLegsSuffix = "_AttackLegs";
        public const string RiposteSuffix = AttackSuffix + "Riposte";
        public const string RiposteLegsSuffix = AttackLegsSuffix + "Riposte";
        public const string BlockSuffix = "_Block";
        public const string BlockImpactSuffix = "_BlockImpact";
        public const string BlockLowerSuffix = "_BlockLower";
        public const string DeflectSuffix = "_Deflect";
        public const string DrawSuffix = "_Draw";
        public const string ReleaseSuffix = "_Release";
        public const string ReloadSuffix = "_Reload";
        public const string EquipSuffix = "_Equip";
        public const string UnequipSuffix = "_Unequip";
        public const string LocomotionState = "Locomotion";
        public const string AirState = "Air";
        public const string JumpState = "Jump";
        public const string LandState = "Land";
        public const string RestState = "Rest";
        public const string DeathState = "Death";
        public const string MoveXParam = "MoveX";
        public const string MoveYParam = "MoveY";
        public const string CrouchParam = "Crouch";
        public const string MirrorParam = "Mirror";
        /// Off-hand swings play mirrored while it is on (its default); the animation editor turns it off to edit them as authored.
        public const string FlipParam = "Flip";
        public const string ActionSpeedParam = "ActionSpeed";
        public const string CastState = "Cast";
        public const string UseState = "Use";
        public const string InteractState = "Interact";
        public const string InteractFirstPersonState = "InteractFp";
        public const string CastFirstPersonState = "CastFp";
        public const string UseFirstPersonState = "UseFp";
        public const string HoldState = "Hold";
        public const string HoldTorchState = "HoldTorch";
        /// A belt item or a torch taken into the hand from the belt.
        public const string HoldDrawState = "HoldDraw";
        public const string HoldTorchDrawState = "HoldTorchDraw";
        /// Every weapon and belt item is taken out in this many seconds (the user's rule, 2026-12-07).
        public const float EquipDuration = 0.5f;
        /// Into a take-out the hands are down below the view: the weapon or the belt item shows in them from here on, the one
        /// they held before is gone.
        public const float HoldShown = 0.2f;
        public const string ThrowState = "Throw";
        public const string TorchAimState = "TorchAim";
        public const string TorchThrowState = "TorchThrow";
        /// A knife or a francisca drawn back and thrown; the throw keeps the torch throw's timing.
        public const string ThrowAimState = "ThrowAim";
        public const string ThrowReleaseState = "ThrowRelease";
        /// Throwing a knife as in the Dark and Darker footage: it leaves the hand 10 frames after the button is let go, the
        /// empty hand goes down out of the view and comes back up with the next one at frame 40.
        public const float ThrowReleaseTime = 40f / 60f;
        public const float ThrowLetGo = 10f / 60f;
        /// The empty hand is below the view and takes the next weapon of the stack.
        public const float ThrowRestock = 24f / 60f;
        /// Throwing a torch as in the Dark and Darker footage: 27 frames at 60 fps, the torch leaves the hand at frame 6.
        public const float TorchThrowTime = 27f / 60f;
        public const float TorchRelease = 6f / 60f;
        public const string OpenState = "Open";
        public const string PickUpState = "PickUp";
        /// Taking anything from the floor as in the Dark and Darker footage: the left hand reaches out and back in 28 frames,
        /// on a layer of its own over whatever the rest of the body does.
        public const string PickUpFirstPersonState = "PickUpFp";
        public const string PickUpLayerName = "PickUp";
        public const float PickUpTime = 28f / 60f;
        /// Two weapons in two hands: the left arm holds the off-hand weapon's idle over the main weapon's swings, the right
        /// arm the main weapon's idle over the off hand's.
        public const string OffArmLayerName = "OffArm";
        public const string MainArmLayerName = "MainArm";
        public const string BandageState = "Bandage";
        public const string BandageFirstPersonState = "BandageFp";
        /// A marrow serum: the right hand drives the syringe into the left shoulder and holds it there; let go, it comes back out.
        public const string InjectFirstPersonState = "InjectFp";
        public const string InjectReleaseState = "InjectRelease";
        public const string CastReleaseState = "CastRelease";
        public const string CastReleaseFirstPersonState = "CastReleaseFp";
        public const string AbilityFirstPersonState = "AbilityFp";
        /// Activating a skill as in the Dark and Darker footage: 40 frames at 60 fps, the hands highest at frame 16.
        public const float AbilityTime = 40f / 60f;
        /// The skill takes effect here, with the hands at the top of the view.
        public const float AbilityPeak = 16f / 60f;
        /// Only in the controllers of monsters whose clips carry the whole body: standing and roaming slack while nobody is noticed, a shake
        /// of the bones, and the number a monster picks its share of the variants with.
        public const string CalmState = "Calm";
        public const string CalmShakeState = "CalmShake";
        public const string VariantParam = "Variant";
        public const int VariantCount = 3;
        public const string HitChestState = "HitChest";
        public const string HitHeadState = "HitHead";
        public const string HitStaggerState = "HitStagger";
        /// How far the standing legs clips lower the hips below the bind pose.
        public const float IdleDrop = 0.03f;
        /// Base layer timings, shared with the animation test scene so its jump chain runs as in the game.
        public const float FadeTime = 0.1f;
        /// One swing of a series flows into the next over this long, and a riposte out of the block, as in Dark and Darker.
        private const float SwingFadeTime = 0.25f;
        private const float RiposteFadeTime = 0.15f;
        /// A weak block is taken softly: the slower fade leaves little of the knock in the clip.
        private const float WeakBlockFadeTime = 0.2f;
        /// The hands come up from where they let the put-away weapon go into the empty-handed rest.
        private const float PutAwayFadeTime = 0.2f;
        /// A blocked blow throws the arms up this far (degrees) by its BlockReaction and this fast; they come back with the reaction.
        private static readonly float[] s_knockAngles = { 0f, 2f, 7f, 15f };
        private const float KnockTime = 0.08f;
        private const float KnockReturn = 60f;
        public const float AirDelay = 0.15f;
        public const float LandTime = 0.35f;
        public const float LandFadeTime = 0.2f;

        public Animator Animator => _animator;
        /// A let-go block is still coming down along its lower clip.
        public bool IsLoweringBlock => _lowerLeft > 0f && _fighter.Combat.State == CombatState.Idle;

        [SerializeField]
        private FighterComponent _fighter;

        [SerializeField]
        private Animator _animator;

        [SerializeField]
        private Transform[] _spineBones;

        [SerializeField]
        private Transform _headBone;

        [SerializeField]
        private float _moveDamping = 0.1f;

        [SerializeField]
        private float _hitLean = 8f;

        [SerializeField]
        private float _staggerFlinch = 22f;

        [SerializeField]
        private float _flinchDecay = 9f;

        [SerializeField]
        private float _leanRise = 30f;

        [SerializeField]
        private float _hitReactionWeight = 0.7f;

        [SerializeField]
        private float _staggerReactionTime = 0.6f;

        [SerializeField, Tooltip("Upward speed that counts as a jump: the legs push off at once instead of waiting for the air delay")]
        private float _jumpSpeed = 2f;

        [SerializeField, Tooltip("The clips carry the whole body (skeleton monsters): at rest the base layer plays all of it, a standing action plays on both layers")]
        private bool _isWholeBody;

        private const int BaseLayer = 0;
        private const int UpperLayer = 1;
        private const int HitLayer = 2;
        /// The pick-up layer fades in and out this fast; its clip starts and ends with the hand below the view.
        private const float PickUpFade = 0.06f;
        private const float RestSpeed = 0.3f;
        private const float CalmShakeTime = 2.4f;
        /// A monster drops its fighting stance and takes it up again this slowly.
        private const float CalmFadeTime = 0.35f;
        /// The rocking of a carried weapon comes in and goes out with the run this fast, per second.
        private const float SwayRise = 4f;
        /// The weapon at rest while its owner stands: the share of its run sway and the seconds of one slow swing.
        private const float RestSway = 0.3f;
        private const float RestSwayCycle = 4.2f;
        /// The busy kind whose clip is the follow-through of a thrown spell.
        private const int ReleaseBusy = 7;

        private static readonly int s_moveX = Animator.StringToHash(MoveXParam);
        private static readonly int s_moveY = Animator.StringToHash(MoveYParam);
        private static readonly int s_crouch = Animator.StringToHash(CrouchParam);
        private static readonly int s_mirror = Animator.StringToHash(MirrorParam);
        private static readonly int s_locomotion = Animator.StringToHash(LocomotionState);
        private static readonly int s_air = Animator.StringToHash(AirState);
        private static readonly int s_jump = Animator.StringToHash(JumpState);
        private static readonly int s_land = Animator.StringToHash(LandState);
        private static readonly int s_rest = Animator.StringToHash(RestState);
        private static readonly int s_death = Animator.StringToHash(DeathState);
        private static readonly int s_calm = Animator.StringToHash(CalmState);
        private static readonly int s_calmShake = Animator.StringToHash(CalmShakeState);
        private static readonly int s_variant = Animator.StringToHash(VariantParam);
        private static readonly int s_actionSpeed = Animator.StringToHash(ActionSpeedParam);
        private static readonly int s_hitStagger = Animator.StringToHash(HitStaggerState);
        private static readonly int s_hold = Animator.StringToHash(HoldState);
        private static readonly int s_holdTorch = Animator.StringToHash(HoldTorchState);
        private static readonly int s_holdDraw = Animator.StringToHash(HoldDrawState);
        private static readonly int s_holdTorchDraw = Animator.StringToHash(HoldTorchDrawState);
        private static readonly int s_pickUp = Animator.StringToHash(PickUpFirstPersonState);
        private static readonly int s_inject = Animator.StringToHash(InjectFirstPersonState);
        private static readonly int s_injectRelease = Animator.StringToHash(InjectReleaseState);

        /// Indexed by CombatComponent.BusyKind.
        private static readonly int[] s_busy =
        {
            Animator.StringToHash(CastState), Animator.StringToHash(UseState), Animator.StringToHash(InteractState),
            Animator.StringToHash(ThrowState), Animator.StringToHash(OpenState), Animator.StringToHash(PickUpState),
            Animator.StringToHash(BandageState), Animator.StringToHash(CastReleaseState), Animator.StringToHash(AbilityFirstPersonState),
            Animator.StringToHash(TorchAimState), Animator.StringToHash(TorchThrowState), Animator.StringToHash(ThrowAimState),
            Animator.StringToHash(ThrowReleaseState), Animator.StringToHash(InjectFirstPersonState)
        };

        /// Own-eyes variants of the busy states whose library motion stays outside the first-person view; 0 = there is none.
        /// Everyone plays them: a fighter moves the same in own eyes and for those who watch.
        private static readonly int[] s_busyFirstPerson =
        {
            Animator.StringToHash(CastFirstPersonState), Animator.StringToHash(UseFirstPersonState), Animator.StringToHash(InteractFirstPersonState), 0, 0, 0,
            Animator.StringToHash(BandageFirstPersonState), Animator.StringToHash(CastReleaseFirstPersonState), Animator.StringToHash(AbilityFirstPersonState),
            Animator.StringToHash(TorchAimState), Animator.StringToHash(TorchThrowState), Animator.StringToHash(ThrowAimState),
            Animator.StringToHash(ThrowReleaseState), Animator.StringToHash(InjectFirstPersonState)
        };

        private struct WeaponStates
        {
            public int Idle;
            public int Block;
            public int BlockImpact;
            public int BlockLower;
            public int Deflect;
            public int Draw;
            public int Release;
            /// Loading a weapon by hand; 0 = the release clip covers the reload.
            public int Reload;
            /// Taking the weapon out and putting it away; 0 = it has no clip for it and the idle plays.
            public int Equip;
            public int Unequip;
            /// The busy states in this weapon's own eyes: its own cast where it has one, the shared ones otherwise.
            public int[] Busy;
            public int[] Attacks;
            public int[] AttackLegs;
            public int Riposte;
            public int RiposteLegs;
            /// The parameter that puts the legs into this weapon's own stance; 0 = it stands in the shared idle.
            public int Stance;
        }

        private bool IsAtRest => _fighter.Combat.State is CombatState.Idle or CombatState.Stagger or CombatState.Equip;

        private WeaponStates[] _weaponStates;
        private int[] _stances;
        private Transform[] _sockets;
        private int _baseState;
        private int _baseToken;
        private int _upperState;
        private int _upperToken;
        private float _airTime;
        private float _pitch;
        private Vector3 _push;
        private Vector3 _flinch;
        private Vector3 _lean;
        private float _hitTime;
        private float _upperWeight = 1f;
        private float _aliveWeight = 1f;
        private float _upperTime;
        private float _upperFade;
        private bool _isCalm;
        private float _shakeLeft;
        private float _lowerLeft;
        private float _landLeft;
        private bool _isFirstPerson;
        private bool _isSeated;
        private bool _isDeathSkipped;
        private bool _isHeld;
        private bool _isHolding;
        private bool _isHoldingTorch;
        private bool _isSocketsFlipped;
        private float _crouch;
        private float _spineHeight;
        private Transform _hips;
        private Quaternion _hipsRest;
        private Transform[] _legs;
        private Renderer[] _headRenderers;
        private int _pickUpLayer;
        private float _pickUpTime = float.MaxValue;
        private int _offArmLayer;
        private int _mainArmLayer;
        private int _offArmState;
        private int _mainArmState;
        private int _offArmToken;
        private float _offArmWeight;
        private float _mainArmLeft;
        private Transform[] _upperArms;
        private float _sway;
        private float _restSway;
        private float _stride;
        private float _strideAt = -1f;
        private Vector3[] _armRests;
        private float _knock;
        private CombatState _upperCombatState;

        private void Awake()
        {
            if (_spineBones.Length > 0)
                _spineHeight = transform.InverseTransformPoint(_spineBones[0].position).y;

            _hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
            _hipsRest = Quaternion.Inverse(transform.rotation) * _hips.rotation;
            _upperArms = new[] { _animator.GetBoneTransform(HumanBodyBones.RightUpperArm), _animator.GetBoneTransform(HumanBodyBones.LeftUpperArm) };
            _armRests = _upperArms.Select(arm => arm != null ? arm.localPosition : Vector3.zero).ToArray();
            _pickUpLayer = _animator.GetLayerIndex(PickUpLayerName);
            _offArmLayer = _animator.GetLayerIndex(OffArmLayerName);
            _mainArmLayer = _animator.GetLayerIndex(MainArmLayerName);
            _legs = new[]
            {
                _animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg), _animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg),
                _animator.GetBoneTransform(HumanBodyBones.LeftFoot), _animator.GetBoneTransform(HumanBodyBones.RightUpperLeg),
                _animator.GetBoneTransform(HumanBodyBones.RightLowerLeg), _animator.GetBoneTransform(HumanBodyBones.RightFoot)
            };

            Transform right = _animator.GetBoneTransform(HumanBodyBones.RightHand);
            Transform left = _animator.GetBoneTransform(HumanBodyBones.LeftHand);
            _sockets = new Transform[4];
            _sockets[(int)WeaponSocket.RightHand] = right != null ? right.Find("RightHandSocket") : null;
            _sockets[(int)WeaponSocket.LeftHand] = left != null ? left.Find("LeftHandSocket") : null;
            _sockets[(int)WeaponSocket.RightShield] = right != null ? right.Find("RightHandShieldSocket") : null;
            _sockets[(int)WeaponSocket.LeftShield] = left != null ? left.Find("LeftHandShieldSocket") : null;
        }

        public override void Spawned()
        {
            WeaponConfig[] loadout = _fighter.Combat.Catalog;
            _weaponStates = new WeaponStates[loadout.Length];

            for (int i = 0; i < loadout.Length; i++)
                _weaponStates[i] = CreateStates(loadout[i], _animator);

            _stances = _weaponStates.Select(states => states.Stance).Where(stance => stance != 0).Distinct().ToArray();

            if (_isWholeBody)
                _animator.SetFloat(s_variant, Object.Id.Raw % VariantCount);

            _isFirstPerson = HasInputAuthority;
            _fighter.Receiver.OnHitEvent += OnHitEvent;

            if (!_isFirstPerson)
                return;

            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _fighter.Receiver.OnHitEvent -= OnHitEvent;
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
        }

        public override void Render()
        {
            if (_isHeld)
                return;

            float deltaTime = Time.deltaTime;
            bool isAlive = _fighter.Health.IsAlive;

            UpdateUpperBody(isAlive, deltaTime);
            UpdateLocomotion(isAlive, deltaTime);
            float pickUp = UpdatePickUp(isAlive);
            UpdateArms(pickUp, deltaTime);
            UpdatePitch();
        }

        /// While set, the fighter sits on the ground; sitting down and getting up blend over FighterMoveComponent.SitTime.
        public void SetSeated(bool isSeated)
        {
            _isSeated = isSeated;
        }

        /// While set, the idle hands hold an item instead of the weapon; a torch is held up in the left hand.
        public void SetHolding(bool isHolding, bool isTorch = false)
        {
            _isHolding = isHolding;
            _isHoldingTorch = isTorch;
        }

        /// The death of this body is played by something else (a skeleton folds down into a heap): the animator keeps it standing.
        public void SetDeathSkipped(bool isSkipped)
        {
            _isDeathSkipped = isSkipped;
        }

        /// While set, the body keeps the pose it is in and costs nothing: the animator and everything laid over it stand still.
        public void SetHeld(bool isHeld)
        {
            _isHeld = isHeld;
            _animator.enabled = !isHeld;
        }

        /// While set, a monster stands and roams slack instead of in its fighting stance.
        public void SetCalm(bool isCalm)
        {
            _isCalm = isCalm;
        }

        /// A calm monster that stands shakes its bones once.
        public void PlayCalmShake()
        {
            _shakeLeft = CalmShakeTime;
        }

        /// Seconds since the fighter last took something from the floor: the left hand plays the pick-up over the rest for PickUpTime.
        public void SetPickUp(float time)
        {
            _pickUpTime = time;
        }

        /// Off-hand swings of a weapon held in the right-hand socket's place (the torch in the left hand): the humanoid mirror
        /// moves the arms but not the socket curves, so the sockets swap sides as for a mirrored weapon while it is set.
        public void SetSocketsFlipped(bool isFlipped)
        {
            _isSocketsFlipped = isFlipped;
        }

        private void LateUpdate()
        {
            if (_isHeld)
                return;

            if (Object != null && Object.IsValid && _fighter.Combat.Weapon.IsMirrored != _isSocketsFlipped)
                SocketMirror.Apply(_sockets);

            if (_spineBones.Length == 0)
                return;

            if (!_isWholeBody)
                HoldChest(transform, _hips, _hipsRest, _spineBones, _upperWeight);

            // The flinch kicks in at once and fades; the lean chases it, so the torso eases away from the blow instead of snapping.
            _flinch = Vector3.Lerp(_flinch, Vector3.zero, _flinchDecay * Time.deltaTime);
            _lean = Vector3.Lerp(_lean, _flinch, _leanRise * Time.deltaTime);

            Vector3 axis = transform.right;
            Quaternion step = Quaternion.AngleAxis(_pitch * _aliveWeight / _spineBones.Length, axis);

            foreach (Transform bone in _spineBones)
                bone.rotation = step * bone.rotation;

            _spineBones[0].rotation = Quaternion.AngleAxis(_lean.magnitude, Vector3.Cross(Vector3.up, _lean)) * _spineBones[0].rotation;

            if (_isFirstPerson)
                _headBone.localScale = MirrorComponent.IsLocalReflected ? Vector3.one : Vector3.zero;

            SwayWeapon();
            KnockArms();

            if (!_isWholeBody)
                HoldUpperBody();
        }

        /// A stance may turn the pelvis along with the legs. The turn is taken back evenly up the spine: the chest, the arms and
        /// the weapon stay where the upper-body clips have them, which are authored over a pelvis that faces ahead.
        public static void HoldChest(Transform root, Transform hips, Quaternion hipsRest, Transform[] spine, float weight)
        {
            Vector3 facing = Quaternion.Inverse(root.rotation) * hips.rotation * Quaternion.Inverse(hipsRest) * Vector3.forward;
            float turn = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg * weight;

            if (Mathf.Abs(turn) < 0.01f)
                return;

            Transform chest = spine[^1];
            Vector3 held = hips.position + Quaternion.AngleAxis(-turn, root.up) * (chest.position - hips.position);
            Quaternion step = Quaternion.AngleAxis(-turn / spine.Length, root.up);

            foreach (Transform bone in spine)
                bone.rotation = step * bone.rotation;

            hips.position += held - chest.position;
        }

        private static WeaponStates CreateStates(WeaponConfig weapon, Animator animator)
        {
            string prefix = weapon.AnimationPrefix;
            int[] busy = (int[])s_busyFirstPerson.Clone();
            int cast = Animator.StringToHash(prefix + CastFirstPersonState);
            int release = Animator.StringToHash(prefix + CastReleaseFirstPersonState);

            if (animator.HasState(UpperLayer, cast))
                busy[0] = cast;

            if (animator.HasState(UpperLayer, release))
                busy[ReleaseBusy] = release;

            int equip = Animator.StringToHash(prefix + EquipSuffix);
            int unequip = Animator.StringToHash(prefix + UnequipSuffix);
            int reload = Animator.StringToHash(prefix + ReloadSuffix);
            int stance = Animator.StringToHash(prefix + StanceSuffix);
            int[] attacks = new int[weapon.Attacks.Length];
            int[] attackLegs = new int[attacks.Length];

            for (int i = 0; i < attacks.Length; i++)
            {
                attacks[i] = Animator.StringToHash(prefix + AttackSuffix + i);
                attackLegs[i] = Animator.StringToHash(prefix + AttackLegsSuffix + i);
            }

            return new WeaponStates
            {
                Idle = Animator.StringToHash(prefix + IdleSuffix),
                Block = Animator.StringToHash(prefix + BlockSuffix),
                BlockImpact = Animator.StringToHash(prefix + BlockImpactSuffix),
                BlockLower = Animator.StringToHash(prefix + BlockLowerSuffix),
                Deflect = Animator.StringToHash(prefix + DeflectSuffix),
                Draw = Animator.StringToHash(prefix + DrawSuffix),
                Release = Animator.StringToHash(prefix + ReleaseSuffix),
                Reload = animator.HasState(UpperLayer, reload) ? reload : 0,
                Equip = animator.HasState(UpperLayer, equip) ? equip : 0,
                Unequip = animator.HasState(UpperLayer, unequip) ? unequip : 0,
                Busy = busy,
                Attacks = attacks,
                AttackLegs = attackLegs,
                Riposte = Animator.StringToHash(prefix + RiposteSuffix),
                RiposteLegs = Animator.StringToHash(prefix + RiposteLegsSuffix),
                Stance = animator.parameters.Any(parameter => parameter.nameHash == stance) ? stance : 0
            };
        }

        private void UpdateLocomotion(bool isAlive, float deltaTime)
        {
            FighterMoveComponent move = _fighter.Move;
            Vector3 velocity = Quaternion.Inverse(transform.rotation) * move.Velocity;
            float walkSpeed = move.Config.RunSpeed * move.Config.WalkMultiplier;
            _crouch = new NetworkBehaviourBufferInterpolator(move).Float(nameof(FighterMoveComponent.CrouchAmount));

            _animator.SetFloat(s_moveX, velocity.x / walkSpeed, _moveDamping, deltaTime);
            _animator.SetFloat(s_moveY, velocity.z / walkSpeed, _moveDamping, deltaTime);
            _animator.SetFloat(s_crouch, _crouch);

            foreach (int stance in _stances)
                _animator.SetFloat(stance, stance == _weaponStates[_fighter.Combat.WeaponIndex].Stance ? 1f : 0f, _moveDamping, deltaTime);

            _airTime = move.IsGrounded ? 0f : _airTime + deltaTime;
            _landLeft -= deltaTime;
            _shakeLeft -= deltaTime;

            bool wasInAir = _baseState == s_air || _baseState == s_jump;
            bool isRising = !move.IsGrounded && move.Velocity.y > _jumpSpeed;
            bool isStill = Mathf.Abs(velocity.x) + Mathf.Abs(velocity.z) < RestSpeed;
            float fadeTime = FadeTime;
            float time = 0f;
            int token = 0;
            int state;

            if (!isAlive && !_isDeathSkipped)
            {
                state = s_death;
            }
            else if (_airTime > AirDelay || isRising)
            {
                // The push-off plays once on the way up; from the top of the jump, or when walking off a ledge, the legs hang.
                state = move.Velocity.y > 0f && (isRising || _baseState == s_jump) ? s_jump : s_air;
            }
            // One who lands on the run runs on at once: the landing is for those who stand.
            else if (wasInAir && isStill)
            {
                state = s_land;
                _landLeft = LandTime;
            }
            else if (_baseState == s_land && _landLeft > 0f && isStill)
            {
                state = s_land;
            }
            else
            {
                CombatComponent combat = _fighter.Combat;
                state = _isSeated ? s_rest : s_locomotion;
                fadeTime = _baseState == s_land && isStill ? LandFadeTime : state == s_rest || _baseState == s_rest ? FighterMoveComponent.SitTime : FadeTime;

                if (_isWholeBody)
                {
                    // Standing, the body plays the action of the upper layer from head to foot.
                    if (isStill && !IsAtRest && _animator.HasState(BaseLayer, _upperState))
                    {
                        state = _upperState;
                        time = _upperTime;
                        token = _upperToken;
                        fadeTime = _upperFade;
                    }
                    else if (_isCalm && IsAtRest)
                    {
                        state = _shakeLeft > 0f && isStill ? s_calmShake : s_calm;
                        fadeTime = CalmFadeTime;
                    }
                    else if (_baseState == s_calm || _baseState == s_calmShake)
                    {
                        fadeTime = CalmFadeTime;
                    }
                }
                // One who strikes without walking steps into the swing.
                else if (isStill && combat.State == CombatState.Attack)
                {
                    WeaponStates states = _weaponStates[combat.IsOffAttack ? combat.OffWeaponIndex : combat.WeaponIndex];
                    state = combat.IsRiposte ? states.RiposteLegs : states.AttackLegs[Mathf.Min(combat.AttackIndex, states.AttackLegs.Length - 1)];
                    time = combat.Attack.ToClipTime(combat.StateTime);
                    token = combat.StateTick;
                    fadeTime = _baseToken != 0 ? SwingFadeTime : FadeTime;
                }
            }

            if (state == _baseState && token == _baseToken)
                return;

            _baseState = state;
            _baseToken = token;
            _animator.CrossFadeInFixedTime(state, fadeTime, BaseLayer, time);
        }

        private void UpdateUpperBody(bool isAlive, float deltaTime)
        {
            _aliveWeight = Mathf.MoveTowards(_aliveWeight, isAlive ? 1f : 0f, deltaTime * 5f);
            // At rest a whole-body monster is all on the base layer, arms and all.
            _upperWeight = !_isWholeBody ? _aliveWeight : Mathf.MoveTowards(_upperWeight, isAlive && !IsAtRest ? 1f : 0f, deltaTime / FadeTime);
            _animator.SetLayerWeight(UpperLayer, _upperWeight);

            _hitTime = Mathf.Max(0f, _hitTime - deltaTime);
            _animator.SetLayerWeight(HitLayer, Mathf.Clamp01(_hitTime / FadeTime) * _hitReactionWeight * _aliveWeight);

            CombatComponent combat = _fighter.Combat;
            WeaponConfig weapon = combat.Weapon;
            WeaponStates states = _weaponStates[combat.WeaponIndex];
            float time = combat.StateTime;
            int token = 0;
            int state;

            switch (combat.State)
            {
                case CombatState.Attack:
                    WeaponStates swing = combat.IsOffAttack ? _weaponStates[combat.OffWeaponIndex] : states;
                    state = combat.IsRiposte ? swing.Riposte : swing.Attacks[Mathf.Min(combat.AttackIndex, swing.Attacks.Length - 1)];
                    time = combat.Attack.ToClipTime(time);
                    token = combat.StateTick;
                    break;
                case CombatState.BlockRaise:
                    state = states.Block;
                    _lowerLeft = weapon.Block.LowerTime;
                    break;
                case CombatState.Block:
                    state = states.Block;
                    time += weapon.Block.RaiseTime;
                    _lowerLeft = weapon.Block.LowerTime;
                    break;
                case CombatState.BlockImpact:
                    state = states.BlockImpact;
                    token = combat.StateTick;
                    break;
                case CombatState.Deflected:
                    state = states.Deflect;
                    token = combat.StateTick;
                    break;
                case CombatState.Draw:
                    state = states.Draw;
                    token = combat.StateTick;
                    break;
                case CombatState.Reload:
                    state = weapon.Ranged.IsManualReload && states.Reload != 0 ? states.Reload : states.Release;
                    token = combat.StateTick;
                    break;
                case CombatState.Restock:
                    state = states.Reload != 0 ? states.Reload : states.Idle;
                    token = combat.StateTick;
                    break;
                case CombatState.Recoil:
                    state = states.Release;
                    token = combat.StateTick;
                    break;
                case CombatState.Equip:
                    bool isUnequipping = combat.IsUnequipping;
                    // A belt item comes up from the hip, a weapon along its own draw.
                    state = isUnequipping ? states.Unequip : _isHoldingTorch ? s_holdTorchDraw : _isHolding ? s_holdDraw : states.Equip;
                    state = state != 0 ? state : states.Idle;
                    time = combat.EquipClipTime;
                    token = combat.StateTick + (isUnequipping ? 0 : 1);
                    break;
                case CombatState.Stagger:
                    state = states.Idle;
                    token = combat.StateTick;
                    break;
                case CombatState.Busy:
                    int kind = Mathf.Min(combat.BusyKind, s_busy.Length - 1);
                    state = states.Busy[kind] != 0 ? states.Busy[kind] : s_busy[kind];
                    token = combat.StateTick;
                    break;
                default:
                    // A thrown spell plays its follow-through out before the idle takes over.
                    // So does the draw of a belt item, which outlasts the short equip of empty hands.
                    bool isDrawing = _isHolding && (_upperState == s_holdDraw || _upperState == s_holdTorchDraw);

                    if ((_upperState == states.Busy[ReleaseBusy] || _upperState == s_injectRelease || isDrawing) && _animator.GetCurrentAnimatorStateInfo(UpperLayer).normalizedTime < 1f)
                        return;

                    // A syringe let go of is pulled out of the shoulder along a clip of its own.
                    if (_upperState == s_inject)
                    {
                        _upperState = s_injectRelease;
                        _upperToken = combat.StateTick;
                        _animator.CrossFadeInFixedTime(s_injectRelease, FadeTime, UpperLayer, 0f);

                        return;
                    }

                    // A let-go block brings the guard down along a clip of its own before the idle takes over.
                    _lowerLeft = combat.State == CombatState.Idle && !_isHolding ? _lowerLeft - deltaTime : 0f;
                    state = _lowerLeft > 0f ? states.BlockLower : _isHoldingTorch ? s_holdTorch : _isHolding ? s_hold : states.Idle;
                    time = 0f;
                    break;
            }

            _animator.SetBool(s_mirror, weapon.IsMirrored);
            float pace = combat.State == CombatState.Attack ? combat.Attack.GetClipPace(combat.StateTime)
                : combat.State == CombatState.BlockImpact ? weapon.Block.GetClipPace(combat.Reaction, combat.StateTime)
                : combat.State == CombatState.Deflected ? weapon.GetDeflectPace(combat.DeflectTime, combat.StateTime) : 1f;
            _animator.SetFloat(s_actionSpeed, combat.TimeScale * pace);
            float fadeTime = combat.State == CombatState.Attack && _upperCombatState == CombatState.Attack ? weapon.SwingFade > 0f ? weapon.SwingFade : SwingFadeTime
                : combat.State == CombatState.Attack && combat.IsRiposte ? RiposteFadeTime
                : combat.State == CombatState.BlockImpact && combat.Reaction == BlockReaction.Weak ? WeakBlockFadeTime
                : combat.IsRisingEmpty ? PutAwayFadeTime : FadeTime;
            _upperCombatState = combat.State;

            if (state == _upperState && token == _upperToken)
                return;

            // The first-person hands stay steady on the screen: only others see the recoil.
            if (combat.State == CombatState.Stagger && !_isFirstPerson)
            {
                _flinch = (_push == Vector3.zero ? -transform.forward : _push) * _staggerFlinch;
                _hitTime = _staggerReactionTime;
                _animator.Play(s_hitStagger, HitLayer, 0f);
            }

            _upperState = state;
            _upperToken = token;
            _upperTime = time;
            _upperFade = fadeTime;
            _animator.CrossFadeInFixedTime(state, fadeTime, UpperLayer, time);
        }

        private float UpdatePickUp(bool isAlive)
        {
            if (_pickUpLayer < 0)
                return 0f;

            float fade = Mathf.Clamp01(Mathf.Min(_pickUpTime, PickUpTime - _pickUpTime) / PickUpFade);
            float weight = isAlive && _pickUpTime < PickUpTime ? fade * _upperWeight : 0f;
            _animator.SetLayerWeight(_pickUpLayer, weight);

            if (weight > 0f)
                _animator.Play(s_pickUp, _pickUpLayer, _pickUpTime / PickUpTime);

            return weight;
        }

        /// With a weapon in each hand, each hand stays on its own weapon's clips: the left one plays the off weapon's idle
        /// over the main weapon's idle and swings and the off weapon's own swings, the right one keeps the main weapon's idle
        /// over the off hand's swings. So neither arm nor its grip passes through the other weapon's clip, and the weapon
        /// does not slide in the fist. A pick-up takes the left hand over.
        private void UpdateArms(float pickUp, float deltaTime)
        {
            if (_offArmLayer < 0 || _mainArmLayer < 0)
                return;

            CombatComponent combat = _fighter.Combat;
            int off = combat.OffWeaponIndex;
            bool isArmed = off != CombatComponent.NoWeapon && !_isHolding && combat.State is CombatState.Idle or CombatState.Attack or CombatState.Stagger
                or CombatState.Deflected or CombatState.Equip;
            bool isOffSwing = isArmed && combat.State == CombatState.Attack && combat.IsOffAttack;
            bool hasSwing = isOffSwing && _animator.HasState(_offArmLayer, _upperState);
            // The main hand holds its idle until the upper body has faded back from the off hand's swing.
            _mainArmLeft = isOffSwing ? FadeTime * 1.5f : _mainArmLeft - deltaTime;
            _offArmWeight = Mathf.MoveTowards(_offArmWeight, isArmed && (!isOffSwing || hasSwing) ? 1f : 0f, deltaTime / FadeTime);
            bool isMainHeld = isOffSwing || (isArmed && _mainArmLeft > 0f && combat.State != CombatState.Attack);
            _animator.SetLayerWeight(_offArmLayer, _offArmWeight * _upperWeight * (1f - pickUp));
            _animator.SetLayerWeight(_mainArmLayer, isMainHeld ? _upperWeight : 0f);

            if (!isArmed)
                return;

            int offState = hasSwing ? _upperState : _weaponStates[off].Idle;
            int offToken = hasSwing ? _upperToken : 0;
            int mainIdle = _weaponStates[combat.WeaponIndex].Idle;

            if (offState != _offArmState || offToken != _offArmToken)
            {
                float fadeTime = hasSwing && _offArmToken != 0 ? SwingFadeTime : FadeTime;
                _offArmState = offState;
                _offArmToken = offToken;
                _animator.CrossFadeInFixedTime(offState, fadeTime, _offArmLayer, hasSwing ? combat.Attack.ToClipTime(combat.StateTime) : 0f);
            }

            if (mainIdle != _mainArmState)
                _animator.CrossFadeInFixedTime(_mainArmState = mainIdle, FadeTime, _mainArmLayer);
        }

        private void UpdatePitch()
        {
            BattleContext context = BattleContext.Instance;

            _pitch = HasInputAuthority && context != null
                ? context.Input.LookRotation.x
                : new NetworkBehaviourBufferInterpolator(_fighter.Move).Float(nameof(FighterMoveComponent.Pitch));
        }

        /// A weapon carried at rest rocks with the run, side to side once a stride and a little up and down with each step, and drifts
        /// slowly while its owner stands, by the weapon's own angle. Both arms turn as one piece about the middle of the
        /// shoulders, so whatever the two hands hold together stays in them.
        private void SwayWeapon()
        {
            if (Object == null || !Object.IsValid || _weaponStates == null || _upperArms[0] == null || _upperArms[1] == null)
                return;

            CombatComponent combat = _fighter.Combat;
            WeaponConfig weapon = combat.Weapon;
            FighterMoveComponent move = _fighter.Move;
            bool isAtRest = weapon.IdleSway > 0f && combat.State == CombatState.Idle && _upperState == _weaponStates[combat.WeaponIndex].Idle;
            float pace = isAtRest && move.IsGrounded ? Mathf.Clamp01(Vector3.ProjectOnPlane(move.Velocity, Vector3.up).magnitude / move.Config.RunSpeed) : 0f;
            _sway = Mathf.MoveTowards(_sway, pace, Time.deltaTime * SwayRise);
            _restSway = Mathf.MoveTowards(_restSway, isAtRest ? RestSway * (1f - pace) : 0f, Time.deltaTime * SwayRise * RestSway);

            // The run's own phase: a blow, a jump or a landing starts another clip of the legs, and the arms may not jump with it.
            AnimatorStateInfo legs = _animator.GetCurrentAnimatorStateInfo(BaseLayer);
            float strideAt = legs.shortNameHash == s_locomotion ? legs.normalizedTime : -1f;
            _stride += strideAt >= 0f && _strideAt >= 0f ? Mathf.Max(0f, strideAt - _strideAt) : 0f;
            _strideAt = strideAt;

            for (int i = 0; i < _upperArms.Length; i++)
                _upperArms[i].localPosition = _armRests[i];

            if (_sway <= 0f && _restSway <= 0f)
                return;

            float stride = _stride * Mathf.PI * 2f;
            float drift = Time.time * Mathf.PI * 2f / RestSwayCycle;
            float roll = Mathf.Sin(stride) * _sway + Mathf.Sin(drift) * _restSway;
            float pitch = Mathf.Sin(stride * 2f) * 0.5f * _sway + Mathf.Sin(drift * 2f + 0.8f) * 0.5f * _restSway;
            Quaternion turn = Quaternion.AngleAxis(roll * weapon.IdleSway, transform.forward) * Quaternion.AngleAxis(pitch * weapon.IdleSway, transform.right);
            Vector3 pivot = (_upperArms[0].position + _upperArms[1].position) * 0.5f;

            foreach (Transform arm in _upperArms)
                arm.SetPositionAndRotation(pivot + turn * (arm.position - pivot), turn * arm.rotation);
        }

        /// A blocked blow throws the weapon back: both arms turn up about the line through the shoulders, so a grip of two hands holds.
        private void KnockArms()
        {
            if (Object == null || !Object.IsValid || _upperArms[0] == null || _upperArms[1] == null)
                return;

            CombatComponent combat = _fighter.Combat;

            if (combat.State == CombatState.BlockImpact)
            {
                float time = combat.StateTime;
                float back = Mathf.InverseLerp(KnockTime, combat.Weapon.Block.GetReactionTime(combat.Reaction), time);
                _knock = s_knockAngles[(int)combat.Reaction] * Mathf.Clamp01(time / KnockTime) * Mathf.SmoothStep(1f, 0f, back);
            }
            else
            {
                _knock = Mathf.MoveTowards(_knock, 0f, KnockReturn * Time.deltaTime);
            }

            if (_knock <= 0f)
                return;

            Quaternion turn = Quaternion.AngleAxis(-_knock * _upperWeight, _upperArms[0].position - _upperArms[1].position);

            foreach (Transform arm in _upperArms)
                arm.rotation = turn * arm.rotation;
        }

        /// The legs clips bob the hips (breath, crouch, push-off, landing), the eye follows the body model and does not:
        /// the upper body is held at the model's height, so the arms stay put on the screen and others see the same motion.
        /// The whole pelvis is moved (moving the spine alone stretches the skin between them), the feet stay planted by leg IK.
        private void HoldUpperBody()
        {
            Transform spine = _spineBones[0];
            float height = _spineHeight - IdleDrop - _fighter.Body.Config.CrouchDrop * _crouch;
            Vector3 offset = transform.up * ((height - transform.InverseTransformPoint(spine.position).y) * _upperWeight);

            if (offset.sqrMagnitude < 1e-8f)
                return;

            if (_hips == null || _legs[2] == null || _legs[5] == null)
            {
                spine.position += offset;

                return;
            }

            Vector3 leftFoot = _legs[2].position, rightFoot = _legs[5].position;
            Quaternion leftRotation = _legs[2].rotation, rightRotation = _legs[5].rotation;
            _hips.position += offset;
            SolveLeg(_legs[0], _legs[1], _legs[2], leftFoot, leftRotation);
            SolveLeg(_legs[3], _legs[4], _legs[5], rightFoot, rightRotation);
        }

        /// Two-bone IK: bends the knee in its current plane to reach the target, then aims the thigh at it.
        private void SolveLeg(Transform upper, Transform lower, Transform foot, Vector3 target, Quaternion footRotation)
        {
            Vector3 thigh = lower.position - upper.position, shin = foot.position - lower.position;
            float a = thigh.magnitude, b = shin.magnitude;
            float c = Mathf.Clamp((target - upper.position).magnitude, Mathf.Abs(a - b) + 0.001f, a + b - 0.001f);
            Vector3 axis = Vector3.Cross(thigh, shin);
            axis = axis.sqrMagnitude > 1e-8f ? axis.normalized : transform.right;
            float current = Vector3.Angle(-thigh, shin);
            float desired = Mathf.Acos(Mathf.Clamp((a * a + b * b - c * c) / (2f * a * b), -1f, 1f)) * Mathf.Rad2Deg;
            lower.rotation = Quaternion.AngleAxis(current - desired, axis) * lower.rotation;
            upper.rotation = Quaternion.FromToRotation(foot.position - upper.position, target - upper.position) * upper.rotation;
            foot.rotation = footRotation;
        }

        /// Everything worn on the head bone (helmets, coifs) and the skin that mostly follows it: face, eyes, hair, beard, hood.
        private Renderer[] FindHeadRenderers()
        {
            List<Renderer> result = new(_headBone.GetComponentsInChildren<Renderer>(true));

            // The GPU Resident Drawer ignores the per-camera switch; a property block keeps a rigid mesh out of it.
            MaterialPropertyBlock block = new();
            block.SetFloat("_KeepOutOfResidentDrawer", 1f);

            foreach (Renderer renderer in result)
                renderer.SetPropertyBlock(block);

            foreach (SkinnedMeshRenderer renderer in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (renderer.transform.IsChildOf(_headBone))
                    continue;

                Transform[] bones = renderer.bones;
                BoneWeight[] weights = renderer.sharedMesh.boneWeights;
                int count = 0;

                foreach (BoneWeight weight in weights)
                    if (bones[weight.boneIndex0] != null && bones[weight.boneIndex0].IsChildOf(_headBone))
                        count++;

                if (count * 2 > weights.Length)
                    result.Add(renderer);
            }

            return result.ToArray();
        }

        private Vector3 GetPush(HitEventData hit)
        {
            Vector3 push = hit.Push != Vector3.zero ? hit.Push : Vector3.ProjectOnPlane(transform.position - hit.Point, Vector3.up).normalized;

            return push != Vector3.zero ? push : -transform.forward;
        }

        /// The head is unhidden for a mirror's camera; the player's own camera, inside the head, still skips it.
        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            bool isHidden = MirrorComponent.IsLocalReflected && BattleContext.Instance != null && camera == BattleContext.Instance.Camera;

            // Found on the first frame: armor pieces are put on the bones by another component's Spawned.
            _headRenderers ??= FindHeadRenderers();

            foreach (Renderer renderer in _headRenderers)
                renderer.forceRenderingOff = isHidden;
        }

        private void OnHitEvent(HitEventData hit)
        {
            if (hit.Result == HitResult.Blocked || _isFirstPerson)
                return;

            // A light lean away from the blow, the way it came; a stagger noticed first keeps its heavier recoil.
            _push = GetPush(hit);
            _flinch = _push * Mathf.Max(_flinch.magnitude, _hitLean);
        }
    }
}
