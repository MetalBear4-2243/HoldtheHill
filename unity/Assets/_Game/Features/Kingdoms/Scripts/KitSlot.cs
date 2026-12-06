namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// The pieces of a kingdom UI kit, one per art file (Art/&lt;kingdom&gt;/ui/&lt;piece&gt;.png). The art file name is
    /// the slot name in snake_case (ButtonNormal = button_normal). The order is the kit asset's storage order:
    /// add new slots at the end only, or every kit asset needs a rebuild.
    /// </summary>
    public enum KitSlot
    {
        Arrow,
        ArrowHover,
        Banner,
        BarHealthFill,
        BarHealthFrame,
        BarWaveFill,
        BarWaveFrame,
        ButtonDisabled,
        ButtonHover,
        ButtonNormal,
        ButtonPressed,
        CardHover,
        CardLocked,
        CardNormal,
        CardSelected,
        Dialog,
        Divider,
        FocusRing,
        IconFrame,
        IconFrameSelected,
        NodeAvailable,
        NodeBought,
        NodeLink,
        NodeLocked,
        Panel,
        ResourcePlate,
        SliderFill,
        SliderHandle,
        SliderHandleHover,
        SlotEmpty,
        SlotHover,
        SlotOccupied,
        TabActive,
        TabHover,
        TabInactive,
        Toast,
        ToggleBox,
        ToggleBoxHover,
        ToggleCheck,
        Tooltip,
        UpgradePanel,
        Well,
    }
}
