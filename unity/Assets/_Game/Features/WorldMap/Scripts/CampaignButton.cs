using HoldTheHill.Core;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>The Home screen's Campaign button: opens the World Map through the <see cref="SceneLoader"/>.</summary>
    [RequireComponent(typeof(Button))]
    public class CampaignButton : MonoBehaviour
    {
        private Button _button;

        private void Awake()
        {
            _button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            _button.onClick.AddListener(Open);
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(Open);
        }

        private void Open() => OpenWorldMap();

        /// <summary>Opens the World Map from Home (the nest's Map Room calls this too).</summary>
        public static void OpenWorldMap()
        {
            // No battle is under way from Home, so no hand-off should survive into the map.
            MapBattle.Clear();
            SceneLoader loader = SceneLoader.Current;
            if (loader != null)
            {
                loader.OpenWorldMap();
            }
            else
            {
                Debug.LogError("No SceneLoader is loaded, so the World Map can't be opened.");
            }
        }
    }
}
