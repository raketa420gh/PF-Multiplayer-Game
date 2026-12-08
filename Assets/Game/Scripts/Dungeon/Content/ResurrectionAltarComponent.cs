using Fusion;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Scripts.Dungeon
{
    /// Altar of resurrection (DD-037). An adventurer who carries the soul heart of a fallen ally stands still at it for the
    /// ritual and pays a share of health; the ally rises beside the altar, bare and barely alive. It serves any number of times.
    public sealed class ResurrectionAltarComponent : InteractableComponent
    {
        /// Shown to the local adventurer only, so it speaks of what that one carries.
        public override string Prompt
        {
            get
            {
                AdventurerComponent adventurer = DungeonContext.Instance != null ? DungeonContext.Instance.LocalAdventurer : null;

                if (adventurer == null || FindHeart(adventurer, out PlayerSessionComponent fallen) < 0)
                    return "Altar of Resurrection: bring the soul heart of a fallen ally";

                return CanPay(adventurer) ? $"Resurrect {fallen.DisplayName} (costs {Cost(adventurer)} health)" : $"Too weak for the ritual: it costs {Cost(adventurer)} health";
            }
        }

        public override bool IsMagical => true;
        public override bool IsRooting => true;
        public override bool IsHandsOccupied => true;
        /// The ritual is under way: the orb flares up and the altar sings on every peer.
        public bool IsChanneling => Object != null && Object.IsValid && Runner.Tick < _channelEndTick;

        /// Adventurers raised so far: every peer flashes on a change.
        [Networked]
        public int Revivals { get; private set; }

        [SerializeField, Range(0f, 1f), Tooltip("Share of the max health the ritual takes from the one who holds it; it never kills")]
        private float _healthCost = 0.15f;

        [SerializeField, Range(0f, 1f), Tooltip("Share of the max health the raised one stands up with")]
        private float _reviveHealth = 0.2f;

        [SerializeField, Tooltip("Where the raised one appears, in the altar's space: within the bare floor the director keeps around an altar; mirrored to the side the one who holds the ritual is not on")]
        private Vector3 _revivePoint = new(1.4f, 0f, 0.6f);

        [SerializeField]
        private Transform _orb;

        [SerializeField]
        private Light _light;

        [SerializeField]
        private ParticleSystem _flash;

        [SerializeField, Tooltip("Metres the orb floats up and down")]
        private float _bob = 0.06f;

        [SerializeField, Tooltip("Times brighter the orb's light is during the ritual")]
        private float _channelGlow = 2.5f;

        [SerializeField, Tooltip("And at the flash of a resurrection; it fades back from there")]
        private float _flashGlow = 6f;

        [Networked]
        private int _channelEndTick { get; set; }

        private Vector3 _orbRest;
        private float _lightRest;
        private float _glow = 1f;
        private int _shownRevivals;

        public override void Spawned()
        {
            _orbRest = _orb.localPosition;
            _lightRest = _light.intensity;
            _shownRevivals = Revivals;
        }

        public override void Render()
        {
            if (_shownRevivals != Revivals)
            {
                _shownRevivals = Revivals;
                _glow = _flashGlow;
                _flash.Play();
            }

            _glow = Mathf.MoveTowards(_glow, IsChanneling ? _channelGlow : 1f, Time.deltaTime * _channelGlow);
            _light.intensity = _lightRest * _glow;
            _orb.localPosition = _orbRest + Vector3.up * (Mathf.Sin(Time.time * 1.6f) * _bob);
        }

        public override bool CanUse(AdventurerComponent adventurer)
        {
            return FindHeart(adventurer, out _) >= 0 && CanPay(adventurer);
        }

        public override void Begin(AdventurerComponent adventurer, int completeTick)
        {
            _channelEndTick = completeTick;
        }

        public override void Cancel(AdventurerComponent adventurer)
        {
            _channelEndTick = 0;
        }

        public override void Complete(AdventurerComponent adventurer)
        {
            _channelEndTick = 0;
            int index = FindHeart(adventurer, out PlayerSessionComponent fallen);

            if (index < 0 || !CanPay(adventurer))
                return;

            adventurer.Inventory.RemoveAt(index);
            adventurer.Fighter.Health.TakeDamage(Cost(adventurer));
            Vector3 point = _revivePoint;
            point.x *= transform.InverseTransformPoint(adventurer.transform.position).x > 0f ? -1f : 1f;
            point = transform.TransformPoint(point);
            point = NavMesh.SamplePosition(point, out NavMeshHit hit, 2f, NavMesh.AllAreas) ? hit.position : point;
            // The raised one faces the altar.
            DungeonContext.Instance.Director.Revive(fallen, point, Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.position - point, Vector3.up)), _reviveHealth);
            Revivals++;
        }

        /// Bag index of a soul heart whose owner is of the adventurer's party, still in the session and dead; -1 when none is carried.
        private int FindHeart(AdventurerComponent adventurer, out PlayerSessionComponent fallen)
        {
            InventoryComponent inventory = adventurer.Inventory;

            for (int index = inventory.FindSoulHeart(); index >= 0; index = inventory.FindSoulHeart(index + 1))
            {
                fallen = PlayerSessionComponent.Find(Runner, inventory.Bag[index].Seed);

                if (fallen != null && fallen.State == SessionState.Dead && fallen.Team == adventurer.Team)
                    return index;
            }

            fallen = null;

            return -1;
        }

        private int Cost(AdventurerComponent adventurer)
        {
            return Mathf.CeilToInt(adventurer.Fighter.Health.MaxHealth * _healthCost);
        }

        private bool CanPay(AdventurerComponent adventurer)
        {
            return adventurer.Fighter.Health.CurrentHealth > Cost(adventurer);
        }
    }
}
