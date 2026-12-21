using System;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// Chance sounds of the hub: coins on the appraiser's counter, a creak of the winding tower. Loops start out of step.
    public sealed class HubSoundsComponent : MonoBehaviour
    {
        [Serializable]
        private sealed class Chance
        {
            public AudioClip[] Clips;
            public Transform Point;
            public float Interval;
            [Range(0f, 1f)]
            public float Probability;
            public float Volume;
            public Vector2 Pitch;
            [NonSerialized]
            public float Next;
        }

        [SerializeField]
        private AudioSource[] _loops;

        [SerializeField]
        private Chance[] _chances;

        private void Start()
        {
            foreach (AudioSource loop in _loops)
            {
                loop.time = UnityEngine.Random.Range(0f, loop.clip.length * 0.95f);
                loop.Play();
            }

            foreach (Chance chance in _chances)
                chance.Next = Time.time + chance.Interval;
        }

        private void Update()
        {
            foreach (Chance chance in _chances)
            {
                if (Time.time < chance.Next)
                    continue;

                chance.Next = Time.time + chance.Interval;

                if (UnityEngine.Random.value < chance.Probability)
                    DungeonAudioComponent.Play(chance.Clips[UnityEngine.Random.Range(0, chance.Clips.Length)], chance.Point.position, chance.Volume, UnityEngine.Random.Range(chance.Pitch.x, chance.Pitch.y));
            }
        }
    }
}
