using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace SectManagerMod;

[HarmonyPatch(typeof(AreaUnitController), nameof(AreaUnitController.OnClick))]
internal static class RoadUpgradeTrace_AreaUnitClickPatch
{
    private static void Prefix(AreaUnitController __instance)
    {
        RoadUpgradeLearningService.RecordRoadTileClick(__instance?.areaTileData);
    }
}

[HarmonyPatch(typeof(AreaBuildController), nameof(AreaBuildController.BuildChoiceButtonClicked))]
internal static class RoadUpgradeTrace_BuildChoicePatch
{
    private static void Prefix(AreaBuildController __instance, GameObject buttonClicked, ref RoadUpgradeLearningService.RoadButtonCaptureState? __state)
    {
        __state = RoadUpgradeLearningService.BeginChoiceCapture(__instance, buttonClicked);
    }

    private static void Postfix(RoadUpgradeLearningService.RoadButtonCaptureState? __state)
    {
        RoadUpgradeLearningService.FinishCapture(__state);
    }
}

[HarmonyPatch(typeof(AreaBuildController), nameof(AreaBuildController.BuildNewButtonClicked))]
internal static class RoadUpgradeTrace_BuildNewPatch
{
    private static void Prefix(AreaBuildController __instance, GameObject buttonClicked, ref RoadUpgradeLearningService.RoadButtonCaptureState? __state)
    {
        __state = RoadUpgradeLearningService.BeginNewCapture(__instance, buttonClicked);
    }

    private static void Postfix(RoadUpgradeLearningService.RoadButtonCaptureState? __state)
    {
        RoadUpgradeLearningService.FinishCapture(__state);
    }
}
