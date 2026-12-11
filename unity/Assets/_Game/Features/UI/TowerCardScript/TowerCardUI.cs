//Adam Montgomery
//Gemini generated code
//10.22.2026

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.Tutorial;
using TMPro;

// Add the IPointerEnterHandler and IPointerExitHandler interfaces here
public class TowerCardUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public TowerData towerData;
    public TowerPlacer towerPlacer;
    public Image iconDisplay;
    public TextMeshProUGUI nameDisplay;
    public TextMeshProUGUI costDisplay;

    [Header("Selection")]
    [Tooltip("The card's background tint while its tower is picked (the ghost is out for it).")]
    public Color selectedTint = new Color(1f, 0.82f, 0.3f, 1f);

    [Header("Tooltip")]
    public GameObject tooltipPanel;
    public TextMeshProUGUI tooltipText;

    private Image _background;
    private Color _normalTint = Color.white;
    private bool _showingSelected;
    private int _shownCost = -1;
    private string _shownName;
    private float _tooltipHeight;

    // Locked (not taught yet in this Boot Camp level) and too dear (costs more Honeydew than is held), 12-08.
    // Both are drawn on the card itself with one label made the first time it is needed.
    [Header("Locked and too dear")]
    [Tooltip("The icon's tint while the tower costs more than the Honeydew held.")]
    public Color tooDearTint = new Color(1f, 1f, 1f, 0.4f);

    [Tooltip("The icon's tint while the tower is not taught yet.")]
    public Color lockedTint = new Color(0.22f, 0.2f, 0.18f, 0.9f);

    [Tooltip("The colour of the X over a card that is too dear, and of its cost.")]
    public Color tooDearMark = new Color(0.9f, 0.16f, 0.12f, 1f);

    private TextMeshProUGUI _stateMark;
    private Color _iconTint = Color.white;
    private Color _costTint = Color.white;
    private bool _tintsRead;
    private bool _locked;
    private bool _tooDear;
    private string _taughtIn;
    private string _lockedLine;
    private float _shakeUntil;
    private Vector3 _iconHome;

    /// <summary>True while this level shows the card but does not sell the tower yet.</summary>
    public bool Locked => _locked;

    /// <summary>True while the tower costs more Honeydew than the player holds.</summary>
    public bool TooDear => _tooDear;

    /// <summary>Raised when any card shakes its head at a click (too dear, or not taught yet). The refusal sound listens.</summary>
    public static event System.Action AnyRefused;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => AnyRefused = null;

    /// <summary>The name the hover box shows: the chosen kingdom's name for the tower, else its own (12-06).</summary>
    public string ShownName => string.IsNullOrEmpty(_shownName) && towerData != null ? towerData.towerName : _shownName;

    /// <summary>Sets the name the hover box and name label show (set by KingdomTowerCardIcon).</summary>
    public void SetShownName(string shownName)
    {
        _shownName = shownName;
        if (nameDisplay != null) nameDisplay.text = ShownName;
    }

    void Awake()
    {
        // The card's own background image, on the same object as this script.
        _background = GetComponent<Image>();
        if (_background != null)
        {
            _normalTint = _background.color;
        }

        // Ensure the tooltip is hidden when the card first spawns
        if (tooltipPanel != null) 
        {
            tooltipPanel.SetActive(false);
        }
    }

    // 1. The shop script calls this exactly when it spawns the card
    public void SetupCard(TowerData data)
    {
        towerData = data;
        
        // 2. Overwrite the default UI with the real data
        if (iconDisplay != null) iconDisplay.sprite = data.towerIcon;
        if (nameDisplay != null) nameDisplay.text = ShownName;
        if (costDisplay != null) costDisplay.text = TowerPlacer.BuildCost(data).ToString();
        _shownCost = TowerPlacer.BuildCost(data);
    }

    // The price changes while a free build token is held (Founding Swarm): the Ant card reads 0 until it is used.
    void RefreshCost()
    {
        if (costDisplay == null || towerData == null || towerPlacer == null)
        {
            return;
        }

        int cost = towerPlacer.CostNow(towerData);
        if (cost != _shownCost)
        {
            _shownCost = cost;
            costDisplay.text = cost.ToString();
        }
    }

    void Start()
    {
        // 2. Prefabs can't hold scene references, so we find the Placer dynamically
        if (towerPlacer == null)
        {
            towerPlacer = FindAnyObjectByType<TowerPlacer>();
        }

        // 3. Set up the click detection
        Button btn = GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick.AddListener(OnCardClicked);
        }
    }

    // The card is highlighted while its tower is the one in hand: picked from this card, by its
    // number key, or still in hand after a build. A placer read per card per frame, nothing more.
    void Update()
    {
        RefreshCost();
        RefreshState();
        bool selected = IsPicked();
        if (selected == _showingSelected)
        {
            return;
        }

        _showingSelected = selected;
        if (_background != null)
        {
            _background.color = selected ? selectedTint : _normalTint;
        }
    }

    /// <summary>True while the placer holds this card's tower, ready to build.</summary>
    public bool IsPicked()
    {
        return towerPlacer != null && towerData != null
            && towerPlacer.Selected.HasValue && towerPlacer.Selected.Value.Data == towerData;
    }

    // Picks this card's tower; clicking the card again puts it away. Neither works while paused.
    public void OnCardClicked()
    {
        if (towerPlacer == null || towerData == null || !towerPlacer.AcceptsInput)
        {
            return;
        }

        // Not taught yet, or too dear: the card shakes its head and nothing is picked.
        if (_locked || (_tooDear && !IsPicked()))
        {
            _shakeUntil = Time.unscaledTime + 0.25f;
            AnyRefused?.Invoke();
            if (_tooDear && !_locked)
            {
                Lessons.ShowOnce("too-dear");
            }

            return;
        }

        if (IsPicked())
        {
            towerPlacer.Select(-1);
        }
        else
        {
            towerPlacer.Select(towerData);
        }
    }

    // --- HOVER FUNCTIONALITY ---

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (tooltipPanel != null && tooltipText != null && towerData != null)
        {
            // The card shows only the tower and its cost (12-06), so the hover box names it first.
            tooltipText.text = _locked
                ? (string.IsNullOrEmpty(_lockedLine) ? LockedTooltipFor(ShownName, _taughtIn) : LockedTooltipWithLine(ShownName, _lockedLine))
                : TooltipFor(ShownName, towerData.towerDescription, towerData.name);
            tooltipPanel.SetActive(true);
            FitTooltip();
            TooltipOnTop();
        }
    }

    // The last card's box reaches over the right rail: it draws above the whole HUD (its own sorting
    // canvas, no raycaster), so the Next wave button never covers it.
    void TooltipOnTop()
    {
        if (_tooltipCanvas == null)
        {
            _tooltipCanvas = tooltipPanel.GetComponent<Canvas>();
            if (_tooltipCanvas == null)
            {
                _tooltipCanvas = tooltipPanel.AddComponent<Canvas>();
            }
        }

        _tooltipCanvas.overrideSorting = true;
        _tooltipCanvas.sortingOrder = HoldTheHill.Features.UI.HoverTipBox.TopSortingOrder;

        // And it stays on the screen: pushed left by whatever hangs over the right edge.
        if (!(tooltipPanel.transform is RectTransform box) || !(_tooltipCanvas.rootCanvas.transform is RectTransform root))
        {
            return;
        }

        if (!_tooltipHomeKnown)
        {
            _tooltipHome = box.anchoredPosition;
            _tooltipHomeKnown = true;
        }

        box.anchoredPosition = _tooltipHome;
        box.GetWorldCorners(s_corners);
        float right = root.InverseTransformPoint(s_corners[2]).x;
        float left = root.InverseTransformPoint(s_corners[0]).x;
        float shift = TooltipShift(left, right, root.rect.xMin, root.rect.xMax);
        // A tall box (four lines in a wide font) must not leave the top of the screen either.
        float top = root.InverseTransformPoint(s_corners[2]).y;
        float drop = top > root.rect.yMax - 4f ? root.rect.yMax - 4f - top : 0f;
        if (shift != 0f || drop != 0f)
        {
            float perUnit = box.lossyScale.x != 0f ? root.lossyScale.x / box.lossyScale.x : 1f;
            box.anchoredPosition = _tooltipHome + new Vector2(shift * perUnit, drop * perUnit);
        }
    }

    /// <summary>How far to slide a box (left negative) so it lies between the screen's edges, with a 4 unit margin.</summary>
    public static float TooltipShift(float left, float right, float screenLeft, float screenRight)
    {
        if (right > screenRight - 4f)
        {
            return screenRight - 4f - right;
        }

        return left < screenLeft + 4f ? screenLeft + 4f - left : 0f;
    }

    static readonly Vector3[] s_corners = new Vector3[4];
    Vector2 _tooltipHome;
    bool _tooltipHomeKnown;

    Canvas _tooltipCanvas;

    // The box grows up to fit its text, in every look (FX4 12-10). The text had auto-sizing on, and that fought
    // the fit: a taller box let the text grow a size again, and its last line spilled out under the box (Army's
    // locked sixth card). So the text keeps one size, its smallest, and the box takes the height that text needs.
    void FitTooltip()
    {
        if (!(tooltipPanel.transform is RectTransform box))
        {
            return;
        }

        if (_tooltipHeight <= 0f)
        {
            _tooltipHeight = box.sizeDelta.y;
            _tooltipFontSize = tooltipText.enableAutoSizing ? tooltipText.fontSizeMin : tooltipText.fontSize;
        }

        tooltipText.enableAutoSizing = false;
        tooltipText.fontSize = _tooltipFontSize;
        RectTransform textRect = tooltipText.rectTransform;
        float width = box.sizeDelta.x + textRect.sizeDelta.x;
        float textHeight = tooltipText.GetPreferredValues(tooltipText.text, width, 0f).y;
        box.sizeDelta = new Vector2(box.sizeDelta.x, TooltipHeight(_tooltipHeight, textHeight, -textRect.sizeDelta.y));
        tooltipText.ForceMeshUpdate();
    }

    float _tooltipFontSize;

    /// <summary>
    /// How tall the hover box is: its own height, or the text's height plus the space the box keeps above and
    /// below the text when that is more. Whole units, rounded up.
    /// </summary>
    public static float TooltipHeight(float ownHeight, float textHeight, float padding)
    {
        return Mathf.Max(ownHeight, Mathf.Ceil(textHeight + Mathf.Max(0f, padding)));
    }

    /// <summary>The hover box text: the tower's name as a bigger bold first line, then its description.</summary>
    public static string TooltipFor(TowerData data)
    {
        if (data == null)
        {
            return string.Empty;
        }

        return TooltipFor(data.towerName, data.towerDescription);
    }

    /// <summary>The hover box text for a tower called <paramref name="towerName"/>.</summary>
    public static string TooltipFor(string towerName, string description)
    {
        string name = $"<size=120%><b>{towerName}</b></size>";
        return string.IsNullOrEmpty(description) ? name : name + "\n" + description;
    }

    /// <summary>
    /// The hover box text with the tower's role after its name and whether it hits flyers as a last
    /// line, both from <see cref="LessonStrings"/> by the tower asset's name (12-08).
    /// </summary>
    public static string TooltipFor(string towerName, string description, string towerAssetName)
    {
        string role = LessonStrings.TowerRole(towerAssetName);
        string flyers = LessonStrings.TowerFlyers(towerAssetName);
        string name = string.IsNullOrEmpty(role)
            ? $"<size=120%><b>{towerName}</b></size>"
            : $"<size=120%><b>{towerName}</b></size>  <i>{role}</i>";
        string text = string.IsNullOrEmpty(description) ? name : name + "\n" + description;
        return string.IsNullOrEmpty(flyers) ? text : text + "\n" + flyers;
    }

    /// <summary>The hover box text for a card that is not taught yet.</summary>
    public static string LockedTooltipFor(string towerName, string taughtIn)
    {
        string name = $"<size=120%><b>{towerName}</b></size>  <i>{LessonStrings.LockedTag}</i>";
        return string.IsNullOrEmpty(taughtIn) ? name : name + "\n" + string.Format(LessonStrings.LockedFormat, taughtIn);
    }

    /// <summary>The hover box text for a card the run keeps closed, with the line that says how to open it.</summary>
    public static string LockedTooltipWithLine(string towerName, string line)
    {
        string name = $"<size=120%><b>{towerName}</b></size>  <i>{LessonStrings.LockedTag}</i>";
        return string.IsNullOrEmpty(line) ? name : name + "\n" + line;
    }

    // Reads whether the card is locked or too dear and redraws it when that changes: a list walk of
    // a few entries and a wallet read per card per frame, nothing allocated.
    void RefreshState()
    {
        if (towerData == null)
        {
            return;
        }

        TutorialRunner runner = TutorialRunner.Current;
        string taughtIn = null;
        bool locked = runner != null && runner.IsLocked(towerData, out taughtIn);

        // The run's gate: a kingdom tower no Boot Camp win has banked yet (its line says which lesson to win).
        string lockedLine = null;
        if (!locked && TowerGate.IsTowerLocked(towerData.Id, out lockedLine))
        {
            locked = true;
        }

        _lockedLine = lockedLine;
        bool tooDear = !locked && towerPlacer != null && towerPlacer.Wallet != null && towerPlacer.Wallet.Honeydew != null
            && towerPlacer.CostNow(towerData) > towerPlacer.Wallet.Honeydew.Amount;

        // Reduce Motion (Settings) keeps the card still; the red cost and the refusal sound still tell.
        if (iconDisplay != null && Time.unscaledTime < _shakeUntil && !HoldTheHill.Features.GameFeel.MotionSetting.Reduced)
        {
            float swing = Mathf.Sin(Time.unscaledTime * 60f) * 5f;
            iconDisplay.rectTransform.localPosition = _iconHome + new Vector3(swing, 0f, 0f);
        }
        else if (iconDisplay != null && _tintsRead && iconDisplay.rectTransform.localPosition != _iconHome)
        {
            iconDisplay.rectTransform.localPosition = _iconHome;
        }

        if (locked == _locked && tooDear == _tooDear && _tintsRead)
        {
            return;
        }

        if (!_tintsRead)
        {
            _tintsRead = true;
            if (iconDisplay != null)
            {
                _iconTint = iconDisplay.color;
                _iconHome = iconDisplay.rectTransform.localPosition;
            }

            if (costDisplay != null)
            {
                _costTint = costDisplay.color;
            }
        }

        _locked = locked;
        _tooDear = tooDear;
        _taughtIn = taughtIn;

        if (iconDisplay != null)
        {
            iconDisplay.color = locked ? lockedTint : tooDear ? tooDearTint : _iconTint;
        }

        if (costDisplay != null)
        {
            costDisplay.color = tooDear ? tooDearMark : _costTint;
            costDisplay.enabled = !locked;
        }

        // Too dear shows as dimmed art and a red cost only; the big X on top made four signals at once
        // (visual critique 12-08). Locked keeps its word, bigger and outlined so it reads on any card.
        if (locked)
        {
            TextMeshProUGUI mark = EnsureStateMark();
            if (mark != null)
            {
                mark.text = LessonStrings.LockedTag;
                mark.color = Color.white;
                mark.fontSize = 22f;
                mark.outlineWidth = 0.25f;
                mark.outlineColor = new Color32(20, 16, 12, 255);
                mark.gameObject.SetActive(true);
            }
        }
        else if (_stateMark != null)
        {
            _stateMark.gameObject.SetActive(false);
        }
    }

    // The label over the card for LOCKED and the red X; it uses the cost label's font and takes no clicks.
    TextMeshProUGUI EnsureStateMark()
    {
        if (_stateMark != null)
        {
            return _stateMark;
        }

        GameObject markObject = new GameObject("State Mark", typeof(RectTransform));
        RectTransform rect = (RectTransform)markObject.transform;
        rect.SetParent(transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        _stateMark = markObject.AddComponent<TextMeshProUGUI>();
        _stateMark.alignment = TextAlignmentOptions.Center;
        _stateMark.fontStyle = FontStyles.Bold;
        _stateMark.raycastTarget = false;
        _stateMark.textWrappingMode = TextWrappingModes.NoWrap;
        if (costDisplay != null)
        {
            _stateMark.font = costDisplay.font;
        }

        return _stateMark;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (tooltipPanel != null)
        {
            tooltipPanel.SetActive(false);
        }
    }
}