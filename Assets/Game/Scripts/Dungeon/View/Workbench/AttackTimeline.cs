using Game.Scripts.Battle;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Scripts.Dungeon
{
    /// The phases of a swing to scale, in real seconds at the current action speed, with the combo window under them and a playhead
    /// that runs while the swing is played.
    public sealed class AttackTimeline : VisualElement
    {
        private const float LabelShare = 0.09f;

        private readonly VisualElement[] _phases = new VisualElement[3];
        private readonly Label[] _times = new Label[3];
        private readonly VisualElement _combo;
        private readonly VisualElement _chain;
        private readonly VisualElement _playhead;
        private readonly Label _summary;

        public AttackTimeline()
        {
            AddToClassList("wb-timeline");
            VisualElement track = WorkbenchUi.Box("wb-timeline-track", this);

            for (int i = 0; i < _phases.Length; i++)
            {
                _phases[i] = WorkbenchUi.Box("wb-phase", track);
                _phases[i].AddToClassList("wb-phase-" + i);
                _times[i] = WorkbenchUi.Text(string.Empty, "wb-phase-time", _phases[i]);
            }

            _chain = WorkbenchUi.Box("wb-timeline-chain", track);
            _playhead = WorkbenchUi.Box("wb-timeline-playhead", track);
            VisualElement window = WorkbenchUi.Box("wb-timeline-window", this);
            _combo = WorkbenchUi.Box("wb-timeline-combo", window);
            _summary = WorkbenchUi.Text(string.Empty, "wb-timeline-summary", this);
        }

        /// comboStart and comboEnd are clip times, as the config keeps them.
        public void Refresh(MeleeAttackConfig attack, float comboStart, float comboEnd, bool hasNext, float cooldown, CombatComponent combat)
        {
            float duration = Mathf.Max(attack.Duration, 0.01f);
            float speed = combat != null ? Mathf.Max(combat.ActionSpeed, 0.01f) : 1f;
            float[] lengths = { attack.ActiveStart, attack.ActiveEnd - attack.ActiveStart, attack.RecoveryTime };

            for (int i = 0; i < _phases.Length; i++)
            {
                _phases[i].style.flexGrow = lengths[i];
                _times[i].text = lengths[i] / duration > LabelShare ? WorkbenchUi.Seconds(lengths[i] / speed) : string.Empty;
            }

            float next = Mathf.Min(attack.ActiveEnd + attack.ChainDelay, duration);
            float from = Mathf.Clamp01(attack.FromClipTime(comboStart) / duration);
            float to = Mathf.Clamp01(attack.FromClipTime(comboEnd) / duration);
            _combo.style.left = Length.Percent(from * 100f);
            _combo.style.width = Length.Percent(Mathf.Max(0f, to - from) * 100f);
            _chain.style.left = Length.Percent(next / duration * 100f);
            WorkbenchUi.SetShown(_combo, hasNext);
            WorkbenchUi.SetShown(_chain, hasNext);
            bool isPlaying = combat != null && combat.State == CombatState.Attack && combat.Attack == attack;
            WorkbenchUi.SetShown(_playhead, isPlaying);

            if (isPlaying)
                _playhead.style.left = Length.Percent(Mathf.Clamp01(combat.StateTime / duration) * 100f);

            _summary.text = hasNext
                ? $"{WorkbenchUi.Seconds(duration / speed)} s in game  ·  next swing at {WorkbenchUi.Seconds(next / speed)} s  ·  combo input {WorkbenchUi.Seconds(from * duration / speed)}–{WorkbenchUi.Seconds(to * duration / speed)} s"
                : $"{WorkbenchUi.Seconds(duration / speed)} s in game  ·  then {WorkbenchUi.Seconds(cooldown)} s before a new series";
        }
    }
}
