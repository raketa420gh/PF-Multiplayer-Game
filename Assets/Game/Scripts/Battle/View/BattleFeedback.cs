using System;
using TMPro;
using UnityEngine;

namespace Game.Scripts.Battle
{
    public sealed class BattleFeedback : MonoBehaviour
    {
        [SerializeField]
        private ParticleSystem _hitVfx;

        [SerializeField]
        private ParticleSystem _blockVfx;

        [SerializeField]
        private TextMeshPro _popupPrefab;

        [SerializeField]
        private int _popupCount = 12;

        [SerializeField]
        private float _popupLifetime = 1f;

        [SerializeField]
        private float _popupRiseSpeed = 0.8f;

        [SerializeField]
        private Color _hitColor = Color.white;

        [SerializeField]
        private Color _headColor = new(1f, 0.8f, 0.2f);

        [SerializeField]
        private Color _blockColor = new(0.5f, 0.8f, 1f);

        [Header("Audio")]
        [SerializeField, Tooltip("Template of the voices: its settings are copied to every voice of the pool")]
        private AudioSource _audioSource;

        [SerializeField]
        private AudioClip[] _hitClips;

        [SerializeField]
        private AudioClip[] _blockClips;

        [SerializeField]
        private AudioClip[] _worldClips;

        [SerializeField]
        private AudioClip[] _swingClips;

        [SerializeField]
        private AudioClip[] _shotClips;

        [SerializeField, Tooltip("Recorded weapon sets by id; a blow without a set falls back to the clips above")]
        private WeaponSoundConfig[] _weaponSounds = Array.Empty<WeaponSoundConfig>();

        [SerializeField]
        private int _voiceCount = 8;

        [SerializeField]
        private float _pitchSpread = 0.06f;

        [SerializeField, Tooltip("Swing pitch of the shortest and of the longest weapon")]
        private Vector2 _swingPitch = new(1.25f, 0.8f);

        [SerializeField, Tooltip("Weapon reach that maps onto the swing pitch range")]
        private Vector2 _swingReach = new(1f, 2f);

        /// A blow the guard barely feels rings higher.
        private const float WeakBlockPitch = 1.12f;

        private TextMeshPro[] _popups;
        private float[] _popupTimes;
        private int _nextPopup;
        private AudioSource[] _voices;
        private Transform[] _emitters;
        private Vector3[] _offsets;
        private int _nextVoice;

        private void Awake()
        {
            _popups = new TextMeshPro[_popupCount];
            _popupTimes = new float[_popupCount];

            for (int i = 0; i < _popupCount; i++)
            {
                _popups[i] = Instantiate(_popupPrefab, transform);
                _popups[i].gameObject.SetActive(false);
            }

            _voices = new AudioSource[_voiceCount];
            _emitters = new Transform[_voiceCount];
            _offsets = new Vector3[_voiceCount];

            for (int i = 0; i < _voiceCount; i++)
            {
                AudioSource voice = new GameObject("Voice" + i).AddComponent<AudioSource>();
                voice.transform.SetParent(transform, false);
                voice.playOnAwake = false;
                voice.volume = _audioSource.volume;
                voice.spatialBlend = _audioSource.spatialBlend;
                voice.rolloffMode = _audioSource.rolloffMode;
                voice.minDistance = _audioSource.minDistance;
                voice.maxDistance = _audioSource.maxDistance;
                voice.dopplerLevel = 0f;
                _voices[i] = voice;
            }
        }

        private void LateUpdate()
        {
            for (int i = 0; i < _voiceCount; i++)
            {
                if (_emitters[i] != null && _voices[i].isPlaying)
                    _voices[i].transform.position = _emitters[i].position + _offsets[i];
            }

            Quaternion rotation = BattleContext.Instance.Camera.transform.rotation;

            for (int i = 0; i < _popupCount; i++)
            {
                TextMeshPro popup = _popups[i];

                if (!popup.gameObject.activeSelf)
                    continue;

                _popupTimes[i] += Time.deltaTime;
                popup.transform.position += Vector3.up * (_popupRiseSpeed * Time.deltaTime);
                popup.transform.rotation = rotation;
                popup.alpha = 1f - Mathf.Clamp01(_popupTimes[i] / _popupLifetime);

                if (_popupTimes[i] >= _popupLifetime)
                    popup.gameObject.SetActive(false);
            }
        }

