using HoldTheHill.Features.Towers;
using HoldTheHill.Features.Tutorial;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// Shows the level's tutorial on the HUD: the Queen's line in a box at the top, and a pulsing ring
    /// over whatever the step points at (a shop card, a HUD button, a tower or a map point). Lives in
    /// the persistent UI scene and follows <see cref="TutorialRunner.Changed"/>, the way HUD pieces
    /// follow the run. With no runner, or between steps, both stay hidden.
    /// </summary>
    [DisallowMultipleComponent]
    public class TutorialHud : MonoBehaviour
    {
        [Header("Line")]
        [Tooltip("The box that holds the Queen's line; hidden between steps.")]
        [SerializeField] private GameObject _lineBox;

        [SerializeField] private TMP_Text _lineText;

        [Tooltip("A radial-filled ring on the line box that drains while a lesson counts down to move on by itself.")]
        [SerializeField] private Image _readTimer;

        [Header("Pointer")]
        [Tooltip("The ring that marks the target. Its parent must be a screen-space overlay canvas.")]
        [SerializeField] private RectTransform _pointer;

        [Tooltip("How faint the ring gets at the low point of its slow glimmer (1 = no change).")]
        [SerializeField, Range(0.3f, 1f)] private float _glimmerLow = 0.6f;

        private Graphic _pointerGraphic;

        [Header("Targets on the HUD")]
        [SerializeField] private RectTransform _nextWaveButton;
        [SerializeField] private RectTransform _honeydew;
        [SerializeField] private RectTransform _queenBar;
        [SerializeField] private RectTransform _upgradeButton;
        [SerializeField] private RectTransform _sellButton;
        [SerializeField] private RectTransform _burrowButton;

        [Tooltip("The tower card's target order buttons (their row, or the first of them).")]
        [SerializeField] private RectTransform _orderButton;

        [SerializeField] private RectTransform _powerUpSlot;

        [Tooltip("The HUD's root; a RailBlock step's object is looked up by name under it.")]
        [SerializeField] private Transform _hudRoot;

        [Tooltip("The shop's card container; the pointer finds the card for the step's tower under it.")]
        [SerializeField] private Transform _shopCards;

        private TutorialRunner _runner;
        private TutorialStep _blockStep;
        private RectTransform _block;

        private void Awake()
        {
            Show(null);
        }

        private void OnEnable()
        {
            TutorialRunner.Changed += HandleChanged;
            HandleChanged(TutorialRunner.Current);
        }

        private void OnDisable()
        {
            TutorialRunner.Changed -= HandleChanged;
            _runner = null;
            Show(null);
        }

        private void HandleChanged(TutorialRunner runner)
        {
            _runner = runner;
            Show(runner != null ? runner.CurrentStep : null);
        }

        private void Show(TutorialStep step)
        {
            bool showing = step != null && !string.IsNullOrEmpty(step.Line);
            if (_lineBox != null)
            {
                _lineBox.SetActive(showing);
            }

            if (_lineText != null)
            {
                _lineText.text = showing ? step.Line : string.Empty;
            }

            if (!showing && _pointer != null)
            {
                _pointer.gameObject.SetActive(false);
            }

            if (!showing && _readTimer != null)
            {
                _readTimer.gameObject.SetActive(false);
            }
        }

        // Unscaled: a held step stops game time but the ring keeps pulsing.
        private void LateUpdate()
        {
            if (_pointer == null)
            {
                return;
            }

            TutorialStep step = _runner != null && !_runner.RunPaused ? _runner.CurrentStep : null;
            if (_lineBox != null && _lineBox.activeSelf != (step != null && !string.IsNullOrEmpty(step.Line)))
            {
                _lineBox.SetActive(step != null && !string.IsNullOrEmpty(step.Line));
            }

            if (_readTimer != null)
            {
                float left = step != null ? _runner.ReadLeft : 0f;
                if (_readTimer.gameObject.activeSelf != left > 0f)
                {
                    _readTimer.gameObject.SetActive(left > 0f);
                }

                _readTimer.fillAmount = left;
            }

            Vector2 point = default;
            bool found = step != null && TryGetScreenPoint(step, out point);
            _pointer.gameObject.SetActive(found);
            if (!found)
            {
                return;
            }

            _pointer.position = point;
            // Play-test 1 (12-10): the ring grew and shrank 1.6 times a second, which read as flashing. It keeps
            // its size now and glimmers on the shared slow swell (still at full strength with Reduce Motion).
            _pointer.localScale = Vector3.one;
            if (_pointerGraphic == null)
            {
                _pointerGraphic = _pointer.GetComponent<Graphic>();
            }

            if (_pointerGraphic != null)
            {
                _pointerGraphic.canvasRenderer.SetAlpha(Mathf.Lerp(_glimmerLow, 1f, HoldTheHill.Core.Animation.Glimmer.Wave()));
            }
        }

        private bool TryGetScreenPoint(TutorialStep step, out Vector2 point)
        {
            switch (step.Target)
            {
                case TutorialTarget.ShopCard: return TryRect(FindCard(step.Tower), out point);
                case TutorialTarget.NextWaveButton: return TryRect(_nextWaveButton, out point);
                case TutorialTarget.Honeydew: return TryRect(_honeydew, out point);
                case TutorialTarget.QueenBar: return TryRect(_queenBar, out point);
                case TutorialTarget.MapPoint: return TryWorld(step.WorldPoint, out point);
                case TutorialTarget.UpgradeFlow: return TryFlow(_upgradeButton, out point);
                case TutorialTarget.SellFlow: return TryFlow(_sellButton, out point);
                case TutorialTarget.BurrowButton: return TryFlow(_burrowButton, out point);
                case TutorialTarget.TargetOrderButton: return TryFlow(_orderButton, out point, aiming: true);
                case TutorialTarget.PowerUpSlot: return TryRect(_powerUpSlot, out point);
                case TutorialTarget.RailBlock: return TryRect(FindBlock(step), out point);
                case TutorialTarget.Enemy: return TryTransform(Watched(step, TutorialTarget.Enemy), out point);
                case TutorialTarget.HazardSpot: return TryTransform(Watched(step, TutorialTarget.HazardSpot), out point);
                case TutorialTarget.PowerUpDrop: return TryTransform(Watched(step, TutorialTarget.PowerUpDrop), out point);
                default:
                    point = default;
                    return false;
            }
        }

        // Before a tower is picked, mark the newest tower; once one is, mark the card's button.
        private bool TryFlow(RectTransform button, out Vector2 point, bool aiming = false)
        {
            TowerPlacer placer = _runner.Placer;
            if (placer != null && placer.SelectedTower != null && TryRect(button, out point))
            {
                return true;
            }

            Tower tower = aiming ? _runner.AimingTower : _runner.NewestTower;
            if (tower != null)
            {
                return TryWorld(tower.transform.position, out point);
            }

            point = default;
            return false;
        }

        // The thing on the map a step marks, from the run's watch (null when it is not there now).
        private static Transform Watched(TutorialStep step, TutorialTarget target)
        {
            RunWatch watch = RunWatch.Current;
            if (watch == null)
            {
                return null;
            }

            switch (target)
            {
                case TutorialTarget.Enemy:
                    Features.Enemies.BasicEnemy enemy = watch.FirstEnemy(step.Key);
                    return enemy != null ? enemy.transform : null;
                case TutorialTarget.HazardSpot: return watch.Hazard(step.Key);
                default: return watch.FirstDrop();
            }
        }

        private bool TryTransform(Transform target, out Vector2 point)
        {
            if (target == null)
            {
                point = default;
                return false;
            }

            return TryWorld(target.position, out point);
        }

        // Looked up once per step: a walk over the HUD's objects by name.
        private RectTransform FindBlock(TutorialStep step)
        {
            if (_blockStep != step)
            {
                _blockStep = step;
                _block = null;
                if (_hudRoot != null && !string.IsNullOrEmpty(step.Key2))
                {
                    foreach (RectTransform rect in _hudRoot.GetComponentsInChildren<RectTransform>(true))
                    {
                        if (rect.name == step.Key2)
                        {
                            _block = rect;
                            break;
                        }
                    }
                }
            }

            return _block;
        }

        private bool TryWorld(Vector3 world, out Vector2 point)
        {
            Camera camera = _runner.WorldCamera;
            if (camera == null)
            {
                point = default;
                return false;
            }

            Vector3 screen = camera.WorldToScreenPoint(world);
            point = screen;
            return screen.z >= 0f;
        }

        private static bool TryRect(RectTransform rect, out Vector2 point)
        {
            if (rect == null || !rect.gameObject.activeInHierarchy)
            {
                point = default;
                return false;
            }

            // On a screen-space overlay canvas a rect's world position is in screen pixels.
            point = rect.TransformPoint(rect.rect.center);
            return true;
        }

        private RectTransform FindCard(TowerData tower)
        {
            if (_shopCards == null || tower == null)
            {
                return null;
            }

            // A few cards at most, and only while a ShopCard step is up.
            foreach (Transform child in _shopCards)
            {
                TowerCardUI card = child.GetComponent<TowerCardUI>();
                if (card != null && card.towerData == tower && child.gameObject.activeInHierarchy)
                {
                    return child as RectTransform;
                }
            }

            return null;
        }
    }
}
