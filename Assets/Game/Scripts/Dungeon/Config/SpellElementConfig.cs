using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// What every spell of one element sounds like: fire spells share one set, lightning another, frost a third. The look of the
    /// element is its VfxStyle (AbilityVfx).
    [CreateAssetMenu(menuName = "Game/Dungeon/Spell Element Config")]
    public sealed class SpellElementConfig : ScriptableObject
    {
        public VfxStyle Style => _style;
        /// The element taking at the focus as the cast begins.
        public AudioClip[] Start => _start;
        /// The charged spell held.
        public AudioClip Loop => _loop;
        /// The spell leaving the focus.
        public AudioClip[] Release => _release;
        /// The spell striking.
        public AudioClip[] Impact => _impact;

        [SerializeField]
        private VfxStyle _style;

        [SerializeField]
        private AudioClip[] _start = System.Array.Empty<AudioClip>();

        [SerializeField]
        private AudioClip _loop;

        [SerializeField]
        private AudioClip[] _release = System.Array.Empty<AudioClip>();

        [SerializeField]
        private AudioClip[] _impact = System.Array.Empty<AudioClip>();

        public static AudioClip Pick(AudioClip[] clips)
        {
            return clips != null && clips.Length > 0 ? clips[Random.Range(0, clips.Length)] : null;
        }
    }
}
