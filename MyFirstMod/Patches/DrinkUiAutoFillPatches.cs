using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace ExpMultiplierMod;

[HarmonyPatch(typeof(DrinkUIController), nameof(DrinkUIController.FixedUpdate))]
internal static class DrinkUiAutoFillEnemyPatch
{
    private const float FillTolerance = 0.001f;
    private const float FullCupFillAmount = 1f;

    private static void Postfix(DrinkUIController __instance)
    {
        if (!Plugin.Instance.AutoFillDrinkToTen.Value)
            return;

        if (__instance == null || __instance.drinkUIPanel == null || !__instance.drinkUIPanel.activeInHierarchy)
            return;

        if (__instance.drinkState != DrinkState.PlayerPour)
            return;

        float targetFill = FullCupFillAmount;
        if (__instance.enemyFillAmount >= targetFill - FillTolerance)
            return;

        __instance.SetEnemyFillAmount(targetFill);
    }
}
