using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace Game.Scripts.Battle
{
    public enum ProjectileKind : byte
    {
        Arrow,
        Magic,
        Fire,
        Ice,
        Dark,
        Holy,
        Thrown,
        /// A glass flask of the alchemist: shatters where it lands.
        Flask,
        Net,
        Poison
    }

    [System.Flags]
    public enum ProjectileFlags : byte
    {
        None = 0,
        /// A flare: the shooter is told where it lands.
        Flare = 2,
        /// Set when it stopped on a body rather than on the world.
        HitBody = 4,
        /// A thrown spear: flies head first instead of end over end.
        Spear = 8
    }

    public struct ProjectileData : INetworkStruct
    {
        public int FireTick;
        public int FinishTick;
        public Vector3 Origin;
        public Vector3 Velocity;
        public Vector3 HitPoint;
        public float Gravity;
        public float StaggerDuration;
        public float Radius;
        public float EffectMagnitude;
        public float EffectDuration;
        public float LifeSteal;
        public float MaxDistance;
        public short Damage;
        public byte Kind;
        public byte DamageType;
        public byte Effect;
        public byte Impact;
        public NetworkBool IsHidden;
        public ProjectileFlags Flags;
        /// Sound set of the weapon that shot it (WeaponSoundConfig.Id), zero = none.
        public byte Sound;
        /// Index of the ability that fired it in the shooter's list, NoAbility for a weapon shot.
        public byte Ability;
        /// Item that flew (a thrown weapon, an arrow, a bolt): it is left in the world where the projectile stops; 0 for none.
        public short Item;
        public byte ItemRarity;
        /// Seed of the item's random modifiers (ItemStack.Seed).
        public ushort ItemSeed;
        public const byte NoAbility = 255;

        public bool IsFlying => FireTick > 0 && FinishTick == 0;
        public ProjectileKind KindValue => (ProjectileKind)Kind;
        public DamageTag Tag => KindValue switch
        {
            ProjectileKind.Arrow => DamageTag.Ranged,
            ProjectileKind.Thrown => (Flags & ProjectileFlags.Spear) != 0 ? DamageTag.Thrown | DamageTag.Spear : DamageTag.Thrown,
            ProjectileKind.Fire => DamageTag.Spell | DamageTag.Fire,
            ProjectileKind.Ice => DamageTag.Spell | DamageTag.Frost,
            ProjectileKind.Holy => DamageTag.Spell | DamageTag.Holy,
            ProjectileKind.Dark => DamageTag.Spell | DamageTag.Dark,
            ProjectileKind.Flask => DamageTag.Flask,
            ProjectileKind.Net => DamageTag.Thrown,
            ProjectileKind.Poison => DamageTag.Flask | DamageTag.Poison,
            _ => DamageTag.Spell
        };

        public Vector3 GetPosition(float time)
        {
            return Origin + Velocity * time + new Vector3(0f, 0.5f * Gravity * time * time, 0f);
        }

        public Vector3 GetVelocity(float time)
        {
            return Velocity + new Vector3(0f, Gravity * time, 0f);
        }
    }

    public sealed class ProjectileComponent : NetworkBehaviour
    {
        public const int Capacity = 8;

        /// Raised on the state authority when a projectile lands on a receiver (used for spell side effects).
        public delegate void ProjectileHitHandler(in ProjectileData data, DamageReceiverComponent receiver, HitZone zone, HitResult result);

        public event ProjectileHitHandler OnReceiverHit;

        /// Raised on the state authority when a projectile stops on anything: a body, a wall or the floor.
        public event System.Action<ProjectileData, Vector3, Vector3> OnImpact;

        public NetworkArray<ProjectileData> Projectiles => _projectiles;
        /// Grows with every shot: while it stands and nothing is in the air, there is nothing new to show.
        public int FireCount => _fireCount;
        public LayerMask HitMask => _hitMask;

        [SerializeField]
        private DamageReceiverComponent _ownReceiver;

        [SerializeField]
        private LayerMask _hitMask;

        [SerializeField]
        private float _lifetime = 5f;

        [Networked, Capacity(Capacity)]
        private NetworkArray<ProjectileData> _projectiles => default;

        [Networked]
        private int _fireCount { get; set; }

        private static readonly List<LagCompensatedHit> s_hits = new(16);
        private static readonly List<LagCompensatedHit> s_overlaps = new(16);
        private static BoxCollider s_pen;

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority)
                return;

            for (int i = 0; i < Capacity; i++)
            {
                ProjectileData data = _projectiles[i];

                if (!data.IsFlying || data.FireTick >= Runner.Tick)
                    continue;

                Simulate(ref data);
                _projectiles.Set(i, data);
            }
        }

        /// Hub fencing hall: nothing shot or thrown inside it leaves it, it stops on the box's side as on a wall. Null = none.
        public static void SetPen(BoxCollider pen)
        {
            s_pen = pen;
        }

        /// True when the step from → to leaves the pen from inside; to becomes the point where it crosses the side.
        public static bool ClipToPen(Vector3 from, ref Vector3 to)
        {
            if (s_pen == null)
                return false;

            Transform space = s_pen.transform;
            Vector3 a = space.InverseTransformPoint(from) - s_pen.center;
            Vector3 b = space.InverseTransformPoint(to) - s_pen.center;
            Vector3 half = s_pen.size * 0.5f;
            float exit = 1f;

            for (int i = 0; i < 3; i++)
            {
                if (Mathf.Abs(a[i]) > half[i])
                    return false;

                if (Mathf.Abs(b[i]) > half[i])
                    exit = Mathf.Min(exit, (Mathf.Sign(b[i]) * half[i] - a[i]) / (b[i] - a[i]));
            }

            if (exit >= 1f)
                return false;

            to = Vector3.Lerp(from, to, exit);

            return true;
        }

        public void Fire(Vector3 origin, Vector3 velocity, float gravity, int damage, float staggerDuration,
            DamageType damageType = DamageType.Physical, ProjectileKind kind = ProjectileKind.Arrow,
            float radius = 0f, byte effect = 0, float effectMagnitude = 0f, float effectDuration = 0f, float lifeSteal = 0f, int impact = 3, float maxDistance = 0f, ProjectileFlags flags = ProjectileFlags.None, byte ability = ProjectileData.NoAbility,
            short item = 0, byte itemRarity = 0, byte sound = 0, ushort itemSeed = 0)
        {
            _projectiles.Set(_fireCount % Capacity, new ProjectileData
            {
                FireTick = Runner.Tick,
                Origin = origin,
                Velocity = velocity,
                Gravity = gravity,
                Damage = (short)damage,
                StaggerDuration = staggerDuration,
                DamageType = (byte)damageType,
                Kind = (byte)kind,
                Radius = radius,
                Effect = effect,
                EffectMagnitude = effectMagnitude,
                EffectDuration = effectDuration,
                LifeSteal = lifeSteal,
                Impact = (byte)impact,
                MaxDistance = maxDistance,
                Flags = flags,
                Ability = ability,
                Item = item,
                ItemRarity = itemRarity,
                Sound = sound,
                ItemSeed = itemSeed
            });
            _fireCount++;
        }

        private void Simulate(ref ProjectileData data)
        {
            float time = Runner.SecondsSince(data.FireTick);
            Vector3 from = data.GetPosition(time - Runner.DeltaTime);
            Vector3 to = data.GetPosition(time);
            bool isPenned = ClipToPen(from, ref to);

            Runner.RaycastAllSorted(from, to, Object.InputAuthority, s_hits, _hitMask,
                HitOptions.IncludePhysX | HitOptions.SubtickAccuracy);

            foreach (LagCompensatedHit hit in s_hits)
            {
                if (hit.Hitbox != null && (hit.Hitbox.Root == _ownReceiver.HitboxRoot || !ZoneHitbox.IsInsideShape(Runner, hit, Object.InputAuthority)))
                    continue;

                data.FinishTick = Runner.Tick;
                data.HitPoint = hit.Point;
                data.IsHidden = hit.Hitbox != null || data.KindValue != ProjectileKind.Arrow;
                data.Flags |= hit.Hitbox != null ? ProjectileFlags.HitBody : ProjectileFlags.None;

                if (data.Radius > 0f)
                    Explode(data, hit.Point);
                else if (hit.Hitbox != null)
                    ApplyHit(data, hit, from);

                OnImpact?.Invoke(data, hit.Point, hit.Normal);

                return;
            }

            if (isPenned)
            {
                data.FinishTick = Runner.Tick;
                data.HitPoint = to;
                data.IsHidden = true;

                if (data.Radius > 0f)
                    Explode(data, to);

                OnImpact?.Invoke(data, to, (from - to).normalized);

                return;
            }

            if (time >= _lifetime || (data.MaxDistance > 0f && (to - data.Origin).sqrMagnitude >= data.MaxDistance * data.MaxDistance))
            {
                data.FinishTick = Runner.Tick;
                data.IsHidden = true;
            }
        }

        private void ApplyHit(in ProjectileData data, in LagCompensatedHit hit, Vector3 from)
        {
            if (!hit.Hitbox.Root.TryGetComponent(out DamageReceiverComponent receiver) || !receiver.CanBeHitBy(_ownReceiver))
                return;

            HitZone zone = hit.Hitbox is ZoneHitbox zoneHitbox ? zoneHitbox.Zone : HitZone.Torso;
            bool isBlock = zone == HitZone.Block;

            HitResult result = receiver.ApplyHit(new HitRequest
            {
                BaseDamage = data.Damage,
                BodyRays = isBlock ? 0 : 1,
                BlockRays = isBlock ? 1 : 0,
                Zone = isBlock ? HitZone.Torso : zone,
                Point = hit.Point,
                Normal = hit.Normal,
                AttackerPosition = from,
                StaggerDuration = data.StaggerDuration,
                Impact = data.Impact,
                DamageType = (DamageType)data.DamageType,
                Attacker = _ownReceiver,
                Tag = data.Tag,
                Sound = data.Sound
            });

            OnReceiverHit?.Invoke(data, receiver, isBlock ? HitZone.Block : zone, result);
        }

        private void Explode(in ProjectileData data, Vector3 point)
        {
            Runner.LagCompensation.OverlapSphere(point, data.Radius, Object.InputAuthority, s_overlaps, _hitMask, HitOptions.None);

            for (int i = 0; i < s_overlaps.Count; i++)
            {
                LagCompensatedHit hit = s_overlaps[i];

                if (hit.Hitbox == null || !hit.Hitbox.Root.TryGetComponent(out DamageReceiverComponent receiver))
                    continue;

                if ((receiver != _ownReceiver || data.KindValue is not (ProjectileKind.Flask or ProjectileKind.Poison)) && !receiver.CanBeHitBy(_ownReceiver) || WasAlreadyHit(receiver, i))
                    continue;

                float distance = Vector3.Distance(point, hit.Hitbox.Root.transform.position + Vector3.up);
                float falloff = Mathf.Clamp01(1f - distance / (data.Radius * 1.5f));

                HitResult result = receiver.ApplyHit(new HitRequest
                {
                    BaseDamage = Mathf.RoundToInt(data.Damage * Mathf.Lerp(0.4f, 1f, falloff)),
                    BodyRays = 1,
                    Zone = HitZone.Torso,
                    Point = hit.Point,
                    Normal = (hit.Point - point).normalized,
                    AttackerPosition = point,
                    StaggerDuration = data.StaggerDuration,
                    Impact = data.Impact,
                    DamageType = (DamageType)data.DamageType,
                    Attacker = _ownReceiver,
                    Tag = data.Tag
                });

                OnReceiverHit?.Invoke(data, receiver, HitZone.Torso, result);
            }
        }

        private static bool WasAlreadyHit(DamageReceiverComponent receiver, int index)
        {
            for (int i = 0; i < index; i++)
            {
                if (s_overlaps[i].Hitbox != null && s_overlaps[i].Hitbox.Root == receiver.HitboxRoot)
                    return true;
            }

            return false;
        }
    }
}
