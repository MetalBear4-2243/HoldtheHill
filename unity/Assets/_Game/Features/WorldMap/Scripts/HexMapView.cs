using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>Spawns one hex prefab per layout entry and centres the board on this transform.</summary>
    public class HexMapView : MonoBehaviour
    {
        [SerializeField] HexTile _hexPrefab;
        [SerializeField] float _hexSize = 0.5f;

        readonly List<HexTile> _tiles = new List<HexTile>();

        public IReadOnlyList<HexTile> Tiles => _tiles;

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
                _tiles.Add(tile);
            }
        }

        void Clear()
        {
            foreach (HexTile t in _tiles)
                if (t != null) Destroy(t.gameObject);
            _tiles.Clear();
        }
    }
}
