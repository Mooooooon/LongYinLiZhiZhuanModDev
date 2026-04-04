using Il2Cpp;
using MelonLoader;
using UnityEngine;

namespace ExpMultiplierMod;

public partial class Plugin
{
    private void DrawExploreSection(Rect rect)
    {
        DrawBorderedRect(rect, SectionFill, BorderColor);
        GUI.Label(new Rect(rect.x + 12f, rect.y + 8f, 220f, 26f), "<b>副本探索与便捷功能</b>", GetSectionTitleStyle());

        DrawUtilityToggleRow(
            new Rect(rect.x + 12f, rect.y + 40f, rect.width - 24f, 30f),
            "迷雾中显示终点",
            RevealExploreGoalInFog.Value,
            ToggleRevealExploreGoalInFog);
        DrawUtilityToggleRow(
            new Rect(rect.x + 12f, rect.y + 74f, rect.width - 24f, 30f),
            "自动斗酒倒十成",
            AutoFillDrinkToTen.Value,
            ToggleAutoFillDrinkToTen);
        DrawUtilityToggleRow(
            new Rect(rect.x + 12f, rect.y + 108f, rect.width - 24f, 30f),
            "自动隐藏任务栏",
            AutoHideMissionUi.Value,
            ToggleAutoHideMissionUi);
        DrawUtilityToggleRow(
            new Rect(rect.x + 12f, rect.y + 142f, rect.width - 24f, 30f),
            "自动开启全员自动",
            AutoEnableAllBattleAuto.Value,
            ToggleAutoEnableAllBattleAuto);
        DrawUtilityToggleRow(
            new Rect(rect.x + 12f, rect.y + 176f, rect.width - 24f, 30f),
            "轻功小游戏无受击",
            DisableQinggongMinigameHit.Value,
            ToggleDisableQinggongMinigameHit);
        DrawUtilityToggleRow(
            new Rect(rect.x + 12f, rect.y + 210f, rect.width - 24f, 30f),
            "默写自动续做（抄书暂禁）",
            AutoRepeatBookWriterWork.Value,
            ToggleAutoRepeatBookWriterWork);
    }

    private void DrawUtilityToggleRow(Rect rect, string title, bool enabled, Action toggleAction)
    {
        GUI.Label(new Rect(rect.x, rect.y + 3f, rect.width - 100f, 24f), $"{title}: {(enabled ? "已开启" : "已关闭")}", GetLabelStyle());
        string buttonText = enabled ? "关闭" : "开启";
        if (DrawFlatButton(new Rect(rect.xMax - 92f, rect.y, 92f, 30f), buttonText))
            toggleAction();
    }

    private void ToggleRevealExploreGoalInFog()
    {
        RevealExploreGoalInFog.Value = !RevealExploreGoalInFog.Value;
        _cat?.SaveToFile(false);

        if (RevealExploreGoalInFog.Value)
        {
            ExploreGoalRevealFeature.RevealFinalTile(ExploreController.Instance);
            ShowStatus("✅ 副本终点直显已开启");
        }
        else
        {
            ShowStatus("✅ 副本终点直显已关闭");
        }
    }

    private void ToggleAutoFillDrinkToTen()
    {
        AutoFillDrinkToTen.Value = !AutoFillDrinkToTen.Value;
        _cat?.SaveToFile(false);
        ShowStatus(AutoFillDrinkToTen.Value ? "✅ 自动斗酒倒十成已开启" : "✅ 自动斗酒倒十成已关闭");
    }

    private void ToggleAutoHideMissionUi()
    {
        AutoHideMissionUi.Value = !AutoHideMissionUi.Value;
        _cat?.SaveToFile(false);
        ShowStatus(AutoHideMissionUi.Value ? "✅ 自动隐藏任务栏已开启" : "✅ 自动隐藏任务栏已关闭");
    }

    private void ToggleAutoEnableAllBattleAuto()
    {
        AutoEnableAllBattleAuto.Value = !AutoEnableAllBattleAuto.Value;
        _cat?.SaveToFile(false);
        ShowStatus(AutoEnableAllBattleAuto.Value ? "✅ 入战自动开启全员自动战斗已开启" : "✅ 入战自动开启全员自动战斗已关闭");
    }

    private void ToggleDisableQinggongMinigameHit()
    {
        DisableQinggongMinigameHit.Value = !DisableQinggongMinigameHit.Value;
        _cat?.SaveToFile(false);
        ShowStatus(DisableQinggongMinigameHit.Value ? "✅ 轻功小游戏无受击已开启" : "✅ 轻功小游戏无受击已关闭");
    }

    private void ToggleAutoRepeatBookWriterWork()
    {
        AutoRepeatBookWriterWork.Value = !AutoRepeatBookWriterWork.Value;
        _cat?.SaveToFile(false);
        ShowStatus(AutoRepeatBookWriterWork.Value ? "✅ 默写自动续做已开启（抄书暂时禁用）" : "✅ 默写自动续做已关闭");
    }
}
