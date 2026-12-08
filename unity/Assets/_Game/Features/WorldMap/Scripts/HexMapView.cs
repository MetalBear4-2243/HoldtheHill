using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// Spawns one hex prefab per layout entry and centres the board on this transform, then draws a
    /// moon thread from every kingdom tile to the Moon hex (a whole silver line while the kingdom is
    /// tied, a short frayed stub once its thread is cut).
    /// </summary>
    public class HexMapView : MonoBehaviour
    {
        [SerializeField] HexTile _hexPrefab;
        [SerializeField] float _hexSize = 0.5f;

        [Header("Moon threads")]
        [Tooltip("Art slot: a small square sprite stretched along each thread.")]
        [SerializeField] Sprite _threadSprite;
        [SerializeField] Color _threadColour = new Color(0.86f, 0.9f, 1f, 0.7f);
        [SerializeField] Color _cutThreadColour = new Color(0.86f, 0.9f, 1f, 0.45f);
        [SerializeField, Min(0.005f)] float _threadWidth = 0.03f;
        [SerializeField, Min(0.05f)] float _cutStubLength = 0.3f;
        [SerializeField] int _threadSortingOrder = 45;

        readonly List<HexTile> _tiles = new List<HexTile>();
        readonly Dictionary<string, SpriteRenderer> _threads = new Dictionary<string, SpriteRenderer>();
        readonly Dictionary<string, Vector2> _threadStarts = new Dictionary<string, Vector2>();
        Vector2 _moon;
        bool _hasMoon;

        public IReadOnlyList<HexTile> Tiles => _tiles;

        /// <summary>The thread renderers by kingdom id. For tests and the art wiring.</summary>
        public IReadOnlyDictionary<string, SpriteRenderer> Threads => _threads;

        /// <summary>Board position of a hex, relative to the view. r grows downward on screen.</summary>
        public static Vector2 BoardPosition(HexCoord c, float size)
        {
            Vector2 w = HexGrid.ToWorld(c, size);
            return new Vector2(w.x, -w.y);
        }

        public void Build(MapLayout layout)
        {
            Clear();
            if (layout == null || _hexPrefab == null || layout.Hexes.Count == 0) return;

            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            foreach (HexEntry e in layout.Hexes)
            {
                Vector2 p = BoardPosition(e.Coord, _hexSize);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            Vector2 centre = (min + max) * 0.5f;

            foreach (HexEntry e in layout.Hexes)
            {
                HexTile tile = Instantiate(_hexPrefab, transform);
                tile.transform.localPosition = BoardPosition(e.Coord, _hexSize) - centre;
                tile.name = "Hex " + e.Coord;
                tile.Assign(e);
                _tiles.Add(tile);
            }

            HexEntry moon = layout.MoonHex();
            _hasMoon = moon != null;
            if (!_hasMoon) return;
            _moon = BoardPosition(moon.Coord, _hexSize) - centre;

            foreach (HexEntry e in layout.Hexes)
            {
                if (!e.IsKingdomTile || _threads.ContainsKey(e.KingdomId)) continue;
                var go = new GameObject("Thread " + e.KingdomId);
                go.transform.SetParent(transform, false);
                var line = go.AddComponent<SpriteRenderer>();
                line.sprite = _threadSprite;
                line.sortingOrder = _threadSortingOrder;
                _threads[e.KingdomId] = line;
                _threadStarts[e.KingdomId] = BoardPosition(e.Coord, _hexSize) - centre;
            }
        }

        /// <summary>The tile of a hex, or null.</summary>
        public HexTile TileAt(HexCoord c)
        {
            foreach (HexTile t in _tiles)
                if (t.Entry != null && t.Entry.Coord == c) return t;
            return null;
        }

        /// <summary>Draws each thread whole or cut. <paramref name="severed"/> answers for a kingdom id.</summary>
        public void ShowThreads(System.Func<string, bool> severed)
        {
            if (!_hasMoon) return;
            foreach (KeyValuePair<string, SpriteRenderer> pair in _threads)
            {
                SpriteRenderer line = pair.Value;
                if (line == null) continue;
                bool cut = severed != null && severed(pair.Key);
                Vector2 from = _threadStarts[pair.Key];
                Vector2 to = _moon;
                Vector2 along = to - from;
                float length = along.magnitude;
                if (cut) length = Mathf.Min(length, _cutStubLength);
                Vector2 direction = along.sqrMagnitude > 0f ? along.normalized : Vector2.right;

                line.enabled = line.sprite != null && length > 0f;
                line.color = cut ? _cutThreadColour : _threadColour;
                Vector2 size = line.sprite != null ? (Vector2)line.sprite.bounds.size : Vector2.one;
                line.transform.localPosition = from + direction * (length * 0.5f);
                line.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
                line.transform.localScale = new Vector3(length / Mathf.Max(0.0001f, size.x), _threadWidth / Mathf.Max(0.0001f, size.y), 1f);
            }
        }

        void Clear()
        {
            foreach (HexTile t in _tiles)
                if (t != null) Destroy(t.gameObject);
            _tiles.Clear();
            foreach (SpriteRenderer line in _threads.Values)
                if (line != null) Destroy(line.gameObject);
            _threads.Clear();
            _threadStarts.Clear();
        }
    }
}
