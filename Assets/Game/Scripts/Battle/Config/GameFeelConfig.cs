using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game.Scripts.Battle
{
    /// Parameters of one thing (a swing, a block, the movement) shown together.
    public sealed class FeelGroup
    {
        public string Title { get; }
        /// The config the numbers belong to: a MeleeAttackConfig for a swing.
        public object Target { get; }
        public IReadOnlyList<FeelParameter> Parameters { get; }

        public FeelGroup(string title, object target, params FeelParameter[] parameters)
        {
            Title = title;
            Target = target;
            Parameters = parameters;
        }
    }

    /// Hand tuning of timings, slows and movement on top of the battle configs. The configs are generated and a rebuild overwrites
    /// them; what is tuned here is kept apart by key and laid over them when a gameplay scene starts, on every peer.
    [CreateAssetMenu(menuName = "Game/Battle/Game Feel Config")]
    public sealed class GameFeelConfig : ScriptableObject
    {
        [Serializable]
        private struct Entry
        {
            public string Key;
            public float Value;
        }

        /// Every parameter in an order all peers share: the index is what goes over the network.
        public IReadOnlyList<FeelParameter> Parameters => _parameters;
        public IReadOnlyList<WeaponConfig> Weapons => _weapons;
        public FeelGroup Tempo => _tempo;
        public FeelGroup Movement => _movementGroup;
        public int UnsavedCount => _parameters.Count(parameter => parameter.IsUnsaved);

        [SerializeField]
        private CombatConfig _combat;

        [SerializeField]
        private MovementConfig _movement;

        [SerializeField, Tooltip("Every weapon of the fighters' catalog, monsters' own included")]
        private WeaponConfig[] _weapons = Array.Empty<WeaponConfig>();

        [SerializeField]
        private Entry[] _entries = Array.Empty<Entry>();

        /// Keeps the tuned configs loaded between scenes, so their defaults are read once, before anything is changed.
        private static GameFeelConfig s_applied;

        private readonly List<FeelParameter> _parameters = new();
        private readonly Dictionary<WeaponConfig, FeelGroup[]> _weaponGroups = new();
        private FeelGroup _tempo;
        private FeelGroup _movementGroup;

        /// Lays the saved tuning over the configs, once per run of the game.
        public void Apply()
        {
            if (s_applied == this)
                return;

            s_applied = this;
            Build();

            foreach (Entry entry in _entries)
            {
                FeelParameter parameter = _parameters.Find(p => p.Key == entry.Key);

                if (parameter == null)
                    continue;

                parameter.Set(entry.Value);
                parameter.SetSaved(parameter.Value);
            }

#if UNITY_EDITOR
            // The configs are assets: what a play session changed in memory must not leak into edit mode.
            Application.quitting += Restore;
#endif
        }

        /// The weapon's own timings first, then its swings in the order of the series, the riposte last.
        public IReadOnlyList<FeelGroup> GetGroups(WeaponConfig weapon)
        {
            return _weaponGroups.TryGetValue(weapon, out FeelGroup[] groups) ? groups : Array.Empty<FeelGroup>();
        }

        public int IndexOf(FeelParameter parameter)
        {
            return _parameters.IndexOf(parameter);
        }

        public void Set(int index, float value)
        {
            if (index >= 0 && index < _parameters.Count)
                _parameters[index].Set(value);
        }

#if UNITY_EDITOR
        /// Writes everything that differs from the configs into this asset.
        public void Save()
        {
            _entries = _parameters.Where(parameter => parameter.IsChanged).Select(parameter => new Entry { Key = parameter.Key, Value = parameter.Value }).ToArray();
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(this);

            foreach (FeelParameter parameter in _parameters)
                parameter.SetSaved(parameter.Value);
        }

        private void Restore()
        {
            Application.quitting -= Restore;
            s_applied = null;

            foreach (FeelParameter parameter in _parameters)
                parameter.Set(parameter.Default);
        }
#endif

        private void Build()
        {
            _parameters.Clear();
            _weaponGroups.Clear();
            _tempo = Add(BuildTempo());
            _movementGroup = Add(BuildMovement());

            foreach (WeaponConfig weapon in _weapons)
            {
                if (weapon != null)
                    _weaponGroups[weapon] = BuildWeapon(weapon).Select(Add).ToArray();
            }
        }

        private FeelGroup Add(FeelGroup group)
        {
            _parameters.AddRange(group.Parameters);

            return group;
        }

        private FeelGroup BuildTempo()
        {
            return new FeelGroup("Tempo and slows", _combat,
                FeelParameter.Field("Combat/Tempo", _combat, "_baseActionSpeed", "Combat tempo", "Speed of every attack, guard raise and draw, before the stats of the fighter", 0.2f, 1.5f, 0.005f),
                FeelParameter.Field("Combat/Equip", _combat, "_equipTime", "Plain equip time", "Seconds to swap weapons that have no draw clip of their own", 0f, 1.5f),
                FeelParameter.Field("Combat/DeflectedMove", _combat, "_deflectedMoveMultiplier", "Move while deflected", "Share of the run speed after the blade bounced off a wall or a shield", 0f, 1f),
                FeelParameter.Field("Combat/StaggerMove", _combat, "_staggerMoveMultiplier", "Move while staggered", "Share of the run speed while stunned", 0f, 1f),
                FeelParameter.Field("Combat/BusyMove", _combat, "_busyMoveMultiplier", "Move while busy", "Share of the run speed while casting, drinking or bandaging", 0f, 1f));
        }

        private FeelGroup BuildMovement()
        {
            return new FeelGroup("Movement", _movement,
                FeelParameter.Field("Movement/Run", _movement, "_runSpeed", "Run speed", "Metres per second at 300 move speed; monsters scale from it too", 1f, 8f, 0.02f),
                FeelParameter.Field("Movement/Walk", _movement, "_walkMultiplier", "Walk", "Share of the run speed with Shift held", 0.1f, 1f),
                FeelParameter.Field("Movement/Crouch", _movement, "_crouchMultiplier", "Crouch", "Share of the run speed while crouched", 0.1f, 1f),
                FeelParameter.Field("Movement/Backpedal", _movement, "_backpedalMultiplier", "Backpedal", "Share of the run speed walking backwards", 0.1f, 1f),
                FeelParameter.Field("Movement/Strafe", _movement, "_strafeMultiplier", "Strafe", "Share of the run speed sideways", 0.1f, 1f),
                FeelParameter.Field("Movement/Acceleration", _movement, "_acceleration", "Acceleration", "How fast the body picks up speed", 5f, 120f, 1f),
                FeelParameter.Field("Movement/Braking", _movement, "_braking", "Braking", "How fast the body stops once the keys are let go", 1f, 60f, 0.5f),
                FeelParameter.Field("Movement/Jump", _movement, "_jumpImpulse", "Jump", "Speed upwards at the push-off", 2f, 12f, 0.1f),
                FeelParameter.Field("Movement/Gravity", _movement, "_gravity", "Gravity", "Lower is heavier", -40f, -5f, 0.5f),
                FeelParameter.Field("Movement/CrouchTime", _movement, "_crouchTransitionTime", "Crouch time", "Seconds to go down or stand up", 0.05f, 0.6f));
        }

        private static IEnumerable<FeelGroup> BuildWeapon(WeaponConfig weapon)
        {
            string key = weapon.name + "/";
            List<FeelParameter> own = new List<FeelParameter>();

            if (weapon.Attacks.Length > 0)
            {
                own.Add(FeelParameter.Field(key + "Cooldown", weapon, "_comboCooldown", "Pause after series", "Real seconds after the last swing before a new series may start", 0f, 4f));
                own.Add(FeelParameter.Field(key + "Deflect", weapon, "_deflectDuration", "Deflect recovery", "Real seconds the weapon is out of play after it bounced off a wall", 0f, 2f));
                own.Add(FeelParameter.Field(key + "Blocked", weapon, "_blockedDuration", "Blocked recovery", "Real seconds the weapon is out of play after a guard stopped it, 0 = as off a wall", 0f, 2f));
            }

            if (weapon.IsRanged)
                own.AddRange(BuildRanged(key + "Ranged/", weapon.Ranged));

            if (weapon.Block.CanBlock)
                own.AddRange(BuildBlock(key + "Block/", weapon.Block));

            yield return new FeelGroup("Weapon", weapon, own.ToArray());

            for (int i = 0; i < weapon.Attacks.Length; i++)
                yield return BuildAttack($"{key}Attack{i}/", $"Attack {i + 1}", weapon.Attacks[i]);

            if (weapon.HasRiposte)
                yield return BuildAttack(key + "Riposte/", "Riposte", weapon.Riposte);
        }

        private static IEnumerable<FeelParameter> BuildBlock(string key, BlockConfig block)
        {
            yield return FeelParameter.Field(key + "Move", block, "_moveMultiplier", "Move while blocking", "Share of the run speed with the guard up", 0f, 1f);
            yield return FeelParameter.Field(key + "Raise", block, "_raiseTime", "Guard up", "Seconds before the raised guard starts to block", 0f, 1f);
            yield return FeelParameter.Field(key + "Weak", block, "_weakReaction", "Weak block reaction", "Real seconds the guard is driven away by a blow lighter than it; the riposte window", 0.1f, 3f);
            yield return FeelParameter.Field(key + "Mid", block, "_midReaction", "Mid block reaction", "The same for a blow as heavy as the guard", 0.1f, 3f);
            yield return FeelParameter.Field(key + "Heavy", block, "_heavyReaction", "Heavy block reaction", "The same for a blow heavier than the guard; the attacker is not deflected", 0.1f, 3f);
        }

        private static IEnumerable<FeelParameter> BuildRanged(string key, RangedConfig ranged)
        {
            yield return FeelParameter.Field(key + "Move", ranged, "_drawMoveMultiplier", "Move while drawing", "Share of the run speed with the string drawn", 0f, 1f);
            yield return FeelParameter.Field(key + "MinDraw", ranged, "_minDrawTime", "Shortest draw", "A string let go earlier looses nothing", 0f, 2f);
            yield return FeelParameter.Field(key + "FullDraw", ranged, "_fullDrawTime", "Full draw", "Seconds to full power", 0.05f, 3f);
            yield return FeelParameter.Field(key + "Reload", ranged, "_reloadTime", "Reload", "Real seconds between a shot and the next draw", 0f, 8f);
            yield return FeelParameter.Field(key + "MinSpeed", ranged, "_minSpeed", "Slowest shot", "Metres per second at the shortest draw", 1f, 120f, 0.5f);
            yield return FeelParameter.Field(key + "MaxSpeed", ranged, "_maxSpeed", "Fastest shot", "Metres per second at the full draw", 1f, 120f, 0.5f);
            yield return FeelParameter.Field(key + "Gravity", ranged, "_gravity", "Drop", "Gravity of the projectile", -30f, 0f, 0.1f);
        }

        private static FeelGroup BuildAttack(string key, string title, MeleeAttackConfig attack)
        {
            return new FeelGroup(title, attack,
                Phase(key + "Windup", attack, 0, attack.ActiveStart, "Windup", "From the button to the blow"),
                Phase(key + "Active", attack, 1, attack.ActiveEnd - attack.ActiveStart, "Active", "While the blade cuts"),
                Phase(key + "Recovery", attack, 2, attack.RecoveryTime, "Recovery", "From the end of the blow to rest"),
                FeelParameter.Field(key + "Move", attack, "_moveMultiplier", "Move while swinging", "Share of the run speed during the whole swing; monsters stand still anyway", 0f, 1.2f),
                FeelParameter.Field(key + "Chain", attack, "_chainDelay", "Delay to next swing", "Part of the recovery played before a queued swing takes over", 0f, 1f),
                FeelParameter.Field(key + "ComboStart", attack, "_comboWindowStart", "Combo input from", "Clip time from which the held button queues the next swing", 0f, 3f),
                FeelParameter.Field(key + "ComboEnd", attack, "_comboWindowEnd", "Combo input to", "Clip time after which it no longer does", 0f, 3f),
                FeelParameter.Field(key + "Damage", attack, "_damage", "Damage", "Before stats, zones and armour", 0f, 120f),
                FeelParameter.Field(key + "Stagger", attack, "_staggerDuration", "Victim stagger", "Real seconds the victim flinches", 0f, 1.5f));
        }

        /// The length of a phase is tuned as the stretch of its part of the clip, so the animation and the blade trace follow it.
        private static FeelParameter Phase(string key, MeleeAttackConfig attack, int axis, float length, string label, string hint)
        {
            float clip = Mathf.Max(length, 0.01f);

            return new FeelParameter(key, label, hint, 0.02f, Mathf.Max(1f, length * 2.5f), 0.01f, () => attack.Stretch[axis] * clip, value =>
            {
                Vector3 stretch = attack.Stretch;
                stretch[axis] = value / clip;
                attack.SetStretch(stretch);
            });
        }
    }
}
