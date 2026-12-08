using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Scripts.Dungeon
{
    /// Fog of war over the floor maps, Dark and Darker style: a floor is hidden until the local player has walked near it.
    /// The fog is the player's own (not shared with the party) and lasts as long as the layout of the floor.
    public sealed class MapFogView : MonoBehaviour
    {
        [SerializeField]
        private DungeonContext _context;

        [SerializeField, Tooltip("Fog layers of the maps, each spanning a whole floor: they get the fog and are switched on")]
        private RawImage[] _layers;

        [SerializeField]
        private float[] _floorSizes;

        [SerializeField, Tooltip("Metres around the player that clear, the last of them fading out")]
        private float _radius = 12f;

        [SerializeField]
        private float _softness = 4f;

        [SerializeField]
        private int _pixels = 256;

        private Texture2D _texture;
        private Color32[] _fog;
        private Vector3 _revealed;
        private int _floor = -1;
        private int _layout = -1;

        private void Awake()
        {
            _texture = new Texture2D(_pixels, _pixels, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "MapFog" };
            _fog = new Color32[_pixels * _pixels];
            Cover();

            foreach (RawImage layer in _layers)
            {
                layer.texture = _texture;
                layer.enabled = true;
            }
        }

        private void OnEnable()
        {
            _context.OnMapRevealed += OnMapRevealed;
        }

        private void OnDisable()
        {
            _context.OnMapRevealed -= OnMapRevealed;
        }

        private void Update()
        {
            AdventurerComponent adventurer = _context.LocalAdventurer;

            if (adventurer == null || adventurer.Object == null || !adventurer.Object.IsValid)
                return;

            int floor = Mathf.Clamp(adventurer.Floor - 1, 0, _floorSizes.Length - 1);
            CatacombGenerator catacombs = _context.Catacombs;
            int layout = catacombs != null && catacombs.Floor == floor + 1 ? catacombs.Version : 0;
            Vector3 position = adventurer.transform.position;

            if (floor != _floor || layout != _layout)
            {
                _floor = floor;
                _layout = layout;
                Cover();
            }
            else if ((position - _revealed).sqrMagnitude < 0.25f)
            {
                return;
            }

            _revealed = position;

            if (Reveal(position, _floorSizes[floor]))
                Upload();
        }

        private void OnDestroy()
        {
            Destroy(_texture);
        }

        private void Cover()
        {
            System.Array.Fill(_fog, new Color32(255, 255, 255, 255));
            Upload();
        }

        /// The border pixels never clear: past the edge of the floor the clamped fog stays whole. True when some fog has gone.
        private bool Reveal(Vector3 position, float size)
        {
            float scale = _pixels / size;
            Vector2 center = new Vector2(position.x + size * 0.5f, position.z + size * 0.5f) * scale;
            float radius = _radius * scale;
            float clear = radius - _softness * scale;
            int reach = Mathf.CeilToInt(radius);
            int x0 = Mathf.Max(1, Mathf.FloorToInt(center.x) - reach);
            int x1 = Mathf.Min(_pixels - 2, Mathf.FloorToInt(center.x) + reach);
            int y0 = Mathf.Max(1, Mathf.FloorToInt(center.y) - reach);
            int y1 = Mathf.Min(_pixels - 2, Mathf.FloorToInt(center.y) + reach);
            bool isChanged = false;

            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    byte fog = (byte)Mathf.SmoothStep(0f, 255f, Mathf.InverseLerp(clear, radius, distance));
                    int index = y * _pixels + x;

                    if (fog >= _fog[index].a)
                        continue;

                    _fog[index].a = fog;
                    isChanged = true;
                }
            }

            return isChanged;
        }

        private void Upload()
        {
            _texture.SetPixels32(_fog);
            _texture.Apply(false);
        }

        /// A taken map: the floor clears around what it showed as if the local player had walked there too.
        private void OnMapRevealed(IReadOnlyList<Vector3> points)
        {
            if (_floor < 0)
                return;

            bool isChanged = false;

            foreach (Vector3 point in points)
                isChanged |= Reveal(point, _floorSizes[_floor]);

            if (isChanged)
                Upload();
        }
    }
}
