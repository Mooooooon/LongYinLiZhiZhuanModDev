using HarmonyLib;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(SectManagerMod.Plugin), "门派管家", "0.2.1", "小李&安洁（B站ID：木子月）")]
[assembly: MelonGame("TppStudio", "LongYinLiZhiZhuan")]
[assembly: MelonPlatformDomain(MelonPlatformDomainAttribute.CompatibleDomains.IL2CPP)]

namespace SectManagerMod;

public partial class Plugin : MelonMod
{
    private const int WindowId = 20260401;
    public static Plugin Instance = null!;
    public static readonly MelonLogger.Instance Log = Melon<Plugin>.Logger;

    private bool _showWindow;
    private Rect _windowRect = new(120f, 80f, 980f, 640f);
    private bool _windowPositionInitialized;
    private Vector2 _buildingScrollPosition;
    private int _selectedAreaId = -1;
    private ForceBuildingSnapshot _snapshot = ForceBuildingSnapshot.Failure("打开窗口后将读取当前门派建筑。");

    public override void OnInitializeMelon()
    {
        Instance = this;
        InitializeSettings();
        _snapshot = ForceBuildingSnapshot.Failure($"按 {GetToggleHotkeyLabel()} 打开后将读取当前门派建筑。");

        HarmonyLib.Harmony harmony = new("SectManagerMod");
        harmony.PatchAll(typeof(InputBlockPatch));
        harmony.PatchAll(typeof(InputBlockPatch_Down));
        harmony.PatchAll(typeof(InputBlockPatch_Up));
        harmony.PatchAll(typeof(InputBlockPatch_Axis));
        harmony.PatchAll(typeof(InputBlockPatch_AxisRaw));
        harmony.PatchAll(typeof(InputBlockPatch_ScrollDelta));
        harmony.PatchAll(typeof(RoadUpgradeTrace_AreaUnitClickPatch));
        harmony.PatchAll(typeof(RoadUpgradeTrace_BuildChoicePatch));
        harmony.PatchAll(typeof(RoadUpgradeTrace_BuildNewPatch));

        Log.Msg($"门派管家已加载，按 {GetToggleHotkeyLabel()} 查看当前门派建筑。");
    }

    public override void OnUpdate()
    {
        PollWorldDateAndRunAutomation();

        if (!_capturingToggleHotkey && Input.GetKeyDown(_toggleKey))
        {
            _showWindow = !_showWindow;
            if (_showWindow)
            {
                EnsureWindowDefaultPosition();
                RefreshSnapshot();
            }
        }

    }

    public override void OnGUI()
    {
        EnsureUiStyles();

        Color oldGuiColor = GUI.color;
        Color oldBgColor = GUI.backgroundColor;
        Color oldContentColor = GUI.contentColor;

        GUI.color = Color.white;
        GUI.backgroundColor = Color.white;
        GUI.contentColor = Color.white;

        if (_showWindow)
            _windowRect = GUI.Window(WindowId, _windowRect, (GUI.WindowFunction)DrawWindow, " ", GetWindowStyle());

        GUI.color = oldGuiColor;
        GUI.backgroundColor = oldBgColor;
        GUI.contentColor = oldContentColor;
    }

    public bool IsMouseOverWindow()
    {
        if (!_showWindow)
            return false;

        Vector2 mousePos = new(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
        return _windowRect.Contains(mousePos);
    }

    public bool ShouldBlockScrollInput()
    {
        return IsMouseOverWindow();
    }

    private void RefreshSnapshot(bool preserveScrollPosition = false)
    {
        int previousAreaId = _selectedAreaId;

        try
        {
            _snapshot = ForceBuildingService.CaptureCurrentForceBuildings();
            EnsureSelectedArea();
        }
        catch (Exception ex)
        {
            Log.Error(ex);
            _snapshot = ForceBuildingSnapshot.Failure("读取建筑数据时发生异常，请查看 MelonLoader 日志。");
            _selectedAreaId = -1;
        }

        if (!preserveScrollPosition || _selectedAreaId != previousAreaId)
            _buildingScrollPosition = Vector2.zero;
    }

    private void EnsureWindowDefaultPosition()
    {
        if (_windowPositionInitialized)
            return;

        _windowRect.x = Mathf.Max(24f, (Screen.width - _windowRect.width) * 0.5f);
        _windowRect.y = Mathf.Max(24f, (Screen.height - _windowRect.height) * 0.5f);
        _windowPositionInitialized = true;
    }

    private void EnsureSelectedArea()
    {
        if (_snapshot.Areas.Count == 0)
        {
            _selectedAreaId = -1;
            return;
        }

        foreach (ForceBuildingAreaSnapshot area in _snapshot.Areas)
        {
            if (area.AreaId == _selectedAreaId)
                return;
        }

        _selectedAreaId = _snapshot.Areas[0].AreaId;
    }
}
