using UnityEngine;
using UnityEngine.InputSystem;

namespace HoldTheHill.Features.GameFlow
{
    /// <summary>
    /// Reads the run keys from the game's actions asset and hands them to the
    /// <see cref="LevelRun"/> beside it: NextWave sends a wave, ToggleSpeed switches 1x / 2x,
    /// Pause opens or closes the pause menu, Upgrade buys the selected tower's next level,
    /// Burrow sends every tower underground or brings them all back up.
    /// AX 4 (12-08): Sell (S) sells the selected tower, CycleTarget (R) moves its standing order on one,
    /// NextTower (Tab) selects the next standing tower, and Esc puts a tower in hand or a selection down
    /// before it pauses. Those three actions are optional in the asset (an older copy works without them).
    /// Keys keep working while paused because the Input System does not follow
    /// <c>Time.timeScale</c>.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LevelRun))]
    public class RunControls : MonoBehaviour
    {
        [Tooltip("The game's actions asset. Uses its Gameplay map: NextWave, ToggleSpeed, Pause, Upgrade, Burrow, and Sell, CycleTarget, NextTower when present.")]
        [SerializeField] private InputActionAsset _actions;

        private LevelRun _run;
        private InputActionMap _gameplay;
        private InputAction _nextWave;
        private InputAction _toggleSpeed;
        private InputAction _pause;
        private InputAction _upgrade;
        private InputAction _burrow;
        private InputAction _sell;
        private InputAction _cycleTarget;
        private InputAction _nextTower;

        private void Awake()
        {
            _run = GetComponent<LevelRun>();

            if (_actions == null)
            {
                Debug.LogError("RunControls has no actions asset, so the run keys do nothing.", this);
                return;
            }

            _gameplay = _actions.FindActionMap("Gameplay", throwIfNotFound: true);
            _nextWave = _gameplay.FindAction("NextWave", throwIfNotFound: true);
            _toggleSpeed = _gameplay.FindAction("ToggleSpeed", throwIfNotFound: true);
            _pause = _gameplay.FindAction("Pause", throwIfNotFound: true);
            _upgrade = _gameplay.FindAction("Upgrade", throwIfNotFound: true);
            _burrow = _gameplay.FindAction("Burrow", throwIfNotFound: true);
            _sell = _gameplay.FindAction("Sell", throwIfNotFound: false);
            _cycleTarget = _gameplay.FindAction("CycleTarget", throwIfNotFound: false);
            _nextTower = _gameplay.FindAction("NextTower", throwIfNotFound: false);
        }

        private void OnEnable()
        {
            if (_gameplay != null)
            {
                _gameplay.Enable();
            }
        }

        private void OnDisable()
        {
            if (_gameplay != null)
            {
                _gameplay.Disable();
            }
        }

        private void Update()
        {
            if (_gameplay == null)
            {
                return;
            }

            // Space on a lesson's name card (B1's opening objective card) sent wave 1 under the open card,
            // the main road into a tutorial freeze (review R2 #3): the card has to be closed first.
            if (_nextWave.WasPressedThisFrame() && !Tutorial.Lessons.CardOpen)
            {
                _run.StartNextWave();
            }

            if (_toggleSpeed.WasPressedThisFrame())
            {
                _run.ToggleSpeed();
            }

            // Esc puts down a tower in hand or the selection first (the placer's own Cancel is the right
            // mouse button); only an Esc with nothing to put down pauses.
            if (_pause.WasPressedThisFrame() && !_run.CancelPlacement())
            {
                _run.TogglePause();
            }

            if (_upgrade.WasPressedThisFrame())
            {
                _run.UpgradeSelectedTower();
            }

            if (_burrow.WasPressedThisFrame())
            {
                _run.ToggleBurrowAll();
            }

            if (_sell != null && _sell.WasPressedThisFrame())
            {
                _run.SellSelectedTower();
            }

            if (_cycleTarget != null && _cycleTarget.WasPressedThisFrame())
            {
                _run.CycleSelectedTowerTarget();
            }

            if (_nextTower != null && _nextTower.WasPressedThisFrame())
            {
                _run.SelectNextTower();
            }
        }
    }
}
