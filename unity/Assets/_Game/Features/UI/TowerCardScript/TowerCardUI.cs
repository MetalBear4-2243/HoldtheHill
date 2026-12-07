//Adam Montgomery
//Gemini generated code
//10.22.2026

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using HoldTheHill.Features.Towers;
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
            tooltipText.text = TooltipFor(ShownName, towerData.towerDescription);
            tooltipPanel.SetActive(true);
        }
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

    public void OnPointerExit(PointerEventData eventData)
    {
        if (tooltipPanel != null)
        {
            tooltipPanel.SetActive(false);
        }
    }
}