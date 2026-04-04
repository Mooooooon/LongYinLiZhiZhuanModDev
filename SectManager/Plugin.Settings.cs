using MelonLoader;
using UnityEngine;

namespace SectManagerMod;

public partial class Plugin
{
    private MelonPreferences_Category? _settingsCategory;
    private MelonPreferences_Entry<string> _toggleHotkeyData = null!;
    private MelonPreferences_Entry<string> _areaPriorityData = null!;
    private MelonPreferences_Entry<string> _autoUpgradeAreaData = null!;
    private MelonPreferences_Entry<string> _autoUpgradeRoadAreaData = null!;
    private MelonPreferences_Entry<string> _autoDestroyAreaData = null!;

    private readonly Dictionary<int, int> _areaPriorityMap = new();
    private readonly HashSet<int> _autoUpgradeAreaSet = new();
    private readonly HashSet<int> _autoUpgradeRoadAreaSet = new();
    private readonly HashSet<int> _autoDestroyAreaSet = new();

    private KeyCode _toggleKey = KeyCode.F1;
    private bool _capturingToggleHotkey;
    private int _lastObservedDateKey = -1;

    private void InitializeSettings()
    {
        _settingsCategory = MelonPreferences.CreateCategory("SectManagerMod", "门派管家");
        _toggleHotkeyData = _settingsCategory.CreateEntry("toggleHotkey", KeyCode.F1.ToString(), description: "窗口快捷键");
        _areaPriorityData = _settingsCategory.CreateEntry("areaPriorityData", string.Empty, description: "地区优先级映射");
        _autoUpgradeAreaData = _settingsCategory.CreateEntry("autoUpgradeAreaData", string.Empty, description: "开启自动升级的地区");
        _autoUpgradeRoadAreaData = _settingsCategory.CreateEntry("autoUpgradeRoadAreaData", string.Empty, description: "开启自动道路升级的地区");
        _autoDestroyAreaData = _settingsCategory.CreateEntry("autoDestroyAreaData", string.Empty, description: "开启自动拆除的地区");

        LoadPrioritySettings();
    }

    private void LoadPrioritySettings()
    {
        _toggleKey = ParseToggleHotkey(_toggleHotkeyData.Value);

        _areaPriorityMap.Clear();
        foreach ((int key, int value) in PriorityMapCodec.Parse(_areaPriorityData.Value))
            _areaPriorityMap[key] = value;

        _autoUpgradeAreaSet.Clear();
        foreach (int areaId in IdSetCodec.Parse(_autoUpgradeAreaData.Value))
            _autoUpgradeAreaSet.Add(areaId);

        _autoUpgradeRoadAreaSet.Clear();
        foreach (int areaId in IdSetCodec.Parse(_autoUpgradeRoadAreaData.Value))
            _autoUpgradeRoadAreaSet.Add(areaId);

        _autoDestroyAreaSet.Clear();
        foreach (int areaId in IdSetCodec.Parse(_autoDestroyAreaData.Value))
            _autoDestroyAreaSet.Add(areaId);
    }

    private void SavePrioritySettings()
    {
        _toggleHotkeyData.Value = _toggleKey.ToString();
        _areaPriorityData.Value = PriorityMapCodec.Serialize(_areaPriorityMap);
        _autoUpgradeAreaData.Value = IdSetCodec.Serialize(_autoUpgradeAreaSet);
        _autoUpgradeRoadAreaData.Value = IdSetCodec.Serialize(_autoUpgradeRoadAreaSet);
        _autoDestroyAreaData.Value = IdSetCodec.Serialize(_autoDestroyAreaSet);
        _settingsCategory?.SaveToFile(false);
    }

    public string GetToggleHotkeyLabel()
    {
        return _toggleKey.ToString().ToUpperInvariant();
    }

    public string GetToggleHotkeySubtitle()
    {
        return _capturingToggleHotkey ? "正在修改快捷键，按任意键，Esc 取消" : $"{GetToggleHotkeyLabel()} 开关窗口";
    }

    public bool IsCapturingToggleHotkey()
    {
        return _capturingToggleHotkey;
    }

