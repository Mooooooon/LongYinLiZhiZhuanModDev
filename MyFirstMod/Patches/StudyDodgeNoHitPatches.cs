using System.Reflection;
using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace ExpMultiplierMod;

[HarmonyPatch(typeof(StudyDodgePlayer), nameof(StudyDodgePlayer.OnHit))]
internal static class StudyDodgeNoHitPatch
{
    private static bool Prefix(GameObject hitObj)
    {
        return !Plugin.Instance.DisableQinggongMinigameHit.Value;
    }
}
