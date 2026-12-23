using UnityEngine;

namespace Game.Scripts.Battle
{
    /// Tempo of the fight and how the states a fighter is in slow the body; shared by adventurers and monsters.
    [CreateAssetMenu(menuName = "Game/Battle/Combat Config")]
    public sealed class CombatConfig : ScriptableObject
    {
        public float BaseActionSpeed => _baseActionSpeed;
        public float EquipTime => _equipTime;
        public float DeflectedMoveMultiplier => _deflectedMoveMultiplier;
        public float StaggerMoveMultiplier => _staggerMoveMultiplier;
        public float BusyMoveMultiplier => _busyMoveMultiplier;

        [SerializeField, Tooltip("Global tempo of attacks and blocks: clips and timings play at this speed before stats")]
        private float _baseActionSpeed = 0.525f;

        [SerializeField]
        private float _equipTime = 0.35f;

        [SerializeField]
        private float _deflectedMoveMultiplier = 0.5f;

        [SerializeField]
        private float _staggerMoveMultiplier = 0.3f;

        [SerializeField]
        private float _busyMoveMultiplier = 0.65f;
    }
}
