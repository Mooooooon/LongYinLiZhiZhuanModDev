using HarmonyLib;
using UnityEngine;

namespace ExpMultiplierMod;

[HarmonyPatch(typeof(Input), nameof(Input.GetMouseButton))]
public class InputBlockPatch
{
    public static void Postfix(ref bool __result)
    {
        if (__result && Plugin.Instance.IsMouseOverWindow())
            __result = false;
    }
}

[HarmonyPatch(typeof(Input), nameof(Input.GetMouseButtonDown))]
public class InputBlockPatch_Down
{
    public static void Postfix(ref bool __result)
    {
        if (__result && Plugin.Instance.IsMouseOverWindow())
            __result = false;
    }
}

[HarmonyPatch(typeof(Input), nameof(Input.GetMouseButtonUp))]
public class InputBlockPatch_Up
{
    public static void Postfix(ref bool __result)
    {
        if (__result && Plugin.Instance.IsMouseOverWindow())
            __result = false;
    }
}
