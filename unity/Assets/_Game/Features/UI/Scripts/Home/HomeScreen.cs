using System;
using HoldTheHill.Features.Kingdoms;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The full-screen pages that open over the nest home from the Queen's Chamber: the kingdom page
    /// (throne) and Amber Sky, the skill tree page (table). One page shows at a time over an opaque
    /// backdrop; with none open this object is switched off and the nest shows.
    /// </summary>
    /// <remarks>
    /// Before the nest home this was the whole home screen (title page, level select, Settings). The
    /// nest's rooms took those over: the Map Room plays a hill or opens the campaign map, the Workshop
    /// is Settings, the Surface quits. What is left here is only what the nest has no room art for.
    /// The pages keep their own 1920x1080 canvas; the nest's kit canvas is on a pixel grid.
    /// The Queen's Chamber opens and closes this and keeps the kit's Back in step (see
    /// <c>QueensChamber</c>), so this class knows nothing about the kit.
    /// </remarks>
    public class HomeScreen : MonoBehaviour
    {
        [Tooltip("Behind the open page, covering the nest. Blocks clicks to what is under it.")]
        [SerializeField] private GameObject _backdrop;

        [Header("Kingdoms")]
        [Tooltip("The kingdom page. Optional: without it the throne has nothing to open.")]
        [SerializeField] private KingdomSelectPage _kingdomPage;

        [Header("Amber Sky")]
        [Tooltip("The skill tree page. Optional: without it the table has nothing to open.")]
        [SerializeField] private SkillTreePage _skillTreePage;

        // Amber Sky was opened from the kingdom page's amber counter: Back returns there.
        private bool _skillTreeFromKingdoms;

        /// <summary>Raised when the last page closes (its Back button, a kingdom chosen, or <see cref="Close"/>).</summary>
        public event Action Closed;

        /// <summary>A page is showing.</summary>
        public bool IsOpen => gameObject.activeSelf && (IsShowing(_kingdomPage) || IsShowing(_skillTreePage));

        /// <summary>The kingdom page exists in this scene.</summary>
        public bool HasKingdomPage => _kingdomPage != null;

        /// <summary>The skill tree page exists in this scene.</summary>
        public bool HasSkillTreePage => _skillTreePage != null;

        /// <summary>Kingdoms can be chosen: the tutorial phase is won (<see cref="ColonyGrowth"/>).</summary>
        public static bool KingdomsOpen
        {
            get
            {
                ColonyGrowth.Refresh();
                return ColonyGrowth.KingdomsOpen;
            }
        }

        /// <summary>
        /// One line for the Queen's Chamber to say when it opens: choose a kingdom, or new kingdoms
        /// joined. Empty when there is nothing to say.
        /// </summary>
        public static string Notice
        {
            get
            {
                ColonyGrowth.Refresh();
                if (!ColonyGrowth.KingdomsOpen)
                {
                    return "";
                }

                if (!ColonyGrowth.HasChosen)
                {
                    return UiStrings.ChooseKingdomToast;
                }

                int fresh = ColonyGrowth.NewCount;
                return fresh == 1 ? UiStrings.NewKingdomOne
                    : fresh > 1 ? string.Format(UiStrings.NewKingdomsFormat, fresh) : "";
            }
        }

        private void OnEnable()
        {
            if (_kingdomPage != null)
            {
                _kingdomPage.Chosen += HandleKingdomChosen;
                _kingdomPage.BackPressed += Close;
                _kingdomPage.AmberPressed += ShowSkillTreeFromKingdoms;
            }

            if (_skillTreePage != null)
            {
                _skillTreePage.BackPressed += HandleSkillTreeBack;
            }
        }

        private void OnDisable()
        {
            if (_kingdomPage != null)
            {
                _kingdomPage.Chosen -= HandleKingdomChosen;
                _kingdomPage.BackPressed -= Close;
                _kingdomPage.AmberPressed -= ShowSkillTreeFromKingdoms;
            }

            if (_skillTreePage != null)
            {
                _skillTreePage.BackPressed -= HandleSkillTreeBack;
            }
        }

        /// <summary>Opens the kingdom page. Returns false when the scene has none.</summary>
        public bool ShowKingdoms()
        {
            if (_kingdomPage == null)
            {
                return false;
            }

            _skillTreeFromKingdoms = false;
            ShowPage(_kingdomPage.gameObject);
            return true;
        }

        /// <summary>Opens Amber Sky. Returns false when the scene has none.</summary>
        public bool ShowSkillTree()
        {
            if (_skillTreePage == null)
            {
                return false;
            }

            _skillTreeFromKingdoms = false;
            ShowPage(_skillTreePage.gameObject);
            return true;
        }

        /// <summary>Closes whatever page is open and shows the nest again. Safe to call when nothing is open.</summary>
        public void Close()
        {
            bool wasOpen = gameObject.activeSelf;
            ShowPage(null);
            if (wasOpen)
            {
                Closed?.Invoke();
            }
        }

        /// <summary>
        /// One step back, as the page's own Back button does: Amber Sky opened from the kingdom page goes back to
        /// the kingdom page (true); anything else closes (false). The kit's Back (Esc, East, right-click) uses this
        /// so it matches the button (R2 #4).
        /// </summary>
        public bool BackOneStep()
        {
            if (_skillTreeFromKingdoms && IsShowing(_skillTreePage) && _kingdomPage != null)
            {
                HandleSkillTreeBack();
                return true;
            }

            Close();
            return false;
        }

        private void ShowSkillTreeFromKingdoms()
        {
            if (_skillTreePage == null)
            {
                return;
            }

            _skillTreeFromKingdoms = true;
            ShowPage(_skillTreePage.gameObject);
        }

        private void HandleSkillTreeBack()
        {
            if (_skillTreeFromKingdoms && _kingdomPage != null)
            {
                _skillTreeFromKingdoms = false;
                ShowPage(_kingdomPage.gameObject);
            }
            else
            {
                Close();
            }
        }

        private void HandleKingdomChosen(string id)
        {
            Close();
        }

        private void ShowPage(GameObject page)
        {
            bool any = page != null;
            if (any && !gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            if (_backdrop != null)
            {
                _backdrop.SetActive(any);
            }

            if (_kingdomPage != null)
            {
                _kingdomPage.gameObject.SetActive(page == _kingdomPage.gameObject);
            }

            if (_skillTreePage != null)
            {
                _skillTreePage.gameObject.SetActive(page == _skillTreePage.gameObject);
            }

            if (any)
            {
                // The room object that opened the page keeps the keyboard focus otherwise, and Enter
                // would press it again under the page.
                EventSystem events = EventSystem.current;
                if (events != null)
                {
                    events.SetSelectedGameObject(null);
                }
            }
            else if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }

        private static bool IsShowing(Component page) => page != null && page.gameObject.activeSelf;
    }
}
