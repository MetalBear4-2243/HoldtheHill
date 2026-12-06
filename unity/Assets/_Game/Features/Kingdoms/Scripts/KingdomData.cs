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

        [Header("Queen (96 px, shown in the HUD's queen corner; set by Build Queen Portraits)")]
        [SerializeField] private QueenClip _queenIdle;
        [SerializeField] private QueenClip _queenTalk;
        [SerializeField] private QueenClip _queenHurt;

        public string Id => _id;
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

        /// <summary>Builder only: the kingdom's tower art.</summary>
        public void SetTowerArtForBuilder(KingdomTowerArt towerArt)
        {
            _towerArt = towerArt;
        }
#endif
    }
}
