using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Scripts.Dungeon
{
    /// Item tooltip drawn as plates: header tinted by rarity, stats, random modifiers, notes, framed description, price.
    /// The card is a vertical layout that fits its height to the shown plates.
    public sealed class ItemCardView : DisplayableView
    {
        public RectTransform Rect => (RectTransform)transform;

        [SerializeField]
        private Image _headerBack;

        [SerializeField]
        private Image _headerLine;

        [SerializeField]
        private TMP_Text _header;

        [SerializeField]
        private TMP_Text _stats;

        [SerializeField]
        private TMP_Text _affixes;

        [SerializeField]
        private TMP_Text _notes;

        [SerializeField]
        private TMP_Text _description;

        [SerializeField]
        private TMP_Text _footer;

        public void Bind(in ItemCard card)
        {
            Color tint = card.Rarity;
            tint.a = 0.12f;
            _headerBack.color = tint;
            _headerLine.color = card.Rarity;
            Set(_header, card.Header);
            Set(_stats, card.Stats);
            Set(_affixes, card.Affixes);
            Set(_notes, card.Notes);
            Set(_description, card.Description);
            Set(_footer, card.Footer);
            LayoutRebuilder.ForceRebuildLayoutImmediate(Rect);
        }

        /// Every text sits on its own plate (its parent): an empty section hides the plate.
        private static void Set(TMP_Text text, string value)
        {
            bool isShown = !string.IsNullOrEmpty(value);
            text.transform.parent.gameObject.SetActive(isShown);

            if (isShown)
                text.text = value;
        }
    }
}
