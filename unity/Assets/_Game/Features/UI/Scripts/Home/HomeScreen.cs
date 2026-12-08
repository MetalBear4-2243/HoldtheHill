using HoldTheHill.Core.Save;
using HoldTheHill.Features.Kingdoms;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The home screen in the <c>Home</c> scene: a title page with Play, Settings and Quit, the level
    /// select page Play opens, the kingdom page, and the <see cref="VolumeSettingsPanel"/> Settings
    /// opens. The level buttons on that page carry their own
    /// <see cref="Levels.LevelButton"/>; this only switches pages and quits.
    /// </summary>
    /// <remarks>
    /// The kingdom page opens once the tutorial phase is won (<see cref="ColonyGrowth"/>): the title
    /// page then shows a Kingdom button and the chosen kingdom, and Play goes to the kingdom page
    /// first while no kingdom is chosen.
    /// Amber Sky (the skill tree page) opens from its title page button and from the kingdom page's
    /// amber counter; Back returns to whichever page opened it.
    /// </remarks>
    public class HomeScreen : MonoBehaviour
    {
        [Tooltip("The page with the title, Play and Quit. Shown when the scene opens.")]
        [SerializeField] private GameObject _titlePage;

        [Tooltip("The page with one button per level and Back.")]
        [SerializeField] private GameObject _levelSelectPage;

        [Tooltip("The volume sliders, shown as a page of their own.")]
        [SerializeField] private VolumeSettingsPanel _settingsPage;

        [SerializeField] private Button _play;
        [SerializeField] private Button _settings;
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

        [Header("Amber Sky")]
        [Tooltip("The skill tree page. Optional: without it the home screen works as before.")]
        [SerializeField] private SkillTreePage _skillTreePage;

        [Tooltip("Opens the skill tree page from the title page.")]
        [SerializeField] private Button _skillTreeButton;

        [Tooltip("On the title page, beside the Amber Sky button: the amber to spend.")]
        [SerializeField] private TMP_Text _amberCounter;

        // The page Amber Sky goes back to: the title page or the kingdom page.
        private GameObject _skillTreeReturn;

        // Play went to the kingdom page because no kingdom was chosen: choosing one goes on to the levels.
        private bool _continueToLevels;

        private void OnEnable()
        {
            _play.onClick.AddListener(HandlePlay);
            _settings.onClick.AddListener(ShowSettings);
            _quit.onClick.AddListener(QuitGame);
            _back.onClick.AddListener(ShowTitle);
            _settingsPage.Closed += ShowTitle;
            if (_kingdomButton != null)
            {
                _kingdomButton.onClick.AddListener(ShowKingdomsFromTitle);
            }

            if (_kingdomPage != null)
            {
                _kingdomPage.Chosen += HandleKingdomChosen;
                _kingdomPage.BackPressed += ShowTitle;
                _kingdomPage.AmberPressed += ShowSkillTreeFromKingdoms;
            }

            if (_skillTreeButton != null)
            {
                _skillTreeButton.onClick.AddListener(ShowSkillTreeFromTitle);
            }

            if (_skillTreePage != null)
            {
                _skillTreePage.BackPressed += HandleSkillTreeBack;
            }

            ShowTitle();
        }

        private void OnDisable()
        {
            _play.onClick.RemoveListener(HandlePlay);
            _settings.onClick.RemoveListener(ShowSettings);
            _quit.onClick.RemoveListener(QuitGame);
            _back.onClick.RemoveListener(ShowTitle);
            _settingsPage.Closed -= ShowTitle;
            if (_kingdomButton != null)
            {
                _kingdomButton.onClick.RemoveListener(ShowKingdomsFromTitle);
            }

            if (_kingdomPage != null)
            {
                _kingdomPage.Chosen -= HandleKingdomChosen;
                _kingdomPage.BackPressed -= ShowTitle;
                _kingdomPage.AmberPressed -= ShowSkillTreeFromKingdoms;
            }

            if (_skillTreeButton != null)
            {
                _skillTreeButton.onClick.RemoveListener(ShowSkillTreeFromTitle);
            }

            if (_skillTreePage != null)
            {
                _skillTreePage.BackPressed -= HandleSkillTreeBack;
            }
        }

        private void ShowTitle()
        {
            ShowPage(_titlePage);
            RefreshKingdomTitle();
            RefreshAmberCounter();
        }

        private void ShowSkillTreeFromTitle()
        {
            if (_skillTreePage == null)
            {
                return;
            }

            _skillTreeReturn = _titlePage;
            ShowPage(_skillTreePage.gameObject);
        }

        private void ShowSkillTreeFromKingdoms()
        {
            if (_skillTreePage == null)
            {
                return;
            }

            _skillTreeReturn = _kingdomPage.gameObject;
            ShowPage(_skillTreePage.gameObject);
        }

        private void HandleSkillTreeBack()
        {
            if (_kingdomPage != null && _skillTreeReturn == _kingdomPage.gameObject)
            {
                ShowPage(_kingdomPage.gameObject);
            }
            else
            {
                ShowTitle();
            }
        }

        private void RefreshAmberCounter()
        {
            if (_amberCounter != null)
            {
                _amberCounter.text = string.Format(UiStrings.AmberCountFormat, SaveStore.Data != null ? SaveStore.Data.amber : 0);
            }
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

            if (_skillTreePage != null)
            {
                _skillTreePage.gameObject.SetActive(page == _skillTreePage.gameObject);
            }

            if (page != _settingsPage.gameObject)
            {
                _settingsPage.gameObject.SetActive(false);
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

        private void ShowSettings()
        {
            ShowPage(_settingsPage.gameObject);
            _settingsPage.Open();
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
