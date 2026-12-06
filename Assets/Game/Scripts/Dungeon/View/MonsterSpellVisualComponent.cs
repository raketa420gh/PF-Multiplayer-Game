using Fusion;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// Draws and voices a monster's beam on every client from the networked phase and target (MonsterSpellComponent): the charge
    /// at the staff and the sigil under it while it casts, the beam while it holds, a fizzle when it is broken off.
    public sealed class MonsterSpellVisualComponent : NetworkBehaviour
    {
        [SerializeField]
        private MonsterSpellComponent _spell;

        [SerializeField]
        private MonsterComponent _monster;

        [SerializeField]
        private VfxStyle _style = VfxStyle.Dark;

        [SerializeField]
        private Color _color = new(0.42f, 0.1f, 0.78f);

        private const float LoopFade = 0.25f;

        private SpellPhase _phase;
        private GameObject _charge;
        private GameObject _sigil;
        private GameObject _ray;
        private AudioSource _loop;
        private float _loopVolume;

        public override void Spawned()
        {
            _loop = gameObject.AddComponent<AudioSource>();
            _loop.loop = true;
            _loop.playOnAwake = false;
            _loop.spatialBlend = 1f;
            _loop.rolloffMode = AudioRolloffMode.Linear;
            _loop.minDistance = 1.5f;
            _loop.maxDistance = 26f;
            _loop.dopplerLevel = 0f;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            Enter(SpellPhase.None, false);
        }

        public override void Render()
        {
            AdventurerComponent target = _spell.Target;
            SpellPhase phase = _monster.Fighter.Health.IsAlive ? _spell.Phase : SpellPhase.None;

            // A beam needs both ends: until the target is known here, nothing shows.
            if (phase == SpellPhase.Channel && target == null)
                phase = SpellPhase.None;

            if (phase != _phase)
                Enter(phase, true);

            _loop.volume = Mathf.MoveTowards(_loop.volume, _loopVolume, Time.deltaTime / LoopFade);

            if (_loopVolume <= 0f && _loop.volume <= 0f && _loop.isPlaying)
                _loop.Stop();
        }

        private void Enter(SpellPhase phase, bool isAudible)
        {
            SpellPhase previous = _phase;
            _phase = phase;
            AbilityVfx.Fade(_charge);
            AbilityVfx.Fade(_sigil);
            AbilityVfx.Fade(_ray);
            _charge = _sigil = _ray = null;
            MonsterSoundConfig sounds = _monster.Config.Sounds;
            Transform tip = _spell.Tip;

            switch (phase)
            {
                case SpellPhase.Cast:
                    _charge = AbilityVfx.SpellCharge(_style, tip, transform, _color, _monster.Config.Spell.CastTime, out _sigil);
                    Loop(sounds?.CastLoop, 0.75f);
                    break;
                case SpellPhase.Channel:
                    _ray = AbilityVfx.SpellRay(_style, tip, _spell.Target.Fighter.Body, _color);
                    AbilityVfx.Burst(_style, tip.position, 0.35f, _color);
                    Play(sounds?.BeamStart, tip.position, 1f, isAudible);
                    Loop(sounds?.BeamLoop, 0.85f);
                    break;
                default:
                    _loopVolume = 0f;

                    if (previous != SpellPhase.None && tip != null)
                        Play(sounds?.BeamStop, tip.position, 0.8f, isAudible);
                    break;
            }
        }

        private void Loop(AudioClip[] clips, float volume)
        {
            AudioClip clip = MonsterSoundConfig.Pick(clips);
            _loopVolume = clip != null ? volume : 0f;

            if (clip == null)
                return;

            _loop.clip = clip;
            _loop.volume = 0f;
            _loop.pitch = Random.Range(0.96f, 1.04f);
            _loop.time = Random.Range(0f, clip.length * 0.5f);
            _loop.Play();
        }

        private void Play(AudioClip[] clips, Vector3 position, float volume, bool isAudible)
        {
            if (isAudible)
                DungeonAudioComponent.Play(MonsterSoundConfig.Pick(clips), position, volume, Random.Range(0.95f, 1.05f), transform);
        }
    }
}
