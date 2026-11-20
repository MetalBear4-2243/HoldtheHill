using HoldTheHill.Features.UI;
using Nilly.GameUiKit.UGui;
using UnityEngine;

namespace HoldTheHill.Features.Home
{
    /// <summary>
    /// The Queen's Chamber: three stations for the later projects (throne = kingdom, nursery = brood,
    /// table = upgrades). For now each shows the kit toast "Coming soon".
    /// </summary>
    [RequireComponent(typeof(NestRoomScreen))]
    public class QueensChamber : MonoBehaviour
    {
        [SerializeField] private UiButton _throne;
        [SerializeField] private UiButton _nursery;
        [SerializeField] private UiButton _table;

        private NestRoomScreen _room;

        /// <summary>Kingdom station.</summary>
        public UiButton Throne => _throne;

        /// <summary>Brood station.</summary>
        public UiButton Nursery => _nursery;

        /// <summary>Upgrades station.</summary>
        public UiButton Table => _table;

        private void Awake()
        {
            _room = GetComponent<NestRoomScreen>();
            if (_throne != null) _throne.Clicked.AddListener(ComingSoon);
            if (_nursery != null) _nursery.Clicked.AddListener(ComingSoon);
            if (_table != null) _table.Clicked.AddListener(ComingSoon);
        }

        private void ComingSoon()
        {
            UiScreenHost host = _room.Screen.Host;
            if (host != null)
            {
                host.Toast(UiStrings.ComingSoon);
            }
        }
    }
}
