using UnityEngine;

namespace SectManagerMod;

public partial class Plugin
{
    private const float ListRowHeight = 36f;
    private const float ListRowGap = 6f;

    private void DrawWindow(int id)
    {
        TryCaptureToggleHotkey(Event.current);
        DrawBorderedRect(new Rect(0f, 0f, _windowRect.width, _windowRect.height), WindowFill, BorderColor);

        GUI.Label(new Rect(16f, 10f, 520f, 28f), "门派管家  B站ID：木子月", GetWindowHeaderStyle());
        GUI.Label(new Rect(16f, 40f, 420f, 22f), GetToggleHotkeySubtitle(), GetMutedLabelStyle());

        Rect summaryRect = new(16f, 72f, _windowRect.width - 32f, 146f);
        Rect listRect = new(16f, 230f, _windowRect.width - 32f, _windowRect.height - 286f);
        Rect refreshRect = new(_windowRect.width - 228f, 26f, 92f, 30f);
        Rect closeRect = new(_windowRect.width - 124f, 26f, 92f, 30f);

        DrawSummarySection(summaryRect);
        DrawListSection(listRect);

        if (DrawFlatButton(refreshRect, "刷新"))
            RefreshSnapshot();

        if (DrawFlatButton(closeRect, "关闭"))
        {
            if (IsCapturingToggleHotkey())
                CancelToggleHotkeyCapture();
            _showWindow = false;
        }

        GUI.DragWindow(new Rect(0f, 0f, _windowRect.width - 240f, 64f));
    }

    private void DrawSummarySection(Rect rect)
    {
        DrawBorderedRect(rect, PanelFill, BorderColor);

        string forceName = string.IsNullOrEmpty(_snapshot.ForceName) ? "未读取" : _snapshot.ForceName;
        string playerName = string.IsNullOrEmpty(_snapshot.PlayerName) ? "-" : _snapshot.PlayerName;
        ForceBuildingAreaSnapshot? selectedArea = GetSelectedArea();
        string selectedAreaName = selectedArea?.AreaName ?? "-";
        int selectedAreaPriority = selectedArea?.Priority ?? 0;
        bool selectedAreaAutoUpgrade = selectedArea != null && IsAreaAutoUpgradeEnabled(selectedArea.AreaId);
        bool selectedAreaAutoRoadUpgrade = selectedArea != null && IsAreaAutoRoadUpgradeEnabled(selectedArea.AreaId);
        bool selectedAreaAutoDestroy = selectedArea != null && IsAreaAutoDestroyEnabled(selectedArea.AreaId);

        GUI.Label(new Rect(rect.x + 12f, rect.y + 10f, 280f, 24f), $"门派：{forceName}", GetSectionTitleStyle());
        GUI.Label(new Rect(rect.x + 300f, rect.y + 10f, 180f, 24f), $"玩家：{playerName}", GetLabelStyle());
        GUI.Label(new Rect(rect.x + 480f, rect.y + 10f, 220f, 24f), $"据点：{_snapshot.AreaCount}", GetLabelStyle());
        GUI.Label(new Rect(rect.x + 660f, rect.y + 10f, 220f, 24f), $"建筑：{_snapshot.BuildingCount}", GetLabelStyle());
        GUI.Label(new Rect(rect.x + 12f, rect.y + 40f, 280f, 24f), $"当前地点：{selectedAreaName}", GetLabelStyle());
        GUI.Label(new Rect(rect.x + 300f, rect.y + 40f, rect.width - 312f, 20f), _snapshot.Message, GetMutedLabelStyle());

        DrawPriorityEditor(new Rect(rect.x + 12f, rect.y + 72f, 220f, 28f), "当前区域优先", selectedAreaPriority, AdjustSelectedAreaPriority);
        DrawToggleHotkeyEditor(new Rect(rect.x + 252f, rect.y + 72f, 236f, 28f));

        if (DrawFlatButton(
                new Rect(rect.x + rect.width - 370f, rect.y + 72f, 112f, 28f),
                selectedAreaAutoUpgrade ? "建筑自动 开" : "建筑自动 关",
                selectedAreaAutoUpgrade ? AreaFill : Color.white,
                selectedAreaAutoUpgrade ? Color.white : Color.black))
        {
            ToggleSelectedAreaAutoUpgrade();
        }

        if (DrawFlatButton(
                new Rect(rect.x + rect.width - 248f, rect.y + 72f, 112f, 28f),
                selectedAreaAutoRoadUpgrade ? "道路自动 开" : "道路自动 关",
                selectedAreaAutoRoadUpgrade ? AreaFill : Color.white,
                selectedAreaAutoRoadUpgrade ? Color.white : Color.black))
        {
            ToggleSelectedAreaAutoRoadUpgrade();
        }

        if (DrawFlatButton(
                new Rect(rect.x + rect.width - 126f, rect.y + 72f, 112f, 28f),
                selectedAreaAutoDestroy ? "障碍自动 开" : "障碍自动 关",
                selectedAreaAutoDestroy ? AreaFill : Color.white,
                selectedAreaAutoDestroy ? Color.white : Color.black))
        {
            ToggleSelectedAreaAutoDestroy();
        }

        GUI.Label(
            new Rect(rect.x + 12f, rect.y + 108f, rect.width - 24f, 20f),
            "道路自动说明：需先手动成功升级一次道路，且仅在当前打开区域生效。",
            GetMutedLabelStyle());
    }

