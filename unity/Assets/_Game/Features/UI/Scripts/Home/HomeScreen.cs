using HoldTheHill.Features.Kingdoms;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The home screen in the <c>Home</c> scene: a title page with Play and Quit, the level select
    /// page Play opens, and the kingdom page. The level buttons on that page carry their own
    /// <see cref="Levels.LevelButton"/>; this only switches pages and quits.
    /// </summary>
    /// <remarks>
    /// The kingdom page opens once the tutorial phase is won (<see cref="ColonyGrowth"/>): the title
    /// page then shows a Kingdom button and the chosen kingdom, and Play goes to the kingdom page
    /// first while no kingdom is chosen.
    /// </remarks>
    public class HomeScreen : MonoBehaviour
    {
        [Tooltip("The page with the title, Play and Quit. Shown when the scene opens.")]
        [SerializeField] private GameObject _titlePage;

        [Tooltip("The page with one button per level and Back.")]
        [SerializeField] private GameObject _levelSelectPage;

        [SerializeField] private Button _play;
        [SerializeField] private Button _quit;
        [SerializeField] private Button _back;

        [Header("Kingdoms")]
        [Tooltip("The kingdom page. Optional: without it the home screen works as before.")]
        [SerializeField] private KingdomSelectPage _kingdomPage;

        [Tooltip("Opens the kingdom page from the title page. Shown locked (padlock, not clickable) until the tutorial phase is won.")]
        [SerializeField] private Button _kingdomButton;

        [Tooltip("The padlock on the Kingdom button, shown while it is locked.")]
        [SerializeField] private GameObject _kingdomButtonLock;

        [Tooltip("On the title page: the chosen kingdom's crest and name.")]
        [SerializeField] private GameObject _leading;
        [SerializeField] private Image _leadingCrest;
        [SerializeField] private TMP_Text _leadingName;

        [Tooltip("On the title page: 'choose your kingdom' or 'new kingdoms joined'.")]
        [SerializeField] private TMP_Text _notice;

        [SerializeField] private KingdomRoster _roster;

        // Play went to the kingdom page because no kingdom was chosen: choosing one goes on to the levels.
        private bool _continueToLevels;

        private void OnEnable()
        {
            _play.onClick.AddListener(HandlePlay);
            _quit.onClick.AddListener(QuitGame);
            _back.onClick.AddListener(ShowTitle);
            if (_kingdomButton != null)
            {
                _kingdomButton.onClick.AddListener(ShowKingdomsFromTitle);
            }

            if (_kingdomPage != null)
            {
                _kingdomPage.Chosen += HandleKingdomChosen;
                _kingdomPage.BackPressed += ShowTitle;
            }

            ShowTitle();
        }

        private void OnDisable()
        {
            _play.onClick.RemoveListener(HandlePlay);
            _quit.onClick.RemoveListener(QuitGame);
            _back.onClick.RemoveListener(ShowTitle);
            if (_kingdomButton != null)
            {
                _kingdomButton.onClick.RemoveListener(ShowKingdomsFromTitle);
            }

            if (_kingdomPage != null)
            {
                _kingdomPage.Chosen -= HandleKingdomChosen;
                _kingdomPage.BackPressed -= ShowTitle;
            }
        }

        private void ShowTitle()
        {
            ShowPage(_titlePage);
            RefreshKingdomTitle();
        }

        private void ShowLevelSelect()
        {
            ShowPage(_levelSelectPage);
        }

        private void HandlePlay()
        {
            if (_kingdomPage != null && ColonyGrowth.KingdomsOpen && !ColonyGrowth.HasChosen)
            {
                _continueToLevels = true;
                ShowPage(_kingdomPage.gameObject);
                return;
            }

            ShowLevelSelect();
        }

        private void ShowKingdomsFromTitle()
        {
            _continueToLevels = false;
            ShowPage(_kingdomPage.gameObject);
        }

        private void HandleKingdomChosen(string id)
        {
            if (_continueToLevels)
            {
                _continueToLevels = false;
                ShowLevelSelect();
            }
            else
            {
                ShowTitle();
            }
        }

        private void ShowPage(GameObject page)
        {
            _titlePage.SetActive(page == _titlePage);
            _levelSelectPage.SetActive(page == _levelSelectPage);
            if (_kingdomPage != null)
            {
                _kingdomPage.gameObject.SetActive(page == _kingdomPage.gameObject);
            }
        }

        // The title page's kingdom parts: the button, the chosen kingdom, and one notice line.
        private void RefreshKingdomTitle()
        {
            if (_kingdomPage == null)
            {
                return;
            }

            ColonyGrowth.Refresh();
            bool open = ColonyGrowth.KingdomsOpen;
            // Always shown, so the player knows kingdoms exist; locked until the tutorial is won.
            _kingdomButton.gameObject.SetActive(true);
            _kingdomButton.interactable = open;
            if (_kingdomButtonLock != null)
            {
                _kingdomButtonLock.SetActive(!open);
            }

            KingdomData chosen = ColonyGrowth.HasChosen && _roster != null ? _roster.Find(ColonyGrowth.Chosen) : null;
            _leading.SetActive(chosen != null);
            if (chosen != null)
            {
                _leadingCrest.sprite = chosen.Crest;
                _leadingName.text = string.Format(UiStrings.LeadingFormat, chosen.DisplayName);
            }

            string notice = "";
            if (!open)
            {
                notice = UiStrings.KingdomButtonLockedHint;
            }
            else if (!ColonyGrowth.HasChosen)
            {
                notice = UiStrings.ChooseKingdomToast;
            }
            else if (open && ColonyGrowth.NewCount > 0)
            {
                notice = string.Format(UiStrings.NewKingdomsFormat, ColonyGrowth.NewCount);
            }

            _notice.text = notice;
            _notice.gameObject.SetActive(notice.Length > 0);
        }

        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
