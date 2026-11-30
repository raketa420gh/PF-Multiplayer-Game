using UnityEngine;
using UnityEngine.UI;

namespace Game.Scripts.Dungeon
{
    /// Progress ring as an outline: a faint full track and the arc clockwise from 12 o'clock, both inside the rect.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ArcGraphic : MaskableGraphic
    {
        public float Fill => _fill;

        [SerializeField]
        private float _thickness = 4f;

        [SerializeField]
        private float _trackAlpha = 0.22f;

        [SerializeField, Range(0f, 1f)]
        private float _fill;

        [SerializeField]
        private int _segments = 64;

        public void SetFill(float fill)
        {
            fill = Mathf.Clamp01(fill);

            if (Mathf.Approximately(_fill, fill))
                return;

            _fill = fill;
            SetVerticesDirty();
        }

        public void Setup(float thickness, float fill)
        {
            _thickness = thickness;
            _fill = fill;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float outer = Mathf.Min(rect.width, rect.height) * 0.5f;
            Color track = color;
            track.a *= _trackAlpha;
            Arc(vh, rect.center, outer - _thickness, outer, 1f, track);
            Arc(vh, rect.center, outer - _thickness, outer, _fill, color);
        }

        private void Arc(VertexHelper vh, Vector2 center, float inner, float outer, float fill, Color32 tint)
        {
            int count = Mathf.CeilToInt(_segments * fill);

            if (count == 0)
                return;

            int start = vh.currentVertCount;

            for (int i = 0; i <= count; i++)
            {
                float angle = Mathf.PI * 0.5f - Mathf.Min(i / (float)_segments, fill) * Mathf.PI * 2f;
                Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
                vh.AddVert(center + direction * inner, tint, Vector2.zero);
                vh.AddVert(center + direction * outer, tint, Vector2.zero);
            }

            for (int i = 0; i < count; i++)
            {
                int a = start + i * 2;
                vh.AddTriangle(a, a + 1, a + 3);
                vh.AddTriangle(a, a + 3, a + 2);
            }
        }
    }
}
