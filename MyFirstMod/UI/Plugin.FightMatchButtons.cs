namespace ExpMultiplierMod;

public partial class Plugin
{
    private void DrawFightMatchRewardButton()
    {
        DrawFloatingActionButton(
            _fightMatchRewardButtonState,
            FightMatchRewardHandlers.IsFightMatchUiVisible(),
            GetFloatingButtonLabel("🏆 刷新赛事奖励", HotkeyAction.RefreshContext),
            RefreshFightMatchReward);
    }

    private void RefreshFightMatchReward()
    {
        FightMatchRewardHandlers.TryRefreshFightMatchReward(out var statusMsg);
        ShowStatus(statusMsg);
    }
}
