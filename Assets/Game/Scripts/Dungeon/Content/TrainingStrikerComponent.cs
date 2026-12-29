using System.Collections.Generic;
using Fusion;
using Game.Scripts.Battle;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// Training stand of the fencing hall: its lever winds it up, and after a delay the weapon on its arm strikes whoever stands in
    /// front with the numbers of that weapon, to practise blocks and ripostes on. A guard stops the arm and throws it back, unless
    /// the blow is heavier than the guard. An overhead arm rises again by itself; a side arm stays where the swing ended, so the
    /// next blow comes from the other side.
    public sealed class TrainingStrikerComponent : InteractableComponent
    {
        public override string Prompt => IsAvailable ? "Pull lever" : "The stand is about to strike";
        public override bool IsAvailable => _pullTick == 0;

        [SerializeField]
        private DamageReceiverComponent _receiver;

        [SerializeField, Tooltip("Damage, impact, stagger and sounds of the blow are those of this weapon's first attack")]
        private WeaponConfig _weapon;

        [SerializeField, Tooltip("Turns about its own axis; the weapon points along its local Z")]
        private Transform _arm;

        [SerializeField]
        private Transform _handle;

        [SerializeField]
        private LayerMask _hitMask;

        [SerializeField, Tooltip("Local axis of the stand the arm turns about")]
        private Vector3 _axis = Vector3.right;

        [SerializeField, Tooltip("Degrees about the axis at rest and at the end of the swing; 0 = straight ahead")]
        private Vector2 _angles = new(-110f, 25f);

        [SerializeField, Tooltip("The part of the arm that strikes: metres from the axis to its start and to the tip of the weapon")]
        private Vector2 _reach = new(0.35f, 1.65f);

        [SerializeField, Tooltip("Seconds from the pull to the start of the swing")]
        private float _delay = 3f;

        [SerializeField, Tooltip("The arm draws back for this long right before the swing")]
        private float _windupTime = 0.4f;

        [SerializeField]
        private float _windupAngle = 12f;

        [SerializeField]
        private float _swingTime = 0.35f;

        [SerializeField, Tooltip("The arm goes back after the swing; otherwise the next blow starts from where this one ended")]
        private bool _isReturning;

        [SerializeField]
        private float _returnDelay = 0.6f;

        [SerializeField]
        private float _returnTime = 1.2f;

        [SerializeField, Tooltip("Seconds a blocked arm takes to fly back")]
        private float _recoilTime = 0.5f;

        private const int TracePoints = 9;
        private const float SwingPower = 1.6f;
        /// The arm passes a guard and the body behind it within one tick; in parts of a tick the guard is met first.
        private const int StepsPerTick = 4;

        private static readonly List<LagCompensatedHit> s_hits = new();
        private static readonly List<Tally> s_tallies = new();
        private readonly HashSet<HitboxRoot> _hitRoots = new();
        private float _handleBlend;
        private int _soundedPull;
        private int _soundedSwing;

        /// 0 = at rest.
        [Networked]
        private int _pullTick { get; set; }

        /// The tick a guard stopped the arm, 0 while nothing has, and the angle it stopped at.
        [Networked]
        private int _stopTick { get; set; }

        [Networked]
        private float _stopAngle { get; set; }

        /// The arm rests at the far end of its swing and strikes back from there.
        [Networked]
        private NetworkBool _isFlipped { get; set; }

        private float _from => _isFlipped ? _angles.y : _angles.x;
        private float _to => _isFlipped ? _angles.x : _angles.y;
        private float _swingEnd => _delay + _swingTime;

        private struct Tally
        {
            public HitboxRoot Root;
            public HitZone Zone;
            public Vector3 Point;
            public Vector3 Normal;
            public int BodyRays;
            public int BlockRays;
        }

        public override void Spawned()
        {
            _soundedPull = _soundedSwing = _pullTick;
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || _pullTick == 0)
                return;

            float time = Runner.SecondsSince(_pullTick);

            if (_stopTick > 0)
            {
                if (Runner.SecondsSince(_stopTick) >= _recoilTime)
                    Rest();

                return;
            }

            if (time > _delay && time - Runner.DeltaTime < _swingEnd)
                Sweep(time - Runner.DeltaTime, time);
            else if (time >= _swingEnd + (_isReturning ? _returnDelay + _returnTime : 0f))
            {
                _isFlipped ^= !_isReturning;
                Rest();
            }
        }

        public override void Render()
        {
            float time = _pullTick > 0 ? (Runner.Tick + Runner.LocalAlpha - _pullTick) * Runner.DeltaTime : 0f;
            _arm.localRotation = GetRotation(GetAngle(time));
            _handleBlend = Mathf.MoveTowards(_handleBlend, _pullTick > 0 ? 1f : 0f, Time.deltaTime * 3f);
            _handle.localRotation = Quaternion.Euler(Mathf.Lerp(-40f, 40f, _handleBlend), 0f, 0f);

            if (_pullTick == 0)
                return;

            if (_soundedPull != _pullTick)
            {
                _soundedPull = _pullTick;
                DungeonAudioComponent.Play(DungeonSound.Lever, _handle.position);
            }

            if (_soundedSwing != _pullTick && time >= _delay)
            {
                _soundedSwing = _pullTick;

                if (BattleContext.Instance != null)
                    BattleContext.Instance.Feedback.PlaySwing(_arm.position, _reach.y, _weapon.Sounds, 0, false);
            }
        }

        public override void Complete(AdventurerComponent adventurer)
        {
            if (!IsAvailable)
                return;

            _hitRoots.Clear();
            _stopTick = 0;
            _pullTick = Runner.Tick;
        }

        private void Rest()
        {
            _pullTick = 0;
            _stopTick = 0;
        }

        private float GetAngle(float time)
        {
            if (_stopTick > 0)
                return Mathf.Lerp(_stopAngle, _from, Smooth((Runner.Tick + Runner.LocalAlpha - _stopTick) * Runner.DeltaTime / _recoilTime));

            if (time < _delay)
                return _from - Mathf.Sign(_to - _from) * _windupAngle * Smooth((time - _delay + _windupTime) / _windupTime);

            return time < _swingEnd || !_isReturning ? GetSwingAngle(time) : Mathf.Lerp(_to, _from, Smooth((time - _swingEnd - _returnDelay) / _returnTime));
        }

        /// The arm gathers speed from the drawn back angle to the end of the swing.
        private float GetSwingAngle(float time)
        {
            return Mathf.Lerp(_from - Mathf.Sign(_to - _from) * _windupAngle, _to, Mathf.Pow(Mathf.Clamp01((time - _delay) / _swingTime), SwingPower));
        }

        private Quaternion GetRotation(float angle)
        {
            return Quaternion.AngleAxis(angle, _axis);
        }

        private Vector3 GetPoint(float angle, float distance)
        {
            return transform.TransformPoint(_arm.localPosition + GetRotation(angle) * Vector3.forward * distance);
        }

        private void Sweep(float from, float to)
        {
            for (int i = 0; i < StepsPerTick && _stopTick == 0; i++)
                Strike(GetSwingAngle(Mathf.Lerp(from, to, i / (float)StepsPerTick)), GetSwingAngle(Mathf.Lerp(from, to, (i + 1f) / StepsPerTick)));
        }

        /// Sweeps the arm between two angles by the rules of a fighter's swing: every body once, a guard met before the body blocks.
        private void Strike(float from, float to)
        {
            s_tallies.Clear();

            for (int i = 0; i < TracePoints; i++)
            {
                float distance = Mathf.Lerp(_reach.x, _reach.y, i / (TracePoints - 1f));
                Cast(GetPoint(from, distance), GetPoint(to, distance));
            }

            Cast(GetPoint(to, _reach.x), GetPoint(to, _reach.y));

            foreach (Tally tally in s_tallies)
            {
                _hitRoots.Add(tally.Root);

                if (!tally.Root.TryGetComponent(out DamageReceiverComponent receiver) || !receiver.CanBeHitBy(_receiver))
                    continue;

                HitResult result = receiver.ApplyHit(new HitRequest
                {
                    BaseDamage = _weapon.Attacks[0].Damage,
                    BodyRays = tally.BodyRays,
                    BlockRays = tally.BlockRays,
                    Zone = tally.Zone,
                    Point = tally.Point,
                    Normal = tally.Normal,
                    AttackerPosition = transform.position,
                    StaggerDuration = _weapon.Attacks[0].StaggerDuration,
                    Impact = _weapon.Impact,
                    DamageType = _weapon.DamageType,
                    Attacker = _receiver,
                    Sound = _weapon.SoundId,
                    Tag = DamageTag.Melee
                }, out BlockReaction reaction);

                if (result != HitResult.Blocked || reaction == BlockReaction.Heavy)
                    continue;

                _stopTick = Runner.Tick;
                _stopAngle = to;
            }
        }

        private void Cast(Vector3 from, Vector3 to)
        {
            Runner.RaycastAllSorted(from, to, PlayerRef.None, s_hits, _hitMask, HitOptions.None);
            HitboxRoot last = null;

            foreach (LagCompensatedHit hit in s_hits)
            {
                if (hit.Hitbox is not ZoneHitbox hitbox || hitbox.Root == last || hitbox.Root == _receiver.HitboxRoot || _hitRoots.Contains(hitbox.Root) ||
                    !ZoneHitbox.IsInsideShape(Runner, hit, PlayerRef.None))
                    continue;

                last = hitbox.Root;
                AddToTally(hitbox, hit);
            }
        }

        private static void AddToTally(ZoneHitbox hitbox, in LagCompensatedHit hit)
        {
            int index = s_tallies.FindIndex(entry => entry.Root == hitbox.Root);
            Tally tally = index >= 0 ? s_tallies[index] : new Tally { Root = hitbox.Root, Zone = hitbox.Zone, Point = hit.Point, Normal = hit.Normal };
            bool isBlock = hitbox.Zone == HitZone.Block;

            // The first body zone replaces a guard, the head replaces any other.
            if (!isBlock && (tally.BodyRays == 0 || hitbox.Zone == HitZone.Head && tally.Zone != HitZone.Head))
            {
                tally.Zone = hitbox.Zone;
                tally.Point = hit.Point;
                tally.Normal = hit.Normal;
            }

            tally.BlockRays += isBlock ? 1 : 0;
            tally.BodyRays += isBlock ? 0 : 1;

            if (index >= 0)
                s_tallies[index] = tally;
            else
                s_tallies.Add(tally);
        }

        private static float Smooth(float value)
        {
            return Mathf.SmoothStep(0f, 1f, value);
        }
    }
}