        public void PlayHit(HitEventData hit, ImpactSurface surface)
        {
            ParticleSystem vfx = hit.Result == HitResult.Hit ? _hitVfx : _blockVfx;

            vfx.transform.SetPositionAndRotation(hit.Point,
                hit.Normal == Vector3.zero ? Quaternion.identity : Quaternion.LookRotation(hit.Normal));
            vfx.Play();

            PlayClip(GetClips(GetSounds(hit.Sound), surface) ?? (hit.Result == HitResult.Hit ? _hitClips : _blockClips), hit.Point,
                hit.Reaction == BlockReaction.Weak ? WeakBlockPitch : 1f);
        }

        /// A number over the point of a hit, for targets that show what they take.
        public void ShowDamage(Vector3 point, int damage, Color color)
        {
            ShowPopup(point, damage.ToString(), color);
        }

        public void PlayWorldHit(Vector3 point, Vector3 normal, WeaponSoundConfig sounds, ImpactSurface surface)
        {
            _blockVfx.transform.SetPositionAndRotation(point, Quaternion.LookRotation(normal));
            _blockVfx.Play();
            PlayClip(GetClips(sounds, surface) ?? _worldClips, point);
        }

        /// Recorded swings carry their own weight; the synthesized fallback drops in pitch with reach, as long weapons move more air.
        public void PlaySwing(Vector3 position, float reach, WeaponSoundConfig sounds, int attack, bool isRiposte, Transform emitter = null)
        {
            AudioClip[] swing = sounds != null ? sounds.GetSwing(attack, isRiposte) : Array.Empty<AudioClip>();

            if (swing.Length > 0)
            {
                PlayClip(swing, position, 1f, emitter);

                return;
            }

            PlayClip(_swingClips, position, Mathf.Lerp(_swingPitch.x, _swingPitch.y, Mathf.InverseLerp(_swingReach.x, _swingReach.y, reach)), emitter);
        }

        public void PlayEquip(Vector3 position, WeaponSoundConfig sounds, Transform emitter = null)
        {
            if (sounds != null)
                PlayClip(sounds.Get(ItemSound.Equip), position, 1f, emitter);
        }

        /// A weapon with recorded shots sounds its own, heard close by the shooter and from afar by everyone else; reach: how many
        /// times farther than usual it is heard.
        public void PlayShot(Vector3 position, WeaponSoundConfig sounds, bool isOwn, Transform emitter = null, float reach = 1f)
        {
            AudioClip[] fire = sounds == null ? Array.Empty<AudioClip>() : isOwn ? sounds.Fire : sounds.FireFar;

            if (fire.Length == 0)
            {
                PlayClip(_shotClips, position, 1f, emitter, reach);

                return;
            }

            PlayClip(fire, position, 1f, emitter, reach);
            PlayClip(isOwn ? sounds.Flight : sounds.FlightFar, position, 1f, emitter, reach);
        }

        public void Play(AudioClip[] clips, Vector3 position, Transform emitter = null)
        {
            PlayClip(clips, position, 1f, emitter);
        }

        public WeaponSoundConfig GetSounds(byte id)
        {
            return id > 0 && id <= _weaponSounds.Length ? _weaponSounds[id - 1] : null;
        }

        private static AudioClip[] GetClips(WeaponSoundConfig sounds, ImpactSurface surface)
        {
            AudioClip[] clips = sounds != null ? sounds.Get(surface) : null;

            return clips != null && clips.Length > 0 ? clips : null;
        }

        private static string GetText(HitEventData hit)
        {
            return hit.Result switch
            {
                HitResult.Blocked => "BLOCK",
                _ => hit.Zone == HitZone.Head ? $"HEAD {hit.Damage}" : hit.Damage.ToString()
            };
        }

        private void ShowPopup(Vector3 position, string text, Color color)
        {
            TextMeshPro popup = _popups[_nextPopup];
            _popupTimes[_nextPopup] = 0f;
            _nextPopup = (_nextPopup + 1) % _popupCount;

            popup.transform.position = position + Vector3.up * 0.25f;
            popup.text = text;
            popup.color = color;
            popup.gameObject.SetActive(true);
        }

        private void PlayClip(AudioClip[] clips, Vector3 position, float pitch = 1f, Transform emitter = null, float reach = 1f)
        {
            if (clips.Length == 0)
                return;

            AudioSource voice = _voices[_nextVoice];
            _emitters[_nextVoice] = emitter;
            _offsets[_nextVoice] = emitter != null ? position - emitter.position : Vector3.zero;
            _nextVoice = (_nextVoice + 1) % _voices.Length;
            voice.transform.position = position;
            voice.maxDistance = _audioSource.maxDistance * reach;
            voice.pitch = pitch * UnityEngine.Random.Range(1f - _pitchSpread, 1f + _pitchSpread);
            voice.clip = clips[UnityEngine.Random.Range(0, clips.Length)];
            voice.Play();
        }
    }
}
