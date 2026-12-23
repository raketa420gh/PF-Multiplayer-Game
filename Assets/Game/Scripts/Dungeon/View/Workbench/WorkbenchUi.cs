using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Scripts.Dungeon
{
    /// Building blocks of the workbench; the looks are in Workbench.uss.
    public static class WorkbenchUi
    {
        private const string OnClass = "wb-on";
        private const string HiddenClass = "wb-hidden";

        public static VisualElement Box(string className, VisualElement parent = null)
        {
            return Place(new VisualElement(), className, parent);
        }

        public static Label Text(string text, string className, VisualElement parent)
        {
            return Place(new Label(text) { pickingMode = PickingMode.Ignore }, className, parent);
        }

        public static Button Action(string text, string className, Action onClick, VisualElement parent)
        {
            return Place(new Button(onClick) { text = text, focusable = false }, className, parent);
        }

        public static ScrollView Scroll(string className, VisualElement parent)
        {
            return Place(new ScrollView(ScrollViewMode.Vertical) { focusable = false, horizontalScrollerVisibility = ScrollerVisibility.Hidden, mouseWheelScrollSize = 600f }, className, parent);
        }

        /// A square with the icon of an item or a perk and its name under it.
        public static Button Tile(Sprite icon, string glyph, string text, Action onClick, VisualElement parent)
        {
            Button tile = Action(string.Empty, "wb-tile", onClick, parent);
            VisualElement image = Box("wb-tile-icon", tile);
            image.pickingMode = PickingMode.Ignore;
            Text(string.Empty, "wb-tile-glyph", image);
            Text(string.Empty, "wb-tile-text", tile);
            SetTile(tile, icon, glyph, text);

            return tile;
        }

        public static void SetTile(Button tile, Sprite icon, string glyph, string text)
        {
            VisualElement image = tile.Q(className: "wb-tile-icon");
            image.style.backgroundImage = icon != null ? new StyleBackground(icon) : new StyleBackground(StyleKeyword.None);
            tile.Q<Label>(className: "wb-tile-glyph").text = icon != null ? string.Empty : glyph;
            tile.Q<Label>(className: "wb-tile-text").text = text;
        }

        public static void SetBorder(VisualElement element, StyleColor color)
        {
            element.style.borderTopColor = element.style.borderBottomColor = element.style.borderLeftColor = element.style.borderRightColor = color;
        }

        public static void SetOn(VisualElement element, bool isOn)
        {
            element.EnableInClassList(OnClass, isOn);
        }

        public static void SetShown(VisualElement element, bool isShown)
        {
            element.EnableInClassList(HiddenClass, !isShown);
        }

        /// With a dot in every language of the system, like the number fields.
        public static string Seconds(float value)
        {
            return value.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private static T Place<T>(T element, string className, VisualElement parent) where T : VisualElement
        {
            element.AddToClassList(className);
            parent?.Add(element);

            return element;
        }
    }
}
