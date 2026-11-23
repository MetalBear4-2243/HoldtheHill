using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The home screen in the <c>Home</c> scene: a title page with Play, Settings and Quit, the
    /// level select page Play opens, and the <see cref="VolumeSettingsPanel"/> Settings opens. The level buttons on that page carry their own
    /// <see cref="Levels.LevelButton"/>; this only switches pages and quits.
    /// </summary>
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

        private void OnEnable()
        {
            _play.onClick.AddListener(ShowLevelSelect);
            _settings.onClick.AddListener(ShowSettings);
            _quit.onClick.AddListener(QuitGame);
            _back.onClick.AddListener(ShowTitle);
            _settingsPage.Closed += ShowTitle;
            ShowTitle();
        }

        private void OnDisable()
        {
            _play.onClick.RemoveListener(ShowLevelSelect);
            _settings.onClick.RemoveListener(ShowSettings);
            _quit.onClick.RemoveListener(QuitGame);
            _back.onClick.RemoveListener(ShowTitle);
            _settingsPage.Closed -= ShowTitle;
        }

        private void ShowTitle()
        {
            _titlePage.SetActive(true);
            _levelSelectPage.SetActive(false);
            _settingsPage.gameObject.SetActive(false);
        }

        private void ShowLevelSelect()
        {
            _titlePage.SetActive(false);
            _levelSelectPage.SetActive(true);
        }

        private void ShowSettings()
        {
            _titlePage.SetActive(false);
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
