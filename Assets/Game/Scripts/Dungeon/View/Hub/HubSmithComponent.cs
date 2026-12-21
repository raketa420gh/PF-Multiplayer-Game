using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// The apprentice at the anvil: five strikes, then a pause; every strike rings and throws sparks.
    public sealed class HubSmithComponent : MonoBehaviour
    {
        [SerializeField]
        private HubLifeComponent _life;

        [SerializeField]
        private HubFigureComponent _figure;

        [SerializeField]
        private Transform _hammerArm;

        [SerializeField]
        private Transform _otherArm;

        [SerializeField]
        private Transform _anvil;

        [SerializeField]
        private AudioClip[] _strikes;

        private const float Beat = 1.3f;
        private const int Beats = 8;
        private const int Strikes = 5;
        /// Share of the beat at which the hammer lands.
        private const float Land = 0.75f;

        private int _last = -1;

        private void Awake()
        {
            _otherArm.localRotation = HubLifeComponent.Turn(-0.45f, 0f, 0f);
        }

        private void Update()
        {
            int beat = Mathf.FloorToInt(_life.Clock / Beat);
            float share = _life.Clock / Beat - beat;
            bool isStriking = beat % Beats < Strikes;
            float raise = 0f;

            if (isStriking && share < Land)
                raise = share < 0.62f ? HubLifeComponent.Smooth(0f, 0.5f, share) : 1f - Mathf.Pow((share - 0.62f) / 0.13f, 2f);

            _hammerArm.localRotation = HubLifeComponent.Turn(-0.35f - 1.5f * raise, 0f, 0f);
            _figure.SetLean(0.1f + 0.06f * (1f - raise));

            if (!isStriking || share < Land || _last == beat)
                return;

            _last = beat;
            _life.Strike();
            DungeonAudioComponent.Play(_strikes[beat % _strikes.Length], _anvil.position, 0.8f, Random.Range(0.96f, 1.04f));
        }
    }
}
