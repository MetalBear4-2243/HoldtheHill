using HoldTheHill.Features.Towers;
using UnityEngine;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// The kingdom's mound under a tower (the plain set's before a kingdom is chosen). When the placer
    /// builds the tower, the mound plays the kingdom building it while the tower is hidden and does
    /// nothing; then the tower appears on the finished mound and fights (Nilly 12-06). Towers placed any
    /// other way stand on a finished mound at once. Set up by Tools > Hold the Hill > Kingdoms > Build Tower Art.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Tower))]
    public class KingdomTowerMound : MonoBehaviour, ITowerBuildStage
    {
        [Tooltip("Every kingdom's data, to find the chosen kingdom's mound.")]
        [SerializeField] private KingdomRoster _roster;

        [Tooltip("The renderer that draws the mound, under the tower.")]
        [SerializeField] private SpriteRenderer _mound;

        [Tooltip("The tower's own renderer, hidden while the mound is built.")]
        [SerializeField] private SpriteRenderer _towerRenderer;

        private Tower _owner;
        private KingdomTowerArt _art;
        private bool _building;
        private int _frame;
        private float _clock;

        /// <summary>The mound's build time in the art in use; 0 with no mound.</summary>
        public float BuildSeconds => _art != null ? _art.MoundBuildSeconds : 0f;

        /// <summary>True while the build is playing.</summary>
        public bool IsBuilding => _building;

        private void Awake()
        {
            _owner = GetComponent<Tower>();
            if (_towerRenderer == null)
            {
                _towerRenderer = GetComponent<SpriteRenderer>();
            }
        }

        private void OnEnable()
        {
            _owner.BuildStarted += HandleBuildStarted;
            _owner.BuildFinished += HandleBuildFinished;
            ColonyGrowth.KingdomChosen += HandleKingdomChosen;
            _art = KingdomTowerLook.SetForChosen(_roster);
            _building = false;
            ShowTower(true);
            StartIdle();
        }

        private void OnDisable()
        {
            _owner.BuildStarted -= HandleBuildStarted;
            _owner.BuildFinished -= HandleBuildFinished;
            ColonyGrowth.KingdomChosen -= HandleKingdomChosen;
            ShowTower(true);
        }

        private void HandleKingdomChosen(string id)
        {
            _art = KingdomTowerLook.SetForChosen(_roster);
            if (!_building)
            {
                StartIdle();
            }
        }

        private void HandleBuildStarted(float seconds)
        {
            if (_art == null || _art.MoundBuild.Count == 0)
            {
                return;
            }

            _building = true;
            _frame = 0;
            _clock = 0f;
            ShowTower(false);
            Show(_art.MoundBuild[0]);
        }

        private void HandleBuildFinished()
        {
            _building = false;
            ShowTower(true);
            StartIdle();
        }

        private void StartIdle()
        {
            _frame = 0;
            _clock = 0f;
            if (_art != null && _art.MoundIdle.Count > 0)
            {
                Show(_art.MoundIdle[0]);
            }
            else
            {
                Show(null);
            }
        }

        private void Update()
        {
            if (_art == null || _mound == null)
            {
                return;
            }

            _clock += Time.deltaTime;
            if (_building)
            {
                // Holds the last build frame (the finished mound) until the tower says the build is over.
                while (_frame < _art.MoundBuild.Count - 1 && _clock >= _art.MoundBuildFrameSeconds(_frame))
                {
                    _clock -= _art.MoundBuildFrameSeconds(_frame);
                    _frame++;
                    Show(_art.MoundBuild[_frame]);
                }

                return;
            }

            int count = _art.MoundIdle.Count;
            if (count > 1 && _clock >= _art.MoundIdleFrameSeconds)
            {
                _clock -= _art.MoundIdleFrameSeconds;
                _frame = (_frame + 1) % count;
                Show(_art.MoundIdle[_frame]);
            }
        }

        private void Show(Sprite sprite)
        {
            if (_mound != null)
            {
                _mound.sprite = sprite;
            }
        }

        private void ShowTower(bool shown)
        {
            if (_towerRenderer != null)
            {
                _towerRenderer.enabled = shown;
            }
        }
    }
}
