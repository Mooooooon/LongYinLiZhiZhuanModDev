using HarmonyLib;
using UnityEngine;

namespace ExpMultiplierMod;

[HarmonyPatch(typeof(Input), nameof(Input.GetMouseButton))]
public class InputBlockPatch
{
    public static void Postfix(int button, ref bool __result)
    {
        if (__result && Plugin.Instance.IsMouseOverWindow())
        {
            __result = false;
            return;
        }

        if (!__result && button == 0 && Plugin.Instance.IsMiddleMouseAutoClickHeld())
            __result = true;
    }
}

[HarmonyPatch(typeof(Input), nameof(Input.GetMouseButtonDown))]
public class InputBlockPatch_Down
{
    public static void Postfix(int button, ref bool __result)
    {
        if (__result && Plugin.Instance.IsMouseOverWindow())
        {
            __result = false;
            return;
        }

        if (!__result && button == 0 && Plugin.Instance.IsMiddleMouseAutoClickDown())
            __result = true;
    }
}

[HarmonyPatch(typeof(Input), nameof(Input.GetMouseButtonUp))]
public class InputBlockPatch_Up
{
    public static void Postfix(int button, ref bool __result)
    {
        if (__result && Plugin.Instance.IsMouseOverWindow())
        {
            __result = false;
            return;
        }

        if (!__result && button == 0 && Plugin.Instance.IsMiddleMouseAutoClickUp())
            __result = true;
    }
}
