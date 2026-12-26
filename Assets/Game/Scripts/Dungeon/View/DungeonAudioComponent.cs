using UnityEngine;

namespace Game.Scripts.Dungeon
{
    public enum DungeonSound : byte
    {
        Footstep,
        FootstepB,
        DoorCreak,
        ChestOpen,
        Drink,
        Bandage,
        Portal,
        PortalOpen,
        SwarmTick,
        LevelUp,
        Click,
        Growl,
        Rattle,
        Cast,
        Lever,
        Death,
        Extract,
        Screech,
        DoorOpen,
        DoorClose,
        DoorOpening
    }

    /// Takes of one sound; a random one is played each time.
    [System.Serializable]
    public sealed class DungeonSoundTakes
    {
        public AudioClip[] Clips => _clips;

        [SerializeField]
        private AudioClip[] _clips;
    }

    /// One-shot sounds at world positions plus the tavern theme / dungeon ambience.
    public sealed class DungeonAudioComponent : MonoBehaviour
    {
        public static DungeonAudioComponent Instance => s_instance;

        /// Metres a sound is heard at.
        private const float HearingRange = 24f;

        [SerializeField]
        private DungeonContext _context;

        [SerializeField, Tooltip("Indexed by DungeonSound")]
        private DungeonSoundTakes[] _sounds;

        [SerializeField]
        private AudioClip _ambient;

        [SerializeField]
        private AudioSource _ambientSource;

        [SerializeField]
        private int _voices = 10;

        [SerializeField]
        private float _volume = 0.7f;

        private static DungeonAudioComponent s_instance;
        private AudioSource[] _sources;
        private Transform[] _emitters;
        private Vector3[] _offsets;
        private int _next;
        private bool _isInDungeon;

        private void Awake()
        {
            s_instance = this;
            _sources = new AudioSource[_voices];
            _emitters = new Transform[_voices];
            _offsets = new Vector3[_voices];

            for (int i = 0; i < _voices; i++)
            {
                AudioSource source = new GameObject("Voice" + i).AddComponent<AudioSource>();
                source.transform.SetParent(transform, false);
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 1.5f;
                source.maxDistance = HearingRange;
                source.dopplerLevel = 0f;
                _sources[i] = source;
            }

            _ambientSource.clip = _ambient;
            _ambientSource.loop = true;
            _ambientSource.volume = 0.45f;
            _ambientSource.reverbZoneMix = 0f;
        }

        private void OnDestroy()
        {
            if (s_instance == this)
                s_instance = null;
        }

        private void Update()
        {
            PlayerSessionComponent session = _context.LocalSession;
            bool isInDungeon = session != null && session.Object != null && session.Object.IsValid && session.State == SessionState.InDungeon;

            if (isInDungeon == _isInDungeon)
                return;

            _isInDungeon = isInDungeon;

            if (isInDungeon)
                _ambientSource.Play();
            else
                _ambientSource.Stop();
        }

        /// Sounds of a body stay with it: a voice left behind in the world is heard from the side the body walked away from.
        private void LateUpdate()
        {
            for (int i = 0; i < _sources.Length; i++)
            {
                if (_emitters[i] != null && _sources[i].isPlaying)
                    _sources[i].transform.position = _emitters[i].position + _offsets[i];
            }
        }

        public static void Play(DungeonSound sound, Vector3 position, float volume = 1f, float pitch = 1f, Transform emitter = null, float reach = 1f)
        {
            if (s_instance != null)
                s_instance.PlayAt(sound, position, volume, pitch, emitter, reach);
        }

        public static void Play(AudioClip clip, Vector3 position, float volume = 1f, float pitch = 1f, Transform emitter = null, float reach = 1f)
        {
            if (s_instance != null && clip != null)
                s_instance.PlayAt(clip, position, volume, pitch, emitter, reach);
        }

        /// How many times farther than usual the local adventurer hears a body: Keen Ear works on foes, and on doors (no body).
        public static float Hearing(Component body = null)
        {
            AdventurerComponent listener = s_instance != null ? s_instance._context.LocalAdventurer : null;

            if (listener == null || listener.Object == null || !listener.Object.IsValid || (body != null && body.TryGetComponent(out AdventurerComponent other) && listener.IsAllyOf(other)))
                return 1f;

            return 1f + listener.Perk(PerkEffect.KeenEar);
        }

        /// A random take for a sound played on a source of its own.
        public static AudioClip Clip(DungeonSound sound)
        {
            return s_instance != null ? s_instance.GetClip(sound) : null;
        }

        public static void PlayUi(DungeonSound sound, float volume = 1f)
        {
            if (s_instance != null)
                s_instance.PlayFlat(s_instance.GetClip(sound), volume);
        }

        public static void PlayUi(AudioClip clip, float volume = 1f)
        {
            if (s_instance != null)
                s_instance.PlayFlat(clip, volume);
        }

        private void PlayAt(DungeonSound sound, Vector3 position, float volume, float pitch, Transform emitter, float reach)
        {
            AudioClip clip = GetClip(sound);

            if (clip == null)
                return;

            PlayAt(clip, position, volume, pitch, emitter, reach);
        }

        private void PlayAt(AudioClip clip, Vector3 position, float volume, float pitch, Transform emitter, float reach)
        {
            AudioSource source = _sources[_next];
            _emitters[_next] = emitter;
            _offsets[_next] = emitter != null ? position - emitter.position : Vector3.zero;
            _next = (_next + 1) % _sources.Length;
            source.transform.position = position;
            source.spatialBlend = 1f;
            source.reverbZoneMix = 1f;
            source.maxDistance = HearingRange * reach;
            source.pitch = pitch;
            source.volume = _volume * volume;
            source.clip = clip;
            source.Play();
        }

        private void PlayFlat(AudioClip clip, float volume)
        {
            if (clip == null)
                return;

            AudioSource source = _sources[_next];
            _emitters[_next] = null;
            _next = (_next + 1) % _sources.Length;
            source.spatialBlend = 0f;
            source.reverbZoneMix = 0f;
            source.pitch = 1f;
            source.volume = _volume * volume;
            source.clip = clip;
            source.Play();
        }

        private AudioClip GetClip(DungeonSound sound)
        {
            int index = (int)sound;

            if (index >= _sounds.Length || _sounds[index].Clips.Length == 0)
                return null;

            AudioClip[] clips = _sounds[index].Clips;

            return clips[Random.Range(0, clips.Length)];
        }
    }
}
