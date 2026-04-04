using HarmonyLib;
using Il2Cpp;

namespace ExpMultiplierMod;

public class BreakthroughChoiceShownPatch
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(BreakThroughController), nameof(BreakThroughController.StartShowBreakChoice))]
    public static void Postfix()
    {
        RerollHandlers.MarkBreakthroughChoicesReady(true);
    }
}

public class BreakthroughChoiceConsumePatch
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(BreakThroughChoiceController), nameof(BreakThroughChoiceController.OnClick))]
    public static void Prefix()
    {
        RerollHandlers.MarkBreakthroughChoicesReady(false);
    }
}

public class BreakthroughChoiceResetBookPatch
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(BreakThroughController), nameof(BreakThroughController.BreakBookChoose))]
    public static void Prefix()
    {
        RerollHandlers.MarkBreakthroughChoicesReady(false);
    }
}

public class BreakthroughChoiceResetFoodPatch
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(BreakThroughController), nameof(BreakThroughController.BreakFoodChoose))]
    public static void Prefix()
    {
        RerollHandlers.MarkBreakthroughChoicesReady(false);
    }
}

public class BreakthroughChoiceResetMedPatch
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(BreakThroughController), nameof(BreakThroughController.BreakMedChoose))]
    public static void Prefix()
    {
        RerollHandlers.MarkBreakthroughChoicesReady(false);
    }
}
