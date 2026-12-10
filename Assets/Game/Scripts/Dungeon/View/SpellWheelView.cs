using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Scripts.Dungeon
{
    /// Radial menu held open with the memory skill key: moving the mouse to a sector readies that spell at once, a form is taken on release.
    /// A wheel opened with a centre zone selects it while the cursor stays in the middle. The wheel is a polygon of sectors with a
    /// square cell in each; the selected sector lights up whole.
    public sealed class SpellWheelView : DisplayableView
    {
        public const int Center = -2;
        public const int MinSectors = 3;

        public int Selected => _selected;

        [SerializeField]
        private RectTransform _slotPrefab;

        [SerializeField]
        private RectTransform _slotsRoot;

        [SerializeField]
        private WheelGraphic _wheel;

        [SerializeField]
        private TMP_Text _titleText;

        [SerializeField]
        private TMP_Text _centerText;

        [SerializeField]
        private RectTransform _cursorMark;

        [SerializeField, Tooltip("How far the cursor mark goes from the centre")]
        private float _radius = 150f;

        [SerializeField]
        private float _deadZone = 50f;

        [SerializeField, Tooltip("Cells sit this much above their sector's centre, the name goes under them")]
        private float _slotLift = 10f;

        [SerializeField]
        private Color _selectedFrame = new(0.85f, 0.72f, 0.45f);

        [SerializeField]
        private Color _idleFrame = new(0.6f, 0.57f, 0.5f);

        private readonly List<RectTransform> _slots = new();
        private readonly List<Image> _frames = new();
        private readonly List<Image> _bars = new();
        private readonly List<string> _names = new();
        private Vector2 _cursor;
        private int _selected = -1;
        private string _centerName;

        public void Open(string title, IReadOnlyList<(string name, Sprite icon, string glyph, Color color, string detail)> entries, string centerName = null)
        {
            Show();
            _titleText.text = title;
            _cursor = Vector2.zero;
            _cursorMark.anchoredPosition = _cursor;
            _centerName = centerName;
            _selected = centerName != null ? Center : -1;
            _names.Clear();

            // The polygon needs three sectors at least; the ones past the entries and the entries with no name stay empty.
            for (int i = 0; i < Mathf.Max(MinSectors, entries.Count); i++)
                _names.Add(i < entries.Count ? entries[i].name : null);

            _wheel.SetCount(_names.Count);

            while (_slots.Count < entries.Count)
            {
                RectTransform slot = Instantiate(_slotPrefab, _slotsRoot);
                _slots.Add(slot);
                _frames.Add(slot.Find("Frame").GetComponent<Image>());
                _bars.Add(slot.Find("Bar/Fill").GetComponent<Image>());
            }

            for (int i = 0; i < _slots.Count; i++)
            {
                bool isUsed = i < entries.Count && entries[i].name != null;
                _slots[i].gameObject.SetActive(isUsed);

                if (!isUsed)
                    continue;

                _slots[i].anchoredPosition = _wheel.SlotPosition(i) + new Vector2(0f, _slotLift);
                TMP_Text glyph = _slots[i].Find("Glyph").GetComponent<TMP_Text>();
                Image icon = _slots[i].Find("Icon").GetComponent<Image>();
                icon.enabled = entries[i].icon != null;
                icon.sprite = entries[i].icon;
                glyph.text = entries[i].icon != null ? string.Empty : entries[i].glyph;
                glyph.color = entries[i].color;
                _slots[i].Find("Name").GetComponent<TMP_Text>().text = entries[i].name;
                _slots[i].Find("Info").GetComponent<TMP_Text>().text = entries[i].detail ?? string.Empty;
                SetFill(i, -1f);
            }

            Highlight();
        }

        /// Bar on the cell's bottom edge: how full its charges are, a resting spell filling toward the next one; a negative fill hides it.
        public void SetFill(int index, float fill)
        {
            Transform bar = _bars[index].transform.parent;
            bar.gameObject.SetActive(fill >= 0f);
            _bars[index].fillAmount = fill;
        }

        public void Move(Vector2 delta)
        {
            _cursor += delta;

            if (_cursor.magnitude > _radius)
                _cursor = _cursor.normalized * _radius;

            _cursorMark.anchoredPosition = _cursor;

            if (_names.Count == 0)
                return;

            if (_cursor.magnitude < _deadZone)
            {
                if (_centerName != null)
                {
                    _selected = Center;
                    Highlight();
                }

                return;
            }

            float angle = Mathf.Atan2(_cursor.x, _cursor.y);

            if (angle < 0f)
                angle += Mathf.PI * 2f;

            float sector = Mathf.PI * 2f / _names.Count;
            int hovered = Mathf.RoundToInt(angle / sector) % _names.Count;

            // An empty sector selects nothing: what was chosen stays.
            if (_names[hovered] == null)
                return;

            _selected = hovered;
            Highlight();
        }

        private void Highlight()
        {
            for (int i = 0; i < _frames.Count; i++)
                _frames[i].color = i == _selected ? _selectedFrame : _idleFrame;

            _wheel.Select(_selected == Center ? WheelGraphic.Hub : _selected);
            _centerText.text = _selected >= 0 && _selected < _names.Count ? _names[_selected] : _centerName ?? "Move to choose";
        }
    }
}
