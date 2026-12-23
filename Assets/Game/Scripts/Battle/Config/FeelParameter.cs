using System;
using System.Reflection;
using UnityEngine;

namespace Game.Scripts.Battle
{
    /// One number of the game's feel that can be turned while the game runs. It writes into the live config, so everything that
    /// reads the config feels it on the next tick.
    public sealed class FeelParameter
    {
        public string Key { get; }
        public string Label { get; }
        public string Hint { get; }
        public float Min { get; }
        public float Max { get; }
        public float Step { get; }
        /// What the config asset holds, without any tuning.
        public float Default { get; }
        /// What the tuning asset holds: the value the game starts with.
        public float Saved => _saved;
        public float Value => _get();
        public bool IsChanged => IsDifferent(Value, Default);
        public bool IsUnsaved => IsDifferent(Value, _saved);

        private const BindingFlags FieldFlags = BindingFlags.Instance | BindingFlags.NonPublic;

        private readonly Func<float> _get;
        private readonly Action<float> _set;
        private float _saved;

        public FeelParameter(string key, string label, string hint, float min, float max, float step, Func<float> get, Action<float> set)
        {
            Key = key;
            Label = label;
            Hint = hint;
            Min = min;
            Step = step;
            _get = get;
            _set = set;
            Default = _saved = get();
            Max = Mathf.Max(max, Default);
        }

        /// A private serialized number of a config: the configs stay read-only for the gameplay code.
        public static FeelParameter Field(string key, object owner, string field, string label, string hint, float min, float max, float step = 0.01f)
        {
            FieldInfo info = owner.GetType().GetField(field, FieldFlags) ?? throw new MissingFieldException(owner.GetType().Name, field);
            bool isWhole = info.FieldType == typeof(int);

            return new FeelParameter(key, label, hint, min, max, isWhole ? 1f : step, () => Convert.ToSingle(info.GetValue(owner)),
                value => info.SetValue(owner, isWhole ? Mathf.RoundToInt(value) : (object)value));
        }

        public void Set(float value)
        {
            if (float.IsNaN(value))
                return;

            // The untouched default may lie between two steps.
            _set(IsDifferent(value, Default) ? Mathf.Clamp(Mathf.Round(value / Step) * Step, Min, Max) : Default);
        }

        public void SetSaved(float value)
        {
            _saved = value;
        }

        private static bool IsDifferent(float a, float b)
        {
            return Mathf.Abs(a - b) > 0.0005f;
        }
    }
}
