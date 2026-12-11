using System.Collections.Generic;
using HoldTheHill.Features.Kingdoms;
using UnityEngine;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The lower rows of the kingdom page: one small locked tile per kingdom of <see cref="LockedKingdoms"/>,
    /// cloned at run time from one template child and laid out in rows. It owns the one description box:
    /// the box shows for the tile the pointer is over or that has focus, and hides when neither is on a tile.
    /// Nothing here can be bought or chosen.
    /// </summary>
    public class LockedKingdomShelf : MonoBehaviour
    {
        [SerializeField] private LockedKingdoms _data;

        [Tooltip("An inactive tile under this object; one copy is made per locked kingdom.")]
        [SerializeField] private LockedKingdomTile _template;

        [SerializeField] private KingdomHoverBox _box;

        [Header("Rows")]
        [SerializeField] private int _columns = 8;
        [SerializeField] private Vector2 _step = new Vector2(140f, 140f);

        private readonly List<LockedKingdomTile> _tiles = new List<LockedKingdomTile>();
        private LockedKingdomTile _lit;

        public IReadOnlyList<LockedKingdomTile> Tiles => _tiles;

        public KingdomHoverBox Box => _box;

        public LockedKingdoms Data => _data;

        /// <summary>How many times a tile said no since the shelf was built (click or Submit).</summary>
        public int Refusals { get; private set; }

        private void OnEnable()
        {
            Build();
            if (_box != null) _box.Hide();
        }

        private void OnDisable()
        {
            _lit = null;
            if (_box != null) _box.Hide();
        }

        /// <summary>Makes the tiles once. Safe to call again.</summary>
        public void Build()
        {
            if (_tiles.Count > 0 || _data == null || _template == null) return;

            _template.gameObject.SetActive(false);
            Vector2 origin = ((RectTransform)_template.transform).anchoredPosition; // the top row's centre
            int count = _data.Kingdoms.Count;
            for (int i = 0; i < count; i++)
            {
                LockedKingdom kingdom = _data.Kingdoms[i];
                LockedKingdomTile tile = Instantiate(_template, _template.transform.parent);
                tile.name = "Locked " + kingdom.Id;
                ((RectTransform)tile.transform).anchoredPosition = origin + SlotAt(i, count, _columns, _step);
                tile.gameObject.SetActive(true);
                tile.Show(kingdom);
                tile.Focused += HandleFocused;
                tile.Blurred += HandleBlurred;
                tile.Refused += HandleRefused;
                _tiles.Add(tile);
            }
        }

        /// <summary>
        /// Where tile <paramref name="index"/> of <paramref name="count"/> sits: rows of <paramref name="columns"/>
        /// from the top, each row centred on x = 0 (a short last row is centred too).
        /// </summary>
        public static Vector2 SlotAt(int index, int count, int columns, Vector2 step)
        {
            columns = Mathf.Max(1, columns);
            int row = index / columns;
            int inRow = Mathf.Min(columns, count - row * columns);
            int col = index % columns;
            return new Vector2((col - (inRow - 1) / 2f) * step.x, -row * step.y);
        }

        private void HandleFocused(LockedKingdomTile tile)
        {
            _lit = tile;
            if (_box != null) _box.Show(tile.Kingdom, _data.PriceLabel, _data.ComingSoon, (RectTransform)tile.transform);
        }

        private void HandleBlurred(LockedKingdomTile tile)
        {
            if (_lit != tile) return;
            _lit = null;

            // Another tile may still be lit (the pointer rests on one while focus left another).
            foreach (LockedKingdomTile other in _tiles)
            {
                if (other.IsLit)
                {
                    HandleFocused(other);
                    return;
                }
            }

            if (_box != null) _box.Hide();
        }

        private void HandleRefused(LockedKingdomTile tile) => Refusals++;

#if UNITY_EDITOR
        public void SetForAuthoring(LockedKingdoms data, LockedKingdomTile template, KingdomHoverBox box)
        {
            _data = data;
            _template = template;
            _box = box;
        }
#endif
    }
}
