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

        public string Id => _id;
        public KingdomUiKit UiKit => _uiKit;
        public string Trait => _trait;
        public Sprite Crest => _crest;
        public Sprite CrestSmall => _crestSmall;
        public Sprite Wordmark => _wordmark;

        /// <summary>The name from the catalogue, e.g. "Fire Ants".</summary>
        public string DisplayName => KingdomCatalogue.NameOf(_id);

        /// <summary>True when the catalogue opens it from the start.</summary>
        public bool IsStarter => KingdomCatalogue.TryFind(_id, out KingdomInfo info) && info.IsStarter;
    }
}
