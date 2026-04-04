using HarmonyLib;
using Il2Cpp;

namespace ExpMultiplierMod;

public class ExplorePanelShowFinalPatch
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(ExploreController), nameof(ExploreController.GenerateExplorePanel))]
    public static void Postfix(ExploreController __instance, ExplorePanelData __0)
    {
        if (__0 != null)
            __0.showFinal = true;

        ExploreGoalRevealFeature.RevealFinalTile(__instance);
    }
}

public class ExploreMapGoalRevealPatch
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(ExploreController), nameof(ExploreController.GenerateExploreMap))]
    public static void Postfix(ExploreController __instance)
    {
        ExploreGoalRevealFeature.RevealFinalTile(__instance);
    }
}

public class ExploreMoveGoalRevealPatch
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(ExploreController), nameof(ExploreController.ManagePlayerAroundGrid))]
    public static void Postfix(ExploreController __instance)
    {
        ExploreGoalRevealFeature.RevealFinalTile(__instance);
    }
}
