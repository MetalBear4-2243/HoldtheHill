using HoldTheHill.Core.Save;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Tutorial;
using HoldTheHill.Features.UI;
using Nilly.GameUiKit.UGui;
using UnityEngine;

namespace HoldTheHill.Features.Home
{
    /// <summary>
    /// The Queen's Chamber: the throne opens the kingdom page, the table opens Amber Sky (the skill tree),
    /// and the nursery (brood) still shows the kit toast "Coming soon".
    /// </summary>
    /// <remarks>
    /// The two pages are full-screen pages on their own canvas (<see cref="HomeScreen"/>). While one is open an
    /// empty kit screen (<see cref="_pagesScreen"/>) sits on top of the kit's stack, so the kit's Back (Esc,
    /// East, right-click) closes the page and the room under it takes no input. Closing either side closes the
    /// other. The throne stays locked until the tutorial is won; it says why in a toast. When the chamber opens
    /// it says in a toast if a kingdom can be chosen or new kingdoms have joined.
    /// </remarks>
    [RequireComponent(typeof(NestRoomScreen))]
    public class QueensChamber : MonoBehaviour
    {
        [SerializeField] private UiButton _throne;
        [SerializeField] private UiButton _nursery;
        [SerializeField] private UiButton _table;

        [Tooltip("The kingdom page and Amber Sky, on the Pages Canvas. Without it the throne and table say \"Coming soon\".")]
        [SerializeField] private HomeScreen _pages;

        [Tooltip("The empty kit screen that is open while a page is open.")]
        [SerializeField] private UiScreen _pagesScreen;

        private NestRoomScreen _room;
        private bool _firstChoice;   // the kingdom page was opened for the player's first choice

        /// <summary>Kingdom station.</summary>
        public UiButton Throne => _throne;

        /// <summary>Brood station.</summary>
        public UiButton Nursery => _nursery;

        /// <summary>Upgrades station.</summary>
        public UiButton Table => _table;

        /// <summary>The kingdom page or Amber Sky is open over the chamber.</summary>
        public bool PageOpen => _pages != null && _pages.IsOpen;

        private void Awake()
        {
            _room = GetComponent<NestRoomScreen>();
            if (_throne != null) _throne.Clicked.AddListener(OpenKingdoms);
            if (_nursery != null) _nursery.Clicked.AddListener(ComingSoon);
            if (_table != null) _table.Clicked.AddListener(OpenSkillTree);
        }

        private void OnEnable()
        {
            _room.Screen.Opening += SayNotice;
            if (_pages != null) _pages.Closed += ClosePagesScreen;
            if (_pagesScreen != null) _pagesScreen.Closing += ClosePages;
        }

        private void OnDisable()
        {
            _room.Screen.Opening -= SayNotice;
            if (_pages != null) _pages.Closed -= ClosePagesScreen;
            if (_pagesScreen != null) _pagesScreen.Closing -= ClosePages;
        }

        /// <summary>The throne: the kingdom page, or a toast saying why it is still locked.</summary>
        public void OpenKingdoms()
        {
            if (_pages == null || !_pages.HasKingdomPage)
            {
                ComingSoon();
                return;
            }

            if (!HomeScreen.KingdomsOpen)
            {
                Toast(UiStrings.KingdomButtonLockedHint);
                return;
            }

            _firstChoice = FirstRun.KingdomChoiceDue;
            if (_pages.ShowKingdoms())
            {
                OpenPagesScreen();
            }
        }

        /// <summary>The table: Amber Sky.</summary>
        public void OpenSkillTree()
        {
            if (_pages == null || !_pages.HasSkillTreePage)
            {
                ComingSoon();
                return;
            }

            if (_pages.ShowSkillTree())
            {
                OpenPagesScreen();
            }
        }

        private void OpenPagesScreen()
        {
            if (_pagesScreen != null && !_pagesScreen.IsOpen)
            {
                _pagesScreen.Open();
            }
        }

        // The page closed itself (Back button, kingdom chosen): take the kit screen off the stack.
        private void ClosePagesScreen()
        {
            if (_pagesScreen != null && _pagesScreen.IsOpen)
            {
                _pagesScreen.Close();
            }

            // First run, step 3: the first kingdom is chosen; the Queen points at the campaign.
            if (_firstChoice && ColonyGrowth.HasChosen)
            {
                _firstChoice = false;
                Toast(HomeStrings.CampaignObjective);
            }
        }

        // The kit closed its screen (Back): one step back, as the page's Back button does. Amber Sky opened from
        // the kingdom page goes back to the kingdom page, so the kit screen opens again next frame (not inside
        // its own Closing).
        private void ClosePages()
        {
            if (_pages != null && _pages.IsOpen && _pages.BackOneStep() && isActiveAndEnabled)
            {
                StartCoroutine(ReopenPagesScreen());
            }
        }

        private System.Collections.IEnumerator ReopenPagesScreen()
        {
            yield return null;
            if (_pages != null && _pages.IsOpen) OpenPagesScreen();
        }

        private void SayNotice()
        {
            string notice = HomeScreen.Notice;
            if (notice.Length > 0)
            {
                Toast(notice);
            }

            // The first time the player comes in with amber to spend: the Queen points at the table (Amber Sky).
            // Once ever (the lesson store remembers); a later visit says nothing.
            if (_table != null && SaveStore.Data != null && SaveStore.Data.amber > 0)
            {
                Lessons.Coach("amber", target: (RectTransform)_table.transform);
            }
        }

        private void ComingSoon() => Toast(UiStrings.ComingSoon);

        private void Toast(string text)
        {
            UiScreenHost host = _room.Screen.Host;
            if (host != null)
            {
                host.Toast(text);
            }
        }
    }
}
