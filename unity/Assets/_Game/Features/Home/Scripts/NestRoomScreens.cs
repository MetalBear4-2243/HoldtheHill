using UnityEngine;

namespace HoldTheHill.Features.Home
{
    /// <summary>
    /// The four room close-ups of Home, by <see cref="NestRoom"/>: how the nest (and tests) find the screen a room
    /// opens. On the kit canvas; the Home builder fills it.
    /// </summary>
    public class NestRoomScreens : MonoBehaviour
    {
        [Tooltip("One room screen per NestRoom; order does not matter.")]
        [SerializeField] private NestRoomScreen[] _screens = new NestRoomScreen[0];

        /// <summary>The close-up of a room, or null if Home has none for it.</summary>
        public NestRoomScreen Get(NestRoom room)
        {
            foreach (NestRoomScreen screen in _screens)
            {
                if (screen != null && screen.Room == room)
                {
                    return screen;
                }
            }
            return null;
        }
    }
}