    private void DrawListSection(Rect rect)
    {
        DrawBorderedRect(rect, PanelFill, BorderColor);

        float tabsHeight = CalculateTabsHeight(rect.width - 16f);
        Rect tabsRect = new(rect.x + 8f, rect.y + 8f, rect.width - 16f, tabsHeight);
        Rect headerRect = new(rect.x + 8f, tabsRect.yMax + 8f, rect.width - 16f, 32f);
        Rect viewRect = new(rect.x + 8f, headerRect.yMax + 4f, rect.width - 16f, rect.yMax - headerRect.yMax - 12f);

        DrawAreaTabs(tabsRect);
        DrawHeaderRow(headerRect);
        DrawBuildingRows(viewRect);
    }

    private void DrawHeaderRow(Rect rect)
    {
        DrawBorderedRect(rect, HeaderFill, BorderColor);
        GUI.Label(new Rect(rect.x + 14f, rect.y + 6f, 348f, 20f), "建筑", GetLabelStyle());
        GUI.Label(new Rect(rect.x + 376f, rect.y + 6f, 72f, 20f), "等级", GetLabelStyle());
        GUI.Label(new Rect(rect.x + 462f, rect.y + 6f, 252f, 20f), "状态", GetLabelStyle());
        GUI.Label(new Rect(rect.x + 728f, rect.y + 6f, 88f, 20f), "操作", GetLabelStyle());
    }

    private void DrawBuildingRows(Rect rect)
    {
        ForceBuildingAreaSnapshot? selectedArea = GetSelectedArea();
        if (selectedArea == null)
        {
            GUI.Label(new Rect(rect.x + 4f, rect.y + 4f, rect.width - 8f, 24f), "当前没有可显示的建筑。", GetMutedLabelStyle());
            return;
        }

        if (selectedArea.Entries.Count == 0)
        {
            GUI.Label(new Rect(rect.x + 4f, rect.y + 4f, rect.width - 8f, 24f), "当前地点暂无建筑。", GetMutedLabelStyle());
            return;
        }

        float contentHeight = EstimateContentHeight(selectedArea);
        Rect contentRect = new(0f, 0f, rect.width - 18f, contentHeight);
        _buildingScrollPosition = GUI.BeginScrollView(rect, _buildingScrollPosition, contentRect, false, true);

        float y = 0f;

        ForceBuildingEntrySnapshot? actionEntry = null;

        foreach (ForceBuildingEntrySnapshot entry in selectedArea.Entries)
        {
            Rect rowRect = new(0f, y, contentRect.width, ListRowHeight);
            DrawBorderedRect(rowRect, RowFill, BorderColor);
            if (DrawEntryRow(rowRect, entry))
                actionEntry = entry;
            y += ListRowHeight + ListRowGap;
        }

        GUI.EndScrollView();

        if (actionEntry != null)
            HandleEntryAction(actionEntry);
    }

    private float EstimateContentHeight(ForceBuildingAreaSnapshot area)
    {
        if (area.Entries.Count == 0)
            return 32f;

        return area.Entries.Count * (ListRowHeight + ListRowGap) + 4f;
    }

    private bool DrawEntryRow(Rect rect, ForceBuildingEntrySnapshot entry)
    {
        GUI.Label(new Rect(rect.x + 14f, rect.y + 8f, 348f, 20f), entry.BuildingName, GetCellLabelStyle());
        GUI.Label(new Rect(rect.x + 376f, rect.y + 8f, 72f, 20f), $"Lv.{entry.Level}", GetCellLabelStyle());
        GUI.Label(new Rect(rect.x + 462f, rect.y + 8f, 252f, 20f), entry.StateText, GetCellLabelStyle());

        if (entry.ActionKind == BuildingActionKind.None)
            return false;

        return DrawFlatButton(new Rect(rect.x + 728f, rect.y + 4f, 88f, 28f), entry.ActionLabel);
    }

