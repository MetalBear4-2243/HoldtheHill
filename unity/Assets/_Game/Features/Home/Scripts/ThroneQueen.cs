using HoldTheHill.Features.Kingdoms;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.Home
{
    /// <summary>
    /// The chosen kingdom's queen (her 96 px idle) sitting on the Queen's Chamber throne, drawn at the
    /// painting's own pixel scale. Hidden while no kingdom is chosen; follows a new choice at once. Plays on
    /// unscaled time and never takes a click (the throne under her does).
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class ThroneQueen : MonoBehaviour
    {
        [SerializeField] private KingdomRoster _roster;

        private Image _image;
        private QueenClip _clip;
        private int _frame;
        private float _timer;

        /// <summary>The kingdom whose queen shows, or null when none does.</summary>
        public string ShownKingdom { get; private set; }

        private void Awake()
        {
            _image = GetComponent<Image>();
            _image.raycastTarget = false;
            _image.preserveAspect = true;
        }

        private void OnEnable()
        {
            ColonyGrowth.KingdomChosen += HandleChosen;
            Refresh();
        }

        private void OnDisable()
        {
            ColonyGrowth.KingdomChosen -= HandleChosen;
        }

        private void HandleChosen(string id) => Refresh();

        public void Refresh()
        {
            KingdomData kingdom = ColonyGrowth.HasChosen && _roster != null ? _roster.Find(ColonyGrowth.Chosen) : null;
            _clip = kingdom != null && kingdom.QueenIdle != null && kingdom.QueenIdle.HasFrames ? kingdom.QueenIdle : null;
            ShownKingdom = _clip != null ? kingdom.Id : null;
            _frame = 0;
            _timer = 0f;
            _image.enabled = _clip != null;
            if (_clip != null) _image.sprite = _clip.Frame(0);
        }

        private void Update()
        {
            if (_clip == null || _clip.Count < 2) return;
            _timer += Time.unscaledDeltaTime;
            float hold = _clip.Seconds(_frame);
            if (_timer < hold) return;
            _timer -= hold;
            _frame = (_frame + 1) % _clip.Count;
            _image.sprite = _clip.Frame(_frame);
        }

#if UNITY_EDITOR
        public void SetRosterForBuilder(KingdomRoster roster) => _roster = roster;
#endif
    }
}
