using Fusion;
using Game.Scripts.Battle;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// The spell being gathered, seen and heard on every client from the networked cast state. With a focus in the hands (a staff)
    /// it burns at its head in the look of its element, the crystal lit in its colour, through the hold and the swing that sends
    /// it off, and bursts there as it leaves; with none it is a ball in the clawed fingers of the casting hand, growing with the
    /// charge and staying a moment as the hand throws it. The element's sounds follow: its start, the held loop.
    public sealed class SpellChargeComponent : NetworkBehaviour
    {
        [SerializeField]
        private AdventurerComponent _adventurer;

        [SerializeField]
        private Animator _animator;

        [SerializeField]
        private WeaponViewComponent _weapons;

        [SerializeField]
        private Transform _ball;

        [SerializeField]
        private ParticleSystem[] _particles;

        [SerializeField]
        private Light _light;

        [SerializeField]
        private float _linger = 0.3f;

        [SerializeField]
        private float _lift = 0.04f;

        [SerializeField]
        private float _lightIntensity = 0.8f;

        [SerializeField, Tooltip("Emission of a focus crystal while a spell is cast through it, times the spell's colour")]
        private float _glowIntensity = 2.5f;

        [SerializeField]
        private float _loopVolume = 0.55f;

        [SerializeField]
        private float _loopFade = 0.15f;

        [SerializeField]
        private float _burstRadius = 0.35f;

        private static readonly HumanBodyBones[] s_claw =
        {
            HumanBodyBones.RightThumbDistal, HumanBodyBones.RightIndexDistal, HumanBodyBones.RightMiddleDistal,
            HumanBodyBones.RightRingDistal, HumanBodyBones.RightLittleDistal, HumanBodyBones.RightMiddleProximal
        };

        private Transform[] _claw;
        private AudioSource _loop;
        private AbilityConfig _spell;
        private WeaponVisual _focus;
        private GameObject _focusCharge;
        private bool _wasHolding;
        private bool _wasReleasing;
        private float _loopTarget;
        private float _charge;
        private float _left;
        private float _flicker;

        private void Awake()
        {
            _claw = new Transform[s_claw.Length];

            for (int i = 0; i < s_claw.Length; i++)
                _claw[i] = _animator.GetBoneTransform(s_claw[i]) ?? _animator.GetBoneTransform(HumanBodyBones.RightHand);

            _ball.gameObject.SetActive(false);
            _loop = gameObject.AddComponent<AudioSource>();
            _loop.loop = true;
            _loop.playOnAwake = false;
            _loop.spatialBlend = 1f;
            _loop.rolloffMode = AudioRolloffMode.Linear;
            _loop.minDistance = 1.5f;
            _loop.maxDistance = 22f;
            _loop.dopplerLevel = 0f;
            _loop.volume = 0f;
        }

        private void LateUpdate()
        {
            if (Object == null || !Object.IsValid)
                return;

            UpdateCast();
            UpdateBall();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            End(false);
        }

        private void UpdateCast()
        {
            bool isHolding = _adventurer.IsHoldingCast;
            bool isReleasing = _adventurer.IsReleasingCast;
            CombatComponent combat = _adventurer.Fighter.Combat;

            if (isHolding && !_wasHolding && _adventurer.CastSpell != null)
                Begin(_adventurer.CastSpell);
            // The spell has left while the swing goes on; a swing broken off takes it away without a burst.
            else if (!isHolding && !isReleasing && (_wasHolding || _wasReleasing))
                End(_wasReleasing && combat.State == CombatState.Busy && combat.BusyKind == AdventurerComponent.BusyRelease);

            _wasHolding = isHolding;
            _wasReleasing = isReleasing;
            _loop.volume = Mathf.MoveTowards(_loop.volume, _loopTarget, Time.deltaTime / _loopFade);

            if (_loopTarget <= 0f && _loop.volume <= 0f && _loop.isPlaying)
                _loop.Stop();
        }

        private void Begin(AbilityConfig spell)
        {
            End(false);
            _spell = spell;

            foreach (ParticleSystem particles in _particles)
            {
                ParticleSystem.MainModule main = particles.main;
                main.startColor = spell.Color;
            }

            _focus = _weapons != null ? _weapons.Focus : null;

            if (_focus != null)
            {
                _focusCharge = AbilityVfx.FocusCharge(spell.Vfx, _focus.CastTip, spell.Color);
                _focus.SetGlow(spell.Color * _glowIntensity);
            }

            SpellElementConfig element = spell.Element;

            if (element == null)
                return;

            Vector3 position = _focus != null ? _focus.CastTip.position : transform.position + Vector3.up * 1.4f;
            DungeonAudioComponent.Play(SpellElementConfig.Pick(element.Start), position, 1f, Random.Range(0.96f, 1.04f), transform);

            if (element.Loop == null)
                return;

            _loop.clip = element.Loop;
            _loop.pitch = Random.Range(0.97f, 1.03f);
            _loop.Play();
            _loopTarget = _loopVolume;
        }

        private void End(bool isSent)
        {
            _loopTarget = 0f;

            if (_focus != null)
            {
                if (isSent && _spell != null)
                    AbilityVfx.Burst(_spell.Vfx, _focus.CastTip.position, _burstRadius, _spell.Color);

                _focus.SetGlow(Color.black);
            }

            AbilityVfx.Fade(_focusCharge, 0.6f);
            _focusCharge = null;
            _focus = null;
        }

        private void UpdateBall()
        {
            if (_adventurer.IsHoldingCast && _focus == null && _spell != null)
            {
                _charge = _adventurer.CastCharge;
                _left = _linger;
            }
            else
            {
                _left -= Time.deltaTime;
            }

            bool isShown = _spell != null && _left > 0f;

            if (_ball.gameObject.activeSelf != isShown)
                _ball.gameObject.SetActive(isShown);

            if (!isShown)
                return;

            Vector3 center = Vector3.zero;

            foreach (Transform bone in _claw)
                center += bone.position;

            float scale = Mathf.Lerp(0.35f, 1f, _charge) * Mathf.Clamp01(_left / (_linger * 0.5f));
            _ball.SetPositionAndRotation(center / _claw.Length + Vector3.up * _lift, Quaternion.identity);
            _ball.localScale = Vector3.one * scale;

            // Lightning crackles, everything else breathes.
            bool isLightning = _spell.Kind is AbilityKind.ChainLightning or AbilityKind.LightningStrike;
            _flicker += Time.deltaTime * (isLightning ? 30f : 8f);
            float flicker = 1f + (Mathf.PerlinNoise(_flicker, 0.3f) - 0.5f) * (isLightning ? 1.2f : 0.3f);
            _light.color = _spell.Color;
            _light.intensity = _lightIntensity * scale * flicker;
        }
    }
}
