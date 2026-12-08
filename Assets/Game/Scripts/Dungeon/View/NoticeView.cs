using TMPro;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// A line at the top of the screen for a few seconds, over any open window: what has just happened to the local player
    /// (DungeonContext.Notify).
    public sealed class NoticeView : MonoBehaviour
    {
        [SerializeField]
        private DungeonContext _context;

        [SerializeField]
        private TMP_Text _text;

        [SerializeField]
        private float _duration = 6f;

        [SerializeField]
        private float _fade = 1f;

        private float _time = float.MaxValue;

        private void OnEnable()
        {
            _context.OnNotice += OnNotice;
        }

        private void OnDisable()
        {
            _context.OnNotice -= OnNotice;
        }

        private void Update()
        {
            _time += Time.unscaledDeltaTime;
            _text.alpha = Mathf.Clamp01((_duration - _time) / _fade);
        }

        private void OnNotice(string text)
        {
            _text.text = text;
            _time = 0f;
        }
    }
}
