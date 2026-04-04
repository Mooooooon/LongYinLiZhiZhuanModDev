using HarmonyLib;
using UnityEngine;

namespace SectManagerMod;

[HarmonyPatch(typeof(Input), nameof(Input.GetMouseButton))]
internal static class InputBlockPatch
{
    private static void Postfix(ref bool __result)
    {
        if (__result && Plugin.Instance.IsMouseOverWindow())
            __result = false;
    }
}

[HarmonyPatch(typeof(Input), nameof(Input.GetMouseButtonDown))]
internal static class InputBlockPatch_Down
{
    private static void Postfix(ref bool __result)
    {
        if (__result && Plugin.Instance.IsMouseOverWindow())
            __result = false;
    }
}

[HarmonyPatch(typeof(Input), nameof(Input.GetMouseButtonUp))]
internal static class InputBlockPatch_Up
{
    private static void Postfix(ref bool __result)
    {
        if (__result && Plugin.Instance.IsMouseOverWindow())
            __result = false;
    }
}

[HarmonyPatch(typeof(Input), nameof(Input.GetAxis))]
internal static class InputBlockPatch_Axis
{
    private static void Postfix(string axisName, ref float __result)
    {
        if (__result != 0f && axisName == "Mouse ScrollWheel" && Plugin.Instance.ShouldBlockScrollInput())
            __result = 0f;
    }
}

[HarmonyPatch(typeof(Input), nameof(Input.GetAxisRaw))]
internal static class InputBlockPatch_AxisRaw
{
    private static void Postfix(string axisName, ref float __result)
    {
        if (__result != 0f && axisName == "Mouse ScrollWheel" && Plugin.Instance.ShouldBlockScrollInput())
            __result = 0f;
    }
}

[HarmonyPatch(typeof(Input), "get_mouseScrollDelta")]
internal static class InputBlockPatch_ScrollDelta
{
    private static void Postfix(ref Vector2 __result)
    {
        if (__result != Vector2.zero && Plugin.Instance.ShouldBlockScrollInput())
            __result = Vector2.zero;
    }
}