    public int GetAreaPriority(int areaId)
    {
        return _areaPriorityMap.TryGetValue(areaId, out int priority) ? priority : 0;
    }

    public bool IsAreaAutoUpgradeEnabled(int areaId)
    {
        return _autoUpgradeAreaSet.Contains(areaId);
    }

    public bool IsAreaAutoDestroyEnabled(int areaId)
    {
        return _autoDestroyAreaSet.Contains(areaId);
    }

    public bool IsAreaAutoRoadUpgradeEnabled(int areaId)
    {
        return _autoUpgradeRoadAreaSet.Contains(areaId);
    }

    public bool HasAnyAutoRoadUpgradeEnabled()
    {
        return _autoUpgradeRoadAreaSet.Count > 0;
    }

    private void BeginToggleHotkeyCapture()
    {
        _capturingToggleHotkey = true;
    }

    private void CancelToggleHotkeyCapture()
    {
        _capturingToggleHotkey = false;
    }

    private bool TryCaptureToggleHotkey(Event currentEvent)
    {
        if (!_capturingToggleHotkey || currentEvent == null || currentEvent.type != EventType.KeyDown)
            return false;

        if (currentEvent.keyCode == KeyCode.Escape)
        {
            CancelToggleHotkeyCapture();
            currentEvent.Use();
            return true;
        }

        if (!IsSupportedToggleHotkey(currentEvent.keyCode))
        {
            currentEvent.Use();
            return true;
        }

        _toggleKey = currentEvent.keyCode;
        CancelToggleHotkeyCapture();
        SavePrioritySettings();
        currentEvent.Use();
        Log.Msg($"已设置窗口快捷键：{GetToggleHotkeyLabel()}");
        return true;
    }

    private void AdjustSelectedAreaPriority(int delta)
    {
        ForceBuildingAreaSnapshot? area = GetSelectedArea();
        if (area == null || delta == 0)
            return;

        SetPriority(_areaPriorityMap, area.AreaId, GetAreaPriority(area.AreaId) + delta);
        SavePrioritySettings();

        if (_showWindow)
            RefreshSnapshot();
    }

    private void ToggleSelectedAreaAutoUpgrade()
    {
        ForceBuildingAreaSnapshot? area = GetSelectedArea();
        if (area == null)
            return;

        ToggleAreaFlag(_autoUpgradeAreaSet, area.AreaId);
        SavePrioritySettings();
    }

    private void ToggleSelectedAreaAutoDestroy()
    {
        ForceBuildingAreaSnapshot? area = GetSelectedArea();
        if (area == null)
            return;

        ToggleAreaFlag(_autoDestroyAreaSet, area.AreaId);
        SavePrioritySettings();
    }

    private void ToggleSelectedAreaAutoRoadUpgrade()
    {
        ForceBuildingAreaSnapshot? area = GetSelectedArea();
        if (area == null)
            return;

        ToggleAreaFlag(_autoUpgradeRoadAreaSet, area.AreaId);
        SavePrioritySettings();
    }

    private static void SetPriority(IDictionary<int, int> map, int id, int priority)
    {
        if (priority == 0)
        {
            map.Remove(id);
            return;
        }

        map[id] = priority;
    }

    private static void ToggleAreaFlag(ISet<int> set, int areaId)
    {
        if (!set.Add(areaId))
            set.Remove(areaId);
    }

    private static KeyCode ParseToggleHotkey(string rawValue)
    {
        if (!Enum.TryParse(rawValue, true, out KeyCode parsedKey))
            return KeyCode.F1;

        return IsSupportedToggleHotkey(parsedKey) ? parsedKey : KeyCode.F1;
    }

    private static bool IsSupportedToggleHotkey(KeyCode key)
    {
        if (key == KeyCode.None || key == KeyCode.Escape)
            return false;

        string keyName = key.ToString();
        return !keyName.StartsWith("Mouse", StringComparison.OrdinalIgnoreCase)
            && !keyName.StartsWith("Joystick", StringComparison.OrdinalIgnoreCase);
    }
}
