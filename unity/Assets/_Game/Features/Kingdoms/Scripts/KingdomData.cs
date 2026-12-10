using System;
using System.Collections.Generic;
using HoldTheHill.Features.Towers;
using UnityEngine;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// One ant kingdom's art and words for the menus: its crest, wordmark and trait line. The id
    /// matches a <see cref="KingdomCatalogue"/> entry, which holds the name and whether it is a
    /// starter. Made by Tools > Hold the Hill > Kingdoms > Build Kingdom Data from the UI kit art.
    /// </summary>
    [CreateAssetMenu(menuName = "Hold the Hill/Kingdoms/Kingdom Data", fileName = "Kingdom_")]
    public class KingdomData : ScriptableObject
    {
        /// <summary>
        /// One tower of a kingdom's roster: the shop data, the prefab it builds, which of the kingdom's eight
        /// art classes it wears and what the kingdom calls it. No tower is in two kingdoms (the roster rule test).
        /// </summary>
        [Serializable]
        public struct TowerRow
        {
            [Tooltip("The shop card's data; its Honeydew cost is what the player pays.")]
            public TowerData Data;

            [Tooltip("The tower prefab built for that card.")]
            public Tower Prefab;

            [Tooltip("The kingdom art class the tower wears (tank, sniper, assassin, alchemist, artificer, monk, knight, cleric).")]
            public string ArtClass;

            [Tooltip("What this kingdom calls the tower, e.g. Ember Guard. The same as the art entry's name.")]
            public string DisplayName;
        }

        [Tooltip("The KingdomCatalogue id, e.g. fire.")]
        [SerializeField] private string _id;

        [Tooltip("One line on how the kingdom fights, shown once it is open.")]
        [SerializeField, TextArea(2, 4)] private string _trait;

        [Tooltip("The 32 px crest from the kingdom's UI kit.")]
        [SerializeField] private Sprite _crest;

        [Tooltip("The 16 px crest, for the HUD.")]
        [SerializeField] private Sprite _crestSmall;

        [Tooltip("The 200x40 wordmark (first frame) from the kingdom's UI kit.")]
        [SerializeField] private Sprite _wordmark;

        [Tooltip("The kingdom's UI kit (pieces and fonts) the battle UI wears once it is chosen. Set by Build UI Kits.")]
        [SerializeField] private KingdomUiKit _uiKit;

        [Tooltip("The kingdom's towers: what each tower looks like on the map and its shop card once this kingdom is chosen. Set by Build Tower Art.")]
        [SerializeField] private KingdomTowerArt _towerArt;

        [Header("Roster")]
        [Tooltip("The towers this kingdom fields, in number-key order (1 is the first). Only this kingdom has them. Empty: the level's own list is sold.")]
        [SerializeField] private List<TowerRow> _towerRoster = new List<TowerRow>();

        [Header("Queen (96 px, shown in the HUD's queen corner; set by Build Queen Portraits)")]
        [SerializeField] private QueenClip _queenIdle;
        [SerializeField] private QueenClip _queenTalk;
        [SerializeField] private QueenClip _queenHurt;

        public string Id => _id;

        /// <summary>The towers this kingdom fields, in number-key order. Empty for a kingdom with no roster of its own.</summary>
        public IReadOnlyList<TowerRow> TowerRoster => _towerRoster;

        /// <summary>The roster row of <paramref name="tower"/>, when this kingdom fields it.</summary>
        public bool TryFindRow(TowerData tower, out TowerRow row)
        {
            if (tower != null)
            {
                for (int i = 0; i < _towerRoster.Count; i++)
                {
                    if (_towerRoster[i].Data == tower)
                    {
                        row = _towerRoster[i];
                        return true;
                    }
                }
            }

            row = default;
            return false;
        }

        /// <summary>The roster as placer offers, in the same order: what a level sells when this kingdom leads.</summary>
        public List<TowerPlacer.Offer> RosterOffers()
        {
            var offers = new List<TowerPlacer.Offer>(_towerRoster.Count);
            for (int i = 0; i < _towerRoster.Count; i++)
            {
                offers.Add(new TowerPlacer.Offer { Data = _towerRoster[i].Data, Prefab = _towerRoster[i].Prefab });
            }

            return offers;
        }
        public QueenClip QueenIdle => _queenIdle;
        public QueenClip QueenTalk => _queenTalk;
        public QueenClip QueenHurt => _queenHurt;
        public KingdomUiKit UiKit => _uiKit;
        public KingdomTowerArt TowerArt => _towerArt;
        public string Trait => _trait;
        public Sprite Crest => _crest;
        public Sprite CrestSmall => _crestSmall;
        public Sprite Wordmark => _wordmark;

        /// <summary>The name from the catalogue, e.g. "Fire Ants".</summary>
        public string DisplayName => KingdomCatalogue.NameOf(_id);

        /// <summary>True when the catalogue opens it from the start.</summary>
        public bool IsStarter => KingdomCatalogue.TryFind(_id, out KingdomInfo info) && info.IsStarter;

#if UNITY_EDITOR
        /// <summary>Builder only: the queen's three animations.</summary>
        public void SetQueenForBuilder(QueenClip idle, QueenClip talk, QueenClip hurt)
        {
            _queenIdle = idle;
            _queenTalk = talk;
            _queenHurt = hurt;
        }

        /// <summary>Editor and tests only: the kingdom's roster.</summary>
        public void SetTowerRosterForBuilder(List<TowerRow> rows)
        {
            _towerRoster = rows ?? new List<TowerRow>();
        }

        /// <summary>Editor and tests only: the kingdom's id.</summary>
        public void SetIdForBuilder(string id)
        {
            _id = id;
        }

        /// <summary>Builder only: the kingdom's tower art.</summary>
        public void SetTowerArtForBuilder(KingdomTowerArt towerArt)
        {
            _towerArt = towerArt;
        }
#endif
    }
}
