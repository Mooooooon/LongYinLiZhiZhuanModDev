using UnityEngine;

namespace ExpMultiplierMod;

public partial class Plugin
{
    private void DrawRerollFloatingButtons()
    {
        DrawBreakthroughRerollButton();
        DrawForgeRerollButton();
        DrawFightMatchRewardButton();
    }

    private void DrawBreakthroughRerollButton()
    {
        DrawFloatingActionButton(_breakthroughButtonState, RerollHandlers.IsBreakthroughUiVisible(), GetFloatingButtonLabel("🎲 突破重ROLL", HotkeyAction.RefreshContext), AutoRerollBreakthrough);
    }

    private void DrawForgeRerollButton()
    {
        DrawFloatingActionButton(_forgeButtonState, RerollHandlers.IsForgeEquipUiVisible(), GetFloatingButtonLabel(RerollHandlers.GetCraftRerollButtonTitle(), HotkeyAction.RefreshContext), AutoRerollForgeEquipment);
    }

    private void AutoRerollBreakthrough()
    {
        RerollHandlers.TryRerollBreakthrough(out var statusMsg);
        ShowStatus(statusMsg);
    }

    private void AutoRerollForgeEquipment()
    {
        RerollHandlers.TryRerollForgeEquipment(out var statusMsg);
        ShowStatus(statusMsg);
    }
}
