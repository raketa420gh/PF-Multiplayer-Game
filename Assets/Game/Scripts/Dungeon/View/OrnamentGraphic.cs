using UnityEngine;
using UnityEngine.UI;

namespace Game.Scripts.Dungeon
{
    /// Ornamental rule over / under a title: a line fading out to both ends, two ticks, a thin inner line and a diamond in the middle.
    /// Flipped = ticks and the inner line point up (the rule under the title).
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class OrnamentGraphic : MaskableGraphic
    {
        [SerializeField]
        private bool _isFlipped;

        [SerializeField]
        private Color _core = new(0.06f, 0.05f, 0.04f, 1f);

        public void Setup(bool isFlipped)
        {
            _isFlipped = isFlipped;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            Vector2 c = rect.center;
            float half = rect.width * 0.5f;
            float k = _isFlipped ? 1f : -1f;
            Color clear = color;
            clear.a = 0f;
            Color dim = color;
            dim.a *= 0.7f;

            // Main line: transparent → full → transparent.
            Quad(vh, c + new Vector2(-half, -1f), c + new Vector2(0f, 1f), clear, color);
            Quad(vh, c + new Vector2(0f, -1f), c + new Vector2(half, 1f), color, clear);
            Color tick = Color.Lerp(clear, color, 1f - 120f / half);
            Quad(vh, c + new Vector2(-121f, Mathf.Min(0f, 8f * k)), c + new Vector2(-119f, Mathf.Max(0f, 8f * k)), tick, tick);
            Quad(vh, c + new Vector2(119f, Mathf.Min(0f, 8f * k)), c + new Vector2(121f, Mathf.Max(0f, 8f * k)), tick, tick);
            Quad(vh, c + new Vector2(-60f, 6f * k - 0.5f), c + new Vector2(60f, 6f * k + 0.5f), dim, dim);
            Diamond(vh, c, 11f, color);
            Diamond(vh, c, 8f, _core);
            Diamond(vh, c, 4f, color);
        }

        /// Axis-aligned quad, left colour on the left edge, right colour on the right.
        private static void Quad(VertexHelper vh, Vector2 min, Vector2 max, Color left, Color right)
        {
            int start = vh.currentVertCount;
            vh.AddVert(new Vector2(min.x, min.y), left, Vector2.zero);
            vh.AddVert(new Vector2(min.x, max.y), left, Vector2.zero);
            vh.AddVert(new Vector2(max.x, max.y), right, Vector2.zero);
            vh.AddVert(new Vector2(max.x, min.y), right, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }

        private static void Diamond(VertexHelper vh, Vector2 center, float radius, Color tint)
        {
            int start = vh.currentVertCount;
            vh.AddVert(center + new Vector2(0f, radius), tint, Vector2.zero);
            vh.AddVert(center + new Vector2(radius, 0f), tint, Vector2.zero);
            vh.AddVert(center + new Vector2(0f, -radius), tint, Vector2.zero);
            vh.AddVert(center + new Vector2(-radius, 0f), tint, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
