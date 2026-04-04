using HarmonyLib;
using Il2Cpp;

namespace ExpMultiplierMod;

internal static class ExpRatePatchHelper
{
    public static bool ShouldApplyPlayerBattleExp(HeroData? hero)
    {
        if (hero == null)
            return false;

        var battleController = BattleController.Instance;
        var playerBattleUnit = battleController?.playerBattleUnit;
        var playerHero = playerBattleUnit?.heroData;
        return playerHero != null && hero.heroID == playerHero.heroID;
    }
}

public class StudyFightExpPatch
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(StudyAttackSkillController), nameof(StudyAttackSkillController.FinishStudyFightSkill))]
    public static void Postfix(StudyAttackSkillController __instance)
    {
        if (__instance != null)
            __instance.totalExp *= Plugin.Instance.PracticalExpRateValue;
    }
}

public class StudyUniqueExpPatch
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(StudyUniqueSkillController), nameof(StudyUniqueSkillController.FinishStudyUniqueSkill))]
    public static void Postfix(StudyUniqueSkillController __instance)
    {
        if (__instance != null)
            __instance.totalExp *= Plugin.Instance.PracticalExpRateValue;
    }
}

public class StudyInternalExpPatch
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(StudyInternalSkillController), nameof(StudyInternalSkillController.FinishStudyInternalSkill))]
    public static void Postfix(StudyInternalSkillController __instance)
    {
        if (__instance != null)
            __instance.totalExp *= Plugin.Instance.PracticalExpRateValue;
    }
}

public class StudyDodgeExpPatch
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(StudyDodgeSkillController), nameof(StudyDodgeSkillController.FinishStudyDodgeSkill))]
    public static void Postfix(StudyDodgeSkillController __instance)
    {
        if (__instance != null)
            __instance.totalExp *= Plugin.Instance.PracticalExpRateValue;
    }
}

public class ReadBookExpPatch
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(ReadBookController), nameof(ReadBookController.FinishRead))]
    public static void Prefix(ReadBookController __instance)
    {
        if (__instance != null)
            __instance.totalExp *= Plugin.Instance.TheoryExpRate.Value;
    }
}

public class LivingSkillExpPatch
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(HeroData), nameof(HeroData.ChangeLivingSkillExp))]
    public static bool Prefix(HeroData __instance, int id, ref float num, bool showText)
    {
        if (__instance != null && num > 0 && Plugin.Instance.LivingSkillExpRate.Value > 0)
            num *= Plugin.Instance.LivingSkillExpRate.Value;
        return true;
    }
}

public class BattleSkillExpPatch
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(HeroData), nameof(HeroData.BattleChangeSkillFightExp))]
    public static bool Prefix(HeroData __instance, ref float num)
    {
        if (num > 0 && Plugin.Instance.PracticalExpRateValue > 0 && ExpRatePatchHelper.ShouldApplyPlayerBattleExp(__instance))
            num *= Plugin.Instance.PracticalExpRateValue;
        return true;
    }
}

public class AddSkillExpPatch
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(HeroData), nameof(HeroData.AddSkillFightExp))]
    public static bool Prefix(HeroData __instance, ref float num)
    {
        if (num > 0 && Plugin.Instance.PracticalExpRateValue > 0 && ExpRatePatchHelper.ShouldApplyPlayerBattleExp(__instance))
            num *= Plugin.Instance.PracticalExpRateValue;
        return true;
    }
}
