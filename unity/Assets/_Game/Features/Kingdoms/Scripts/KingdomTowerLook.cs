using System.Collections.Generic;
using HoldTheHill.Features.Towers;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// The one rule for which art a tower wears: its owner kingdom's (the kingdom whose roster fields it),
    /// once any kingdom leads; otherwise the plain brown set (Nilly 12-06: "plain brown ants ... nothing
    /// flashy"). The old prefab art is used only if even the plain set is missing.
    /// </summary>
    public static class KingdomTowerLook
    {
        /// <summary>
        /// Set while a siege is on: the towers on the map are the spellbound kingdom's defenders, so
        /// they wear this kingdom's art in place of the player's (<c>"moon"</c> or a kingdom with no art
        /// falls back to the plain set). Empty outside a siege. The siege's director sets and clears it.
        /// </summary>
        public static string DefenderOverrideId { get; set; } = "";

        /// <summary>True while towers wear a defender kingdom's art.</summary>
        public static bool DefenderOverrideOn => !string.IsNullOrEmpty(DefenderOverrideId);

        /// <summary>
        /// Set while a Boot Camp lesson is on: its teaser towers wear their own kingdom's art even though no
        /// kingdom leads yet (the mound and the UI stay plain). The run's offers listener sets and clears it.
        /// </summary>
        public static bool TeaserOn { get; private set; }

        /// <summary>Raised when <see cref="TeaserOn"/> changes, so cards already on screen redraw.</summary>
        public static event System.Action LookChanged;

        /// <summary>Turns the Boot Camp teaser look on or off.</summary>
        public static void SetTeaser(bool on)
        {
            if (TeaserOn == on)
            {
                return;
            }

            TeaserOn = on;
            LookChanged?.Invoke();
        }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            DefenderOverrideId = "";
            TeaserOn = false;
            LookChanged = null;
        }

        /// <summary>
        /// The player's own art for <paramref name="tower"/>, whatever the map's towers wear: the chosen
        /// kingdom's, else the plain set. The siege's walking ants and muster cards use it.
        /// </summary>
        public static KingdomTowerArt.Entry ForPlayer(KingdomRoster roster, TowerData tower)
        {
            if (roster == null || tower == null)
            {
                return null;
            }

            KingdomTowerArt.Entry chosen = ColonyGrowth.HasChosen ? For(roster.Find(ColonyGrowth.Chosen), tower) : null;
            return chosen ?? Usable(roster.PlainTowerArt, tower);
        }

        /// <summary>
        /// The art <paramref name="tower"/> wears on the map and on its card. A tower belongs to one kingdom
        /// (<see cref="OwnerOf"/>) and wears that kingdom's art, whoever leads: the player's own towers, a
        /// rival's siege defenders, a teaser tower of another kingdom. A tower no kingdom fields wears the
        /// leading kingdom's art for it. With no kingdom leading (Boot Camp, the Moon's siege) every tower
        /// wears the plain set.
        /// </summary>
        public static KingdomTowerArt.Entry ForChosen(KingdomRoster roster, TowerData tower)
        {
            if (roster == null || tower == null)
            {
                return null;
            }

            string leadId = DefenderOverrideOn ? DefenderOverrideId : ColonyGrowth.HasChosen ? ColonyGrowth.Chosen : null;
            KingdomData lead = string.IsNullOrEmpty(leadId) ? null : roster.Find(leadId);
            if (lead == null)
            {
                return TeaserOn ? ForOwner(roster, tower) ?? ForPlain(roster, tower) : ForPlain(roster, tower);
            }

            return ForOwner(roster, tower) ?? For(lead, tower) ?? ForPlain(roster, tower);
        }

        /// <summary>The kingdom whose roster fields <paramref name="tower"/>, or null when none does.</summary>
        public static KingdomData OwnerOf(KingdomRoster roster, TowerData tower)
        {
            return TryFindOwner(roster, tower, out KingdomData owner, out _) ? owner : null;
        }

        /// <summary>The kingdom that fields <paramref name="tower"/> and its roster row there.</summary>
        public static bool TryFindOwner(KingdomRoster roster, TowerData tower, out KingdomData owner, out KingdomData.TowerRow row)
        {
            if (roster != null && tower != null)
            {
                IReadOnlyList<KingdomData> kingdoms = roster.Kingdoms;
                for (int i = 0; i < kingdoms.Count; i++)
                {
                    if (kingdoms[i] != null && kingdoms[i].TryFindRow(tower, out row))
                    {
                        owner = kingdoms[i];
                        return true;
                    }
                }
            }

            owner = null;
            row = default;
            return false;
        }

        /// <summary>
        /// <paramref name="tower"/> in its owner kingdom's art: the owner's art of the roster row's class.
        /// Null when no kingdom fields the tower or the owner has no art of that class.
        /// </summary>
        public static KingdomTowerArt.Entry ForOwner(KingdomRoster roster, TowerData tower)
        {
            if (!TryFindOwner(roster, tower, out KingdomData owner, out KingdomData.TowerRow row) || owner.TowerArt == null)
            {
                return null;
            }

            return Usable(owner.TowerArt.FindClass(row.ArtClass));
        }

        /// <summary>
        /// The plain brown art for <paramref name="tower"/>: its own entry, or for a tower the plain set
        /// does not list (a kingdom's new tower) the plain art of its roster row's class.
        /// </summary>
        public static KingdomTowerArt.Entry ForPlain(KingdomRoster roster, TowerData tower)
        {
            if (roster == null || tower == null || roster.PlainTowerArt == null)
            {
                return null;
            }

            KingdomTowerArt.Entry own = Usable(roster.PlainTowerArt, tower);
            if (own != null)
            {
                return own;
            }

            return TryFindOwner(roster, tower, out _, out KingdomData.TowerRow row)
                ? Usable(roster.PlainTowerArt.FindClass(row.ArtClass))
                : null;
        }

        /// <summary>The tower art set in use: the chosen kingdom's, else the plain set (may be null).</summary>
        public static KingdomTowerArt SetForChosen(KingdomRoster roster)
        {
            if (roster == null)
            {
                return null;
            }

            KingdomData kingdom = DefenderOverrideOn
                ? roster.Find(DefenderOverrideId)
                : ColonyGrowth.HasChosen ? roster.Find(ColonyGrowth.Chosen) : null;
            return kingdom != null && kingdom.TowerArt != null ? kingdom.TowerArt : roster.PlainTowerArt;
        }

        /// <summary>The name to show for <paramref name="tower"/>: the chosen kingdom's, else the tower's own.</summary>
        public static string NameForChosen(KingdomRoster roster, TowerData tower)
        {
            return NameFor(ForChosen(roster, tower), tower);
        }

        /// <summary><paramref name="entry"/>'s name for the tower, or the tower's own name when it has none (the plain set).</summary>
        public static string NameFor(KingdomTowerArt.Entry entry, TowerData tower)
        {
            if (entry != null && !string.IsNullOrEmpty(entry.DisplayName))
            {
                return entry.DisplayName;
            }

            return tower != null ? tower.towerName : string.Empty;
        }

        /// <summary>
        /// The name a card shows: the kingdom's name with the tower's own after it, "Flare Stinger (Bullet Ant)", so
        /// the Queen's lessons and hints, which use the plain names, still point at it. The plain set: the plain name.
        /// </summary>
        public static string CardNameFor(KingdomTowerArt.Entry entry, TowerData tower)
        {
            string shown = NameFor(entry, tower);
            string plain = tower != null ? tower.towerName : string.Empty;
            return string.IsNullOrEmpty(plain) || shown == plain ? shown : $"{shown} ({plain})";
        }

        /// <summary><paramref name="kingdom"/>'s art for <paramref name="tower"/>, or null.</summary>
        public static KingdomTowerArt.Entry For(KingdomData kingdom, TowerData tower)
        {
            return kingdom != null ? Usable(kingdom.TowerArt, tower) : null;
        }

        private static KingdomTowerArt.Entry Usable(KingdomTowerArt art, TowerData tower)
        {
            if (art == null)
            {
                return null;
            }

            return Usable(art.Find(tower));
        }

        private static KingdomTowerArt.Entry Usable(KingdomTowerArt.Entry entry)
        {
            return entry != null && entry.Idle != null && entry.Idle.Length > 0 ? entry : null;
        }
    }
}