    private void DrawAreaTabs(Rect rect)
    {
        DrawBorderedRect(rect, HeaderFill, BorderColor);

        if (_snapshot.Areas.Count == 0)
        {
            GUI.Label(new Rect(rect.x + 10f, rect.y + 8f, rect.width - 20f, 20f), "当前没有可切换的地点。", GetMutedLabelStyle());
            return;
        }

        const float buttonWidth = 126f;
        const float buttonHeight = 28f;
        const float gap = 6f;
        int columns = Mathf.Max(1, Mathf.FloorToInt((rect.width - 12f + gap) / (buttonWidth + gap)));

        for (int index = 0; index < _snapshot.Areas.Count; index++)
        {
            ForceBuildingAreaSnapshot area = _snapshot.Areas[index];
            int row = index / columns;
            int column = index % columns;
            float x = rect.x + 6f + column * (buttonWidth + gap);
            float y = rect.y + 6f + row * (buttonHeight + gap);
            Rect buttonRect = new(x, y, buttonWidth, buttonHeight);
            bool selected = area.AreaId == _selectedAreaId;
            string title = area.Priority == 0
                ? $"{area.AreaName} ({area.Entries.Count})"
                : $"{area.AreaName}[{area.Priority}]";

            if (DrawFlatButton(
                    buttonRect,
                    title,
                    selected ? AreaFill : Color.white,
                    selected ? Color.white : Color.black))
            {
                _selectedAreaId = area.AreaId;
                _buildingScrollPosition = Vector2.zero;
            }
        }
    }

    private float CalculateTabsHeight(float width)
    {
        if (_snapshot.Areas.Count == 0)
            return 40f;

        const float buttonWidth = 126f;
        const float buttonHeight = 28f;
        const float gap = 6f;
        int columns = Mathf.Max(1, Mathf.FloorToInt((width - 12f + gap) / (buttonWidth + gap)));
        int rows = Mathf.CeilToInt(_snapshot.Areas.Count / (float)columns);
        return rows * (buttonHeight + gap) + 10f;
    }

    private ForceBuildingAreaSnapshot? GetSelectedArea()
    {
        foreach (ForceBuildingAreaSnapshot area in _snapshot.Areas)
        {
            if (area.AreaId == _selectedAreaId)
                return area;
        }

        return null;
    }

    private void HandleEntryAction(ForceBuildingEntrySnapshot entry)
    {
        if (BuildingActionService.TryExecute(entry, out string message, out _))
        {
            Log.Msg(message);
            RefreshSnapshot(preserveScrollPosition: true);
            return;
        }

        Log.Warning(message);
    }

    private void DrawPriorityEditor(Rect rect, string label, int priority, Action<int> adjustAction)
    {
        const float labelWidth = 104f;
        const float buttonSize = 28f;
        const float valueWidth = 40f;
        const float gap = 6f;

        GUI.Label(new Rect(rect.x, rect.y + 4f, labelWidth, 20f), label, GetLabelStyle());

        float minusX = rect.x + labelWidth + gap;
        if (DrawFlatButton(new Rect(minusX, rect.y, buttonSize, buttonSize), "-"))
            adjustAction(-1);

        Rect valueRect = new(minusX + buttonSize + gap, rect.y, valueWidth, buttonSize);
        DrawBorderedRect(valueRect, RowFill, BorderColor);
        GUI.Label(valueRect, priority.ToString(), GetCenteredLabelStyle());

        float plusX = valueRect.xMax + gap;
        if (DrawFlatButton(new Rect(plusX, rect.y, buttonSize, buttonSize), "+"))
            adjustAction(1);
    }

    private void DrawToggleHotkeyEditor(Rect rect)
    {
        const float labelWidth = 88f;
        const float valueWidth = 64f;
        const float buttonWidth = 72f;
        const float gap = 6f;

        GUI.Label(new Rect(rect.x, rect.y + 4f, labelWidth, 20f), "窗口快捷键", GetLabelStyle());

        Rect valueRect = new(rect.x + labelWidth + gap, rect.y, valueWidth, 28f);
        DrawBorderedRect(valueRect, RowFill, BorderColor);
        GUI.Label(valueRect, GetToggleHotkeyLabel(), GetCenteredLabelStyle());

        string buttonText = IsCapturingToggleHotkey() ? "按键中" : "修改";
        if (DrawFlatButton(new Rect(valueRect.xMax + gap, rect.y, buttonWidth, 28f), buttonText))
            BeginToggleHotkeyCapture();
    }
}
