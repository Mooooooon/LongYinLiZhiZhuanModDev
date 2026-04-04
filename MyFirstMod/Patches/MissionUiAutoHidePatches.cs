using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace ExpMultiplierMod;

internal static class MissionUiAutoHideHelper
{
    public static void HideMissionWindow()
    {
        if (!Plugin.Instance.AutoHideMissionUi.Value)
            return;

        var missionUi = MissionUIController.Instance;
        if (missionUi == null)
            return;

        missionUi.ShowMissionUI(false);
    }
}

[HarmonyPatch]
internal static class HideMissionUiWhenBuildingOpensPatch
{
    private static MethodBase? TargetMethod()
    {
        return AccessTools.Method(typeof(BuildingUIController), "ShowBuildingUI", new[] { typeof(AreaBuildingData), typeof(Vector3) });
    }

    private static void Prefix()
    {
        MissionUiAutoHideHelper.HideMissionWindow();
    }
}

[HarmonyPatch]
internal static class HideMissionUiWhenDialogueOpensPatch
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        var plotControllerType = typeof(PlotController);
        foreach (MethodInfo method in AccessTools.GetDeclaredMethods(plotControllerType))
        {
            if (method.Name is "HeroTalk" or "ShowPlot" or "ShowSinglePlot" or "ChatWithNPC" or "FreeChatWithNPC" or "StartTalkMob")
                yield return method;
        }
    }

    private static void Prefix()
    {
        MissionUiAutoHideHelper.HideMissionWindow();
    }
}
