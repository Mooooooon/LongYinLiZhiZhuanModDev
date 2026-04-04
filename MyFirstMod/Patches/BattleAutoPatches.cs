using System.Collections;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using UnityEngine;

namespace ExpMultiplierMod;

internal static class BattleAutoEnableHelper
{
    private const float MaxWaitSeconds = 10f;
    private static int _battleSequence;

    public static void QueueEnable(BattleController? battleController)
    {
        if (battleController == null)
            return;

        int battleSequence = ++_battleSequence;
        MelonCoroutines.Start(EnableAllAutoWhenReady(battleController, battleSequence));
    }

    public static void Reset()
    {
        _battleSequence++;
    }

    private static IEnumerator EnableAllAutoWhenReady(BattleController battleController, int battleSequence)
    {
        float deadline = Time.realtimeSinceStartup + MaxWaitSeconds;
        while (battleSequence == _battleSequence && battleController != null)
        {
            if (!Plugin.Instance.AutoEnableAllBattleAuto.Value)
                yield break;

            if (battleController.battleState == BattleState.Fighting && battleController.nowActiveUnit != null)
            {
                ApplyAllAuto(battleController);
                yield break;
            }

            if (Time.realtimeSinceStartup >= deadline)
                yield break;

            yield return null;
        }
    }

    private static void ApplyAllAuto(BattleController battleController)
    {
        battleController.SetAllAuto(true);

        var aiMenu = BattleAiMenuController.Instance;
        aiMenu?.AllAutoButtonClicked();

        var teams = battleController.teams;
        if (teams != null)
        {
            foreach (BattleTeam? team in teams)
            {
                var battleUnits = team?.battleUnits;
                if (battleUnits == null)
                    continue;

                foreach (BattleUnit? battleUnit in battleUnits)
                    ApplyUnitAuto(battleUnit);
            }
        }

        ApplyUnitAuto(battleController.nowActiveUnit);
        battleController.RefreshAutoSettingPanel();
    }

    private static void ApplyUnitAuto(BattleUnit? battleUnit)
    {
        if (battleUnit == null)
            return;

        battleUnit.autoFight = true;
        battleUnit.ChangeAutoType(true);
    }
}

[HarmonyPatch(typeof(BattleController), nameof(BattleController.StartBattleButtonClicked))]
internal static class BattleStartButtonAutoEnablePatch
{
    private static void Postfix(BattleController __instance)
    {
        if (!Plugin.Instance.AutoEnableAllBattleAuto.Value)
            return;

        BattleAutoEnableHelper.QueueEnable(__instance);
    }
}

[HarmonyPatch(typeof(BattleController), "StartBattle")]
internal static class BattleStartAutoEnableAllAutoPatch
{
    private static void Postfix(BattleController __instance)
    {
        if (!Plugin.Instance.AutoEnableAllBattleAuto.Value)
            return;

        BattleAutoEnableHelper.QueueEnable(__instance);
    }
}

[HarmonyPatch(typeof(BattleController), nameof(BattleController.HeroEnterBattleField), new[] { typeof(HeroData), typeof(BattleTeam), typeof(GridUnitData) })]
internal static class BattleHeroEnterFieldAutoEnablePatch
{
    private static void Postfix(BattleController __instance)
    {
        if (!Plugin.Instance.AutoEnableAllBattleAuto.Value)
            return;

        BattleAutoEnableHelper.QueueEnable(__instance);
    }
}

[HarmonyPatch(typeof(BattleController), nameof(BattleController.HeroEnterBattleField), new[] { typeof(HeroData), typeof(BattleTeam), typeof(GridUnitData), typeof(int) })]
internal static class BattleHeroEnterFieldWithLayerAutoEnablePatch
{
    private static void Postfix(BattleController __instance)
    {
        if (!Plugin.Instance.AutoEnableAllBattleAuto.Value)
            return;

        BattleAutoEnableHelper.QueueEnable(__instance);
    }
}

[HarmonyPatch(typeof(BattleController), nameof(BattleController.BattleRealEnd))]
internal static class BattleAutoEnableResetPatch
{
    private static void Prefix()
    {
        BattleAutoEnableHelper.Reset();
    }
}
