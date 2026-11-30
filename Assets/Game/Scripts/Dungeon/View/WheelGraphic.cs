using UnityEngine;
using UnityEngine.UI;

namespace Game.Scripts.Dungeon
{
    /// Polygon spell wheel: n equal trapezoid sectors around an n-gon hub, sector i centred at 90° - i·360°/n (clockwise from the top).
    /// No outer frame: fill and stroke fade from the centre to transparent at the rim; strokes run along the sides and the inner edge.
    /// The selected sector (or the hub, index -2) lights up whole.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WheelGraphic : MaskableGraphic
    {
        public const int Hub = -2;

        [SerializeField]
        private float _outer = 250f;

        [SerializeField]
        private float _inner = 96f;

        [SerializeField]
        private int _count = 5;

        [SerializeField]
        private float _gap = 12f;

        [SerializeField]
        private Color _fill = new(0.08f, 0.07f, 0.06f, 0.85f);

        [SerializeField]
        private Color _stroke = new(0.6f, 0.57f, 0.5f, 1f);

        [SerializeField]
        private Color _onFill = new(0.85f, 0.66f, 0.3f, 0.32f);

        [SerializeField]
        private Color _onStroke = new(0.85f, 0.72f, 0.45f, 1f);

        [SerializeField]
        private Color _glow = new(1f, 0.8f, 0.4f, 0.85f);

        [SerializeField]
        private Color _hubFill = new(0.08f, 0.07f, 0.06f, 0.95f);

        [SerializeField]
        private float _glowWidth = 10f;

        private Color[] _strokes = System.Array.Empty<Color>();
        private int _selected = -1;

        /// Centre of a slot: 62 % of the way from the inner to the outer edge, along the sector's middle.
        public static Vector2 SlotPosition(float outer, float inner, int count, int index)
        {
            float step = Mathf.PI * 2f / count;
            float distance = (inner + (outer - inner) * 0.62f) * Mathf.Cos(step * 0.5f);
            float angle = Mathf.PI * 0.5f - index * step;

            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
        }

        public Vector2 SlotPosition(int index)
        {
            return SlotPosition(_outer, _inner, _count, index);
        }

        public void SetCount(int count)
        {
            if (_count == count)
                return;

            _count = count;
            SetVerticesDirty();
        }

        public void Select(int index)
        {
            if (_selected == index)
                return;

            _selected = index;
            SetVerticesDirty();
        }

        /// Stroke of one sector (a filled slot takes its frame colour); clear = the default stroke.
        public void SetStroke(int index, Color stroke)
        {
            if (_strokes.Length < _count)
                System.Array.Resize(ref _strokes, _count);

            _strokes[index] = stroke;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            if (_count < 3)
                return;

            float step = Mathf.PI * 2f / _count;

            for (int i = 0; i < _count; i++)
            {
                float middle = Mathf.PI * 0.5f - i * step;
                float a1 = middle + step * 0.5f;
                float a2 = middle - step * 0.5f;
                Vector2[] quad =
                {
                    Corner(_outer, a1, a1 - Mathf.PI * 0.5f), Corner(_inner, a1, a1 - Mathf.PI * 0.5f),
                    Corner(_inner, a2, a2 + Mathf.PI * 0.5f), Corner(_outer, a2, a2 + Mathf.PI * 0.5f)
                };
                bool isOn = i == _selected;
                Color stroke = isOn ? _onStroke : i < _strokes.Length && _strokes[i].a > 0f ? _strokes[i] : _stroke;

                if (isOn)
                    Glow(vh, quad, _glow, true);

                Polygon(vh, quad, isOn ? _onFill : _fill, 1.6f, true);
                Line(vh, quad, 3, stroke, isOn ? 3f : 2f, 1.2f, true);
            }

            Vector2[] hub = new Vector2[_count];
            float hubRadius = _inner - _gap / Mathf.Cos(step * 0.5f);

            for (int i = 0; i < _count; i++)
                hub[i] = Direction(Mathf.PI * 0.5f - (i - 0.5f) * step) * hubRadius;

            if (_selected == Hub)
                Glow(vh, hub, _glow, false);

            Polygon(vh, hub, _hubFill, 1f, false);
            Line(vh, hub, hub.Length, _selected == Hub ? _onStroke : _stroke, 2f, 1f, false);
        }

        private static Vector2 Direction(float angle)
        {
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        private Vector2 Corner(float distance, float angle, float shift)
        {
            return Direction(angle) * distance + Direction(shift) * (_gap * 0.5f);
        }

        /// Alpha of a point: full (alpha · boost, capped) inside the inner radius, fading to zero at the outer one.
        private Color Fade(Color tint, Vector2 point, float boost, bool isFaded)
        {
            float k = isFaded ? 1f - Mathf.Clamp01((point.magnitude - _inner) / (_outer - _inner)) : 1f;
            tint.a = Mathf.Min(1f, tint.a * boost) * k;

            return tint;
        }

        private void Polygon(VertexHelper vh, Vector2[] points, Color tint, float boost, bool isFaded)
        {
            int start = vh.currentVertCount;

            foreach (Vector2 point in points)
                vh.AddVert(point, Fade(tint, point, boost, isFaded), Vector2.zero);

            for (int i = 1; i < points.Length - 1; i++)
                vh.AddTriangle(start, start + i, start + i + 1);
        }

        /// Open polyline through the first segments + 1 points (closed when it covers every point).
        private void Line(VertexHelper vh, Vector2[] points, int segments, Color tint, float width, float boost, bool isFaded)
        {
            for (int i = 0; i < segments; i++)
            {
                Vector2 a = points[i];
                Vector2 b = points[(i + 1) % points.Length];
                Vector2 along = (b - a).normalized * (width * 0.5f);
                Vector2 normal = new Vector2(-along.y, along.x);
                a -= along;
                b += along;
                int start = vh.currentVertCount;
                vh.AddVert(a - normal, Fade(tint, a, boost, isFaded), Vector2.zero);
                vh.AddVert(a + normal, Fade(tint, a, boost, isFaded), Vector2.zero);
                vh.AddVert(b + normal, Fade(tint, b, boost, isFaded), Vector2.zero);
                vh.AddVert(b - normal, Fade(tint, b, boost, isFaded), Vector2.zero);
                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start, start + 2, start + 3);
            }
        }

        /// Soft band outside a convex polygon, bevelled at the corners.
        private void Glow(VertexHelper vh, Vector2[] points, Color tint, bool isFaded)
        {
            Vector2 center = Vector2.zero;

            foreach (Vector2 point in points)
                center += point / points.Length;

            for (int i = 0; i < points.Length; i++)
            {
                Vector2 a = points[i];
                Vector2 b = points[(i + 1) % points.Length];
                Vector2 c = points[(i + 2) % points.Length];
                Vector2 normal = Outward(a, b, center);
                Vector2 nextNormal = Outward(b, c, center);
                Color edgeA = Fade(tint, a, 1f, isFaded);
                Color edgeB = Fade(tint, b, 1f, isFaded);
                Color clearA = edgeA;
                Color clearB = edgeB;
                clearA.a = clearB.a = 0f;
                int start = vh.currentVertCount;
                vh.AddVert(a, edgeA, Vector2.zero);
                vh.AddVert(b, edgeB, Vector2.zero);
                vh.AddVert(b + normal * _glowWidth, clearB, Vector2.zero);
                vh.AddVert(a + normal * _glowWidth, clearA, Vector2.zero);
                vh.AddVert(b + nextNormal * _glowWidth, clearB, Vector2.zero);
                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start, start + 2, start + 3);
                vh.AddTriangle(start + 1, start + 4, start + 2);
            }
        }

        private static Vector2 Outward(Vector2 a, Vector2 b, Vector2 center)
        {
            Vector2 direction = (b - a).normalized;
            Vector2 normal = new Vector2(direction.y, -direction.x);

            return Vector2.Dot(normal, (a + b) * 0.5f - center) < 0f ? -normal : normal;
        }
    }
}
