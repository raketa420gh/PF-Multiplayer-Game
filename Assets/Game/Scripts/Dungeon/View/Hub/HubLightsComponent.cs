using System;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// Lights of the hub: flames flicker and tremble, a tremor of the Ridge chokes them and makes the Shaft flare.
    public sealed class HubLightsComponent : MonoBehaviour
    {
        [Serializable]
        private sealed class Source
        {
            public Light Light;
            public float Intensity;
            [Tooltip("Depth of the flicker, 0 for ossarite")]
            public float Flicker;
            [Tooltip("The light of the Shaft: flares in a tremor")]
            public bool IsShaft;
        }

        [SerializeField]
        private HubLifeComponent _life;

        [SerializeField]
        private Source[] _sources;

        /// A flame this lively moves its light, and the shadows with it.
        private const float OpenFlame = 0.13f;
        /// Below this flicker it is not a flame a tremor could choke.
        private const float Flame = 0.05f;

        private Vector3[] _places;

        private void Awake()
        {
            _places = Array.ConvertAll(_sources, source => source.Light.transform.localPosition);
        }

        private void Update()
        {
            float time = _life.Clock, quake = _life.Quake;

            for (int i = 0; i < _sources.Length; i++)
            {
                Source source = _sources[i];
                float phase = i * 2.4f;
                float noise = Mathf.Sin(time * 11f + phase) * Mathf.Sin(time * 6.3f + phase * 2f) + 0.5f * Mathf.Sin(time * 23f + phase * 3f);
                float strength = source.IsShaft ? 1f + 1.1f * quake : source.Flicker > Flame ? 1f - 0.35f * quake : 1f;
                source.Light.intensity = source.Intensity * strength * (1f + source.Flicker * noise * (1f + 2f * quake));

                if (source.Flicker > OpenFlame)
                    source.Light.transform.localPosition = _places[i] + new Vector3(0.03f * Mathf.Sin(time * 9f + phase), 0f, 0.03f * Mathf.Sin(time * 7.7f + phase));
            }
        }
    }
}
