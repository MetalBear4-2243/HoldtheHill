using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// Spawns one hex prefab per layout entry and centres the board on this transform, and owns the
    /// moon threads: one per kingdom tile, from the tile to the Moon hex. A cut thread is always a
    /// short faint stub. A whole thread is drawn only for the selected kingdom tile, or all of them
    /// while the Moon hex is selected, so the board is not scratched over with a line from every kingdom tile.
    /// </summary>
    public class HexMapView : MonoBehaviour
    {
        [SerializeField] HexTile _hexPrefab;
        [SerializeField] float _hexSize = 0.5f;

        [Header("Moon threads")]
        [Tooltip("Old art slot: a small square sprite stretched along each thread. Used only when there are no strand frames.")]
        [SerializeField] Sprite _threadSprite;
        [Tooltip("The strand, tiled along the thread: the frames of a whole thread, played in a loop.")]
        [SerializeField] Sprite[] _strandFrames = new Sprite[0];
        [Tooltip("The strand of a cut thread (dull dashes).")]
        [SerializeField] Sprite _strandCut;
        [SerializeField] Sprite _capKnot;
        [SerializeField] Sprite _capMoon;
        [SerializeField] Sprite _capCut;
        [SerializeField, Min(1f)] float _strandFramesPerSecond = 7.1f;
        [SerializeField] Color _threadColour = Color.white;
        [SerializeField] Color _cutThreadColour = new Color(1f, 1f, 1f, 0.6f);
        [SerializeField, Min(0.005f)] float _threadWidth = 0.0625f;
        [SerializeField, Min(0.05f)] float _cutStubLength = 0.3f;
        [Tooltip("Where a thread leaves its tile, from the tile's centre (the collar above the emblem).")]
        [SerializeField] Vector2 _threadStartOffset = new Vector2(0f, 0.3f);
        [SerializeField] int _threadSortingOrder = 75;

        sealed class Thread
        {
            public SpriteRenderer Strand;
            public SpriteRenderer Near;
            public SpriteRenderer Far;
            public Vector2 Start;
            public bool Whole;
        }

        readonly List<HexTile> _tiles = new List<HexTile>();
        readonly Dictionary<string, Thread> _threadParts = new Dictionary<string, Thread>();
        readonly Dictionary<string, SpriteRenderer> _threads = new Dictionary<string, SpriteRenderer>();
        Vector2 _moon;
        bool _hasMoon;
        Vector2 _boardSize;
        int _strandFrame = -1;

        public IReadOnlyList<HexTile> Tiles => _tiles;

        /// <summary>The strand renderers by kingdom id. For tests and the art wiring.</summary>
        public IReadOnlyDictionary<string, SpriteRenderer> Threads => _threads;

        /// <summary>Width and height of the built board in world units (hex edges included).</summary>
        public Vector2 BoardSize => _boardSize;

        /// <summary>Board position of a hex, relative to the view. r grows downward on screen.</summary>
        public static Vector2 BoardPosition(HexCoord c, float size)
        {
            Vector2 w = HexGrid.ToWorld(c, size);
            return new Vector2(w.x, -w.y);
        }

        /// <summary>The size of a layout's board in world units, without building it.</summary>
        public static Vector2 SizeOf(MapLayout layout, float hexSize)
        {
            if (layout == null || layout.Hexes.Count == 0) return Vector2.zero;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            foreach (HexEntry e in layout.Hexes)
            {
                Vector2 p = BoardPosition(e.Coord, hexSize);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }

            // A pointy-top hex is sqrt(3) x size wide and 2 x size tall.
            return max - min + new Vector2(1.7320508f * hexSize, 2f * hexSize);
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
            _boardSize = SizeOf(layout, _hexSize);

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
                if (!e.IsKingdomTile || _threadParts.ContainsKey(e.KingdomId)) continue;
                var go = new GameObject("Thread " + e.KingdomId);
                go.transform.SetParent(transform, false);
                var thread = new Thread
                {
                    Strand = go.AddComponent<SpriteRenderer>(),
                    Near = Cap(go.transform, "Near Cap"),
                    Far = Cap(go.transform, "Far Cap"),
                    Start = BoardPosition(e.Coord, _hexSize) - centre + _threadStartOffset,
                };
                thread.Strand.sortingOrder = _threadSortingOrder;
                thread.Strand.enabled = false;
                _threadParts[e.KingdomId] = thread;
                _threads[e.KingdomId] = thread.Strand;
            }
        }

        SpriteRenderer Cap(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var cap = go.AddComponent<SpriteRenderer>();
            cap.sortingOrder = _threadSortingOrder + 1;
            cap.enabled = false;
            return cap;
        }

        /// <summary>The tile of a hex, or null.</summary>
        public HexTile TileAt(HexCoord c)
        {
            foreach (HexTile t in _tiles)
                if (t.Entry != null && t.Entry.Coord == c) return t;
            return null;
        }

        /// <summary>
        /// Draws the threads. <paramref name="severed"/> answers for a kingdom id: a cut thread is a
        /// faint stub. A whole thread shows when it is <paramref name="selected"/>'s, or when
        /// <paramref name="showAll"/> is set (the Moon hex is selected).
        /// </summary>
        public void ShowThreads(System.Func<string, bool> severed, string selected = null, bool showAll = false)
        {
            if (!_hasMoon) return;
            bool strandArt = _strandFrames != null && _strandFrames.Length > 0 && _strandFrames[0] != null;
            foreach (KeyValuePair<string, Thread> pair in _threadParts)
            {
                Thread thread = pair.Value;
                SpriteRenderer line = thread.Strand;
                if (line == null) continue;
                bool cut = severed != null && severed(pair.Key);
                bool shown = cut || showAll || (selected != null && selected == pair.Key);
                Vector2 from = thread.Start;
                Vector2 along = _moon - from;
                float length = along.magnitude;
                if (cut) length = Mathf.Min(length, _cutStubLength);
                Vector2 direction = along.sqrMagnitude > 0f ? along.normalized : Vector2.right;
                Quaternion turn = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);

                Sprite sprite = strandArt ? (cut && _strandCut != null ? _strandCut : _strandFrames[0]) : _threadSprite;
                line.sprite = sprite;
                line.enabled = shown && sprite != null && length > 0f;
                // With the Moon selected every thread shows, at half strength, so the board stays readable.
                Color whole = _threadColour;
                if (showAll && selected != pair.Key) whole.a *= 0.5f;
                line.color = cut ? _cutThreadColour : whole;
                line.transform.localPosition = from + direction * (length * 0.5f);
                line.transform.localRotation = turn;
                thread.Whole = line.enabled && !cut && strandArt;

                if (strandArt)
                {
                    line.drawMode = SpriteDrawMode.Tiled;
                    line.tileMode = SpriteTileMode.Continuous;
                    line.size = new Vector2(length, _threadWidth);
                    line.transform.localScale = Vector3.one;
                }
                else
                {
                    Vector2 size = sprite != null ? (Vector2)sprite.bounds.size : Vector2.one;
                    line.drawMode = SpriteDrawMode.Simple;
                    line.transform.localScale = new Vector3(length / Mathf.Max(0.0001f, size.x), _threadWidth / Mathf.Max(0.0001f, size.y), 1f);
                }

                // The caps are drawn with the strand entering from their left: the near one is turned round.
                ShowCap(transform, thread.Near, line.enabled && !cut ? _capKnot : null, from, turn * Quaternion.Euler(0f, 0f, 180f), line.color);
                ShowCap(transform, thread.Far, line.enabled ? (cut ? _capCut : _capMoon) : null, from + direction * length, turn, line.color);
            }
        }

        static void ShowCap(Transform board, SpriteRenderer cap, Sprite sprite, Vector2 at, Quaternion turn, Color colour)
        {
            if (cap == null) return;
            cap.sprite = sprite;
            cap.enabled = sprite != null;
            cap.color = colour;
            // A cap hangs under its strand, which is itself moved and turned: place it in the board's space.
            cap.transform.position = board.TransformPoint(at);
            cap.transform.rotation = board.rotation * turn;
        }

        // A whole thread shimmers: its strand frames loop on unscaled time (the map has no game clock).
        void Update()
        {
            if (_strandFrames == null || _strandFrames.Length < 2) return;
            int frame = (int)(Time.unscaledTime * _strandFramesPerSecond) % _strandFrames.Length;
            if (frame == _strandFrame) return;
            _strandFrame = frame;
            Sprite sprite = _strandFrames[frame];
            if (sprite == null) return;
            foreach (Thread thread in _threadParts.Values)
            {
                if (thread.Whole && thread.Strand != null) thread.Strand.sprite = sprite;
            }
        }

        void Clear()
        {
            foreach (HexTile t in _tiles)
                if (t != null) Destroy(t.gameObject);
            _tiles.Clear();
            foreach (Thread thread in _threadParts.Values)
                if (thread.Strand != null) Destroy(thread.Strand.gameObject);
            _threadParts.Clear();
            _threads.Clear();
        }
    }
}
