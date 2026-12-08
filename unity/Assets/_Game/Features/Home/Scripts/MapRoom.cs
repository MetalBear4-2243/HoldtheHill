using HoldTheHill.Core;
using HoldTheHill.Features.UI;
using Nilly.GameUiKit;
using Nilly.GameUiKit.UGui;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HoldTheHill.Features.Home
{
    /// <summary>
    /// The Map Room (Play): one pin per <see cref="LevelCatalogue.All"/> entry on the wall map, in order. Picking
    /// a pin (click, or moving onto it with keys or a gamepad) shows the hill panel, its title and a "Defend ..."
    /// button that starts the level.
    /// </summary>
    /// <remarks>
    /// Pin <c>i</c> is <c>LevelCatalogue.All[i]</c>; the Home builder makes one pin per level at the painting's pin
    /// slots. When the room opens with no hill picked yet, it picks the last level played, or the first.
    /// </remarks>
    [RequireComponent(typeof(NestRoomScreen))]
    public class MapRoom : MonoBehaviour
    {
        [Tooltip("One pin per level of LevelCatalogue.All, in the same order.")]
        [SerializeField] private UiButton[] _pins = new UiButton[0];

        [Tooltip("The hill panel: shown once a hill is picked.")]
        [SerializeField] private GameObject _hillPanel;

        [Tooltip("The picked hill's title, on the panel.")]
        [SerializeField] private TMP_Text _hillTitle;

        [Tooltip("Starts the picked hill.")]
        [SerializeField] private UiButton _defend;

        [Tooltip("Opens the world map (the campaign). Optional.")]
        [SerializeField] private UiButton _campaign;

        private NestRoomScreen _room;
        private bool _hooked;
        private string _selectedId;
        private Selectable _selectedPin;

        /// <summary>The level whose pin is picked, or null before the first pick.</summary>
        public string SelectedLevelId => _selectedId;

        /// <summary>How many pins the map shows (one per level).</summary>
        public int PinCount => _pins.Length;

        /// <summary>The pin of a level, or null for an id that has none.</summary>
        public UiButton PinFor(string levelId)
        {
            int index = IndexOf(levelId);
            return index >= 0 ? _pins[index] : null;
        }

        /// <summary>The panel's Defend button.</summary>
        public UiButton DefendButton => _defend;

        /// <summary>The panel's Campaign button: opens the world map. Null in a scene built without it.</summary>
        public UiButton CampaignButton => _campaign;

        /// <summary>The panel's title text: the picked hill's title.</summary>
        public string HillTitle => _hillTitle != null ? _hillTitle.text : null;

        /// <summary>The hill panel shows.</summary>
        public bool PanelShown => _hillPanel != null && _hillPanel.activeSelf;

        private NestRoomScreen Room => _room != null ? _room : _room = GetComponent<NestRoomScreen>();

        /// <summary>True when the Map Room has a pin for the level (campaign fights such as L10_Field have none).</summary>
        public bool HasPin(string levelId) => IndexOf(levelId) >= 0;

        /// <summary>
        /// Picks a hill: focuses its pin and shows the hill panel with its title and "Defend {title}". Works while
        /// the room is closed too (the pin is focused when the room opens). Unknown ids are ignored with a warning.
        /// </summary>
        public void Select(string levelId)
        {
            Hook();
            int index = IndexOf(levelId);
            if (index < 0)
            {
                Debug.LogWarning($"MapRoom.Select: no pin for level '{levelId}'.", this);
                return;
            }

            LevelInfo level = LevelCatalogue.All[index];
            _selectedId = level.Id;
            if (_hillTitle != null)
            {
                _hillTitle.text = level.Title;
            }
            if (_defend != null)
            {
                _defend.Text = string.Format(UiStrings.DefendFormat, level.Title);
            }
            UiScreen screen = Room.Screen;
            if (_hillPanel != null && !_hillPanel.activeSelf)
            {
                _hillPanel.SetActive(true);
                screen.InvalidateNavigation(); // the Defend button just appeared
            }

            screen.FirstSelected = _pins[index].Button;
            _selectedPin = _pins[index].Button;
            KeepDefendUpOnPickedPin();

            EventSystem events = EventSystem.current;
            if (screen.IsTop && events != null && events.currentSelectedGameObject != _pins[index].gameObject)
            {
                using (UiFeedback.Mute())
                {
                    events.SetSelectedGameObject(_pins[index].gameObject);
                }
            }
        }

        private void Awake()
        {
            Hook();
        }

        // The kit links Up from a row to that row's first control, so Up from Defend would land on the first pin
        // and, being a d-pad move, pick that hill. The kit rebuilds navigation in its Update whenever the screen's
        // controls change; this runs after it, every frame, and only writes when the link is wrong (a struct
        // compare, no allocation).
        private void LateUpdate()
        {
            KeepDefendUpOnPickedPin();
        }

        private void KeepDefendUpOnPickedPin()
        {
            if (_defend == null || _selectedPin == null)
            {
                return;
            }

            Selectable defend = _defend.Button;
            Navigation navigation = defend.navigation;
            if (navigation.mode == Navigation.Mode.Explicit && navigation.selectOnUp == _selectedPin)
            {
                return;
            }

            navigation.mode = Navigation.Mode.Explicit;
            navigation.selectOnUp = _selectedPin;
            defend.navigation = navigation;
        }

        private void OnEnable()
        {
            Room.Screen.Opening += OnOpening;
        }

        private void OnDisable()
        {
            Room.Screen.Opening -= OnOpening;
        }

        // Opened with nothing picked: the hill played last, else the first hill.
        private void OnOpening()
        {
            SayFirstRunObjective();
            if (_selectedId != null || _pins.Length == 0)
            {
                return;
            }

            SceneLoader loader = SceneLoader.Current;
            string last = loader != null ? loader.LastLevelId : null;
            Select(IndexOf(last) >= 0 ? last : LevelCatalogue.All[0].Id);
        }

        // First run: the Queen says what comes next until First Dig is won and a kingdom is chosen.
        private void SayFirstRunObjective()
        {
            string line = FirstRun.FirstDigDue ? HomeStrings.FirstDigObjective
                : FirstRun.KingdomChoiceDue ? HomeStrings.ChooseKingdomObjective : null;
            UiScreenHost host = Room.Screen.Host;
            if (line != null && host != null)
            {
                host.Toast(line);
            }
        }

        private void Hook()
        {
            if (_hooked)
            {
                return;
            }
            _hooked = true;

            if (_pins.Length != LevelCatalogue.All.Count)
            {
                Debug.LogWarning($"The Map Room has {_pins.Length} pins for {LevelCatalogue.All.Count} levels; rerun Tools > Hold the Hill > Build Nest Home.", this);
            }

            for (int i = 0; i < _pins.Length && i < LevelCatalogue.All.Count; i++)
            {
                string id = LevelCatalogue.All[i].Id;
                _pins[i].Clicked.AddListener(() => Select(id));
                var focusable = _pins[i].GetComponent<UiFocusable>();
                if (focusable != null)
                {
                    focusable.Navigated.AddListener(() => Select(id));
                }
            }

            if (_defend != null)
            {
                _defend.Clicked.AddListener(Defend);
            }
            if (_campaign != null)
            {
                _campaign.Clicked.AddListener(WorldMap.CampaignButton.OpenWorldMap);
            }
            if (_hillPanel != null && _selectedId == null)
            {
                _hillPanel.SetActive(false);
            }
        }

        private void Defend()
        {
            if (_selectedId == null)
            {
                return;
            }

            SceneLoader loader = SceneLoader.Current;
            if (loader == null)
            {
                Debug.LogWarning("Defend: no SceneLoader (Bootstrap is not loaded), so the level cannot start.", this);
                return;
            }
            loader.LoadLevel(_selectedId);
        }

        private int IndexOf(string levelId)
        {
            if (string.IsNullOrEmpty(levelId))
            {
                return -1;
            }
            for (int i = 0; i < _pins.Length && i < LevelCatalogue.All.Count; i++)
            {
                if (LevelCatalogue.All[i].Id == levelId)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
