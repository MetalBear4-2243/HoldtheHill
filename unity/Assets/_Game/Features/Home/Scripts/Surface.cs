using HoldTheHill.Features.UI;
using Nilly.GameUiKit.UGui;
using UnityEngine;

namespace HoldTheHill.Features.Home
{
    /// <summary>
    /// The Surface (Quit): the tunnel exit asks "Leave the colony?" with Stay (focused, and what Back answers)
    /// and Leave. Stay closes only the question; the Surface stays open. Leave quits the game, or stops Play
    /// Mode in the Editor.
    /// </summary>
    [RequireComponent(typeof(NestRoomScreen))]
    public class Surface : MonoBehaviour
    {
        [Tooltip("The tunnel exit in the painting.")]
        [SerializeField] private UiButton _exit;

        [Tooltip("The kit popup under the same canvas.")]
        [SerializeField] private UiPopup _popup;

        /// <summary>The tunnel exit.</summary>
        public UiButton Exit => _exit;

        private void Awake()
        {
            if (_exit != null) _exit.Clicked.AddListener(() => AskToLeave());
        }

        /// <summary>
        /// Shows "Leave the colony?". Returns the popup instance showing it (the kit may use a copy), or null if
        /// there is no popup.
        /// </summary>
        public UiPopup AskToLeave()
        {
            if (_popup == null)
            {
                Debug.LogWarning("The Surface has no popup; rerun Tools > Hold the Hill > Build Nest Home.", this);
                return null;
            }
            return _popup.Show(UiStrings.LeaveColony, UiStrings.Stay, UiStrings.Leave, OnAnswer);
        }

        // Stay (or Back) needs nothing: the popup closes itself. A popup taken away by anything else gives no answer.
        private static void OnAnswer(PopupAnswer answer)
        {
            if (answer != PopupAnswer.Confirm)
            {
                return;
            }

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
