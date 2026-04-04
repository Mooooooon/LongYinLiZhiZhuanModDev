using Il2Cpp;
using UnityEngine;

namespace SectManagerMod;

internal static class RoadUpgradeLearningService
{
    private const float ContextValidSeconds = 3f;

    private static RoadTileContext _lastRoadTileContext = RoadTileContext.None;
    private static int? _learnedChoiceActiveIndex;
    private static int? _learnedNewActiveIndex;
    private static LearnedCaptureLogState _lastCaptureLogState = LearnedCaptureLogState.None;

    public static void RecordRoadTileClick(AreaTileData? tile)
    {
        if (tile?.areaRoadData == null)
            return;

        _lastRoadTileContext = new RoadTileContext(tile.areaID, tile.row, tile.column, Time.unscaledTime);
    }

    public static RoadButtonCaptureState? BeginChoiceCapture(AreaBuildController? buildController, GameObject? buttonClicked)
    {
        if (buildController?.buildChoiceGrid == null || buttonClicked == null)
            return null;

        if (!TryResolveTrackedRoadTile(out AreaTileData? tile) || tile?.areaRoadData == null)
            return null;

        List<BuildChoiceButtonController> activeButtons = GetActiveChoiceButtons(buildController.buildChoiceGrid);
        int activeIndex = FindActiveIndex(activeButtons, buttonClicked);
        return new RoadButtonCaptureState(
            tile.areaID,
            tile.row,
            tile.column,
            tile.areaRoadData.roadLv,
            tile.areaRoadData.upgradeTimeLeft,
            activeButtons.Count,
            activeIndex,
            "BuildChoiceButton");
    }

    public static RoadButtonCaptureState? BeginNewCapture(AreaBuildController? buildController, GameObject? buttonClicked)
    {
        if (buildController?.buildNewPanel == null || buttonClicked == null)
            return null;

        if (!TryResolveTrackedRoadTile(out AreaTileData? tile) || tile?.areaRoadData == null)
            return null;

        List<BuildNewButtonController> activeButtons = GetActiveNewButtons(buildController.buildNewPanel);
        int activeIndex = FindActiveIndex(activeButtons, buttonClicked);
        return new RoadButtonCaptureState(
            tile.areaID,
            tile.row,
            tile.column,
            tile.areaRoadData.roadLv,
            tile.areaRoadData.upgradeTimeLeft,
            activeButtons.Count,
            activeIndex,
            "BuildNewButton");
    }

    public static void FinishCapture(RoadButtonCaptureState? state)
    {
        if (state == null)
            return;

        if (!TryFindTile(state.AreaId, state.TileRow, state.TileColumn, out AreaTileData? tile) || tile?.areaRoadData == null)
            return;

        bool startedUpgrade = tile.areaRoadData.upgradeTimeLeft > state.BeforeUpgradeTimeLeft;
        bool leveledUp = tile.areaRoadData.roadLv > state.BeforeRoadLevel;
        if (!startedUpgrade && !leveledUp)
            return;

        if (state.ButtonKind == "BuildChoiceButton" && state.ActiveIndex >= 0)
            _learnedChoiceActiveIndex = state.ActiveIndex;
        else if (state.ButtonKind == "BuildNewButton" && state.ActiveIndex >= 0)
            _learnedNewActiveIndex = state.ActiveIndex;

        LearnedCaptureLogState currentState = new(
            state.ButtonKind,
            state.ActiveIndex,
            state.AreaId,
            state.TileRow,
            state.TileColumn,
            state.ActiveCount,
            Time.unscaledTime);

        if (!ShouldLogCapture(currentState))
            return;

        Plugin.Log.Msg(
            $"[道路学习] 已记录升级按钮：{state.ButtonKind} 索引={state.ActiveIndex}/{state.ActiveCount}，" +
            $"道路=({state.AreaId},{state.TileRow},{state.TileColumn})");
        _lastCaptureLogState = currentState;
    }

    public static BuildChoiceButtonController? TrySelectLearnedChoiceButton(IReadOnlyList<BuildChoiceButtonController> buttons)
    {
        if (_learnedChoiceActiveIndex is not int activeIndex)
            return null;

        return activeIndex >= 0 && activeIndex < buttons.Count ? buttons[activeIndex] : null;
    }

    public static BuildNewButtonController? TrySelectLearnedNewButton(IReadOnlyList<BuildNewButtonController> buttons)
    {
        if (_learnedNewActiveIndex is not int activeIndex)
            return null;

        return activeIndex >= 0 && activeIndex < buttons.Count ? buttons[activeIndex] : null;
    }

    public static BuildChoiceButtonController? TrySelectDefaultChoiceButton(IReadOnlyList<BuildChoiceButtonController> buttons)
    {
        return buttons.Count > 0 ? buttons[0] : null;
    }

    public static BuildNewButtonController? TrySelectDefaultNewButton(IReadOnlyList<BuildNewButtonController> buttons)
    {
        return buttons.Count > 0 ? buttons[0] : null;
    }

    public static string DescribeLearnedState()
    {
        string choice = _learnedChoiceActiveIndex?.ToString() ?? "-";
        string buildNew = _learnedNewActiveIndex?.ToString() ?? "-";
        return $"choice={choice}, new={buildNew}";
    }

    public static bool HasLearnedRoadUpgradeButton()
    {
        return _learnedChoiceActiveIndex.HasValue || _learnedNewActiveIndex.HasValue;
    }

    private static bool TryResolveTrackedRoadTile(out AreaTileData? tile)
    {
        tile = null;

        if (_lastRoadTileContext.IsNone)
            return false;

        if (Time.unscaledTime - _lastRoadTileContext.ClickTime > ContextValidSeconds)
            return false;

        return TryFindTile(_lastRoadTileContext.AreaId, _lastRoadTileContext.TileRow, _lastRoadTileContext.TileColumn, out tile)
            && tile?.areaRoadData != null;
    }

    private static bool ShouldLogCapture(LearnedCaptureLogState currentState)
    {
        if (_lastCaptureLogState.IsNone)
            return true;

        bool sameIndex =
            _lastCaptureLogState.ButtonKind == currentState.ButtonKind &&
            _lastCaptureLogState.ActiveIndex == currentState.ActiveIndex;

        return !sameIndex;
    }

    private static bool TryFindTile(int areaId, int row, int column, out AreaTileData? foundTile)
    {
        foundTile = null;

        GameDataController? gameData = GameDataController.Instance;
        if (gameData?.gameSaveData?.WorldData == null)
            return false;

        foreach (AreaData? area in gameData.gameSaveData.WorldData.Areas)
        {
            if (area == null || area.areaID != areaId)
                continue;

            foreach (AreaTileData? tile in area.areaTiles)
            {
                if (tile == null)
                    continue;

                if (tile.row == row && tile.column == column)
                {
                    foundTile = tile;
                    return true;
                }
            }
        }

        return false;
    }

    private static List<BuildChoiceButtonController> GetActiveChoiceButtons(GameObject root)
    {
        BuildChoiceButtonController[] buttons = root.GetComponentsInChildren<BuildChoiceButtonController>(true);
        List<BuildChoiceButtonController> activeButtons = new();

        foreach (BuildChoiceButtonController button in buttons)
        {
            if (button == null || button.gameObject == null || !button.gameObject.activeInHierarchy)
                continue;

            activeButtons.Add(button);
        }

        return activeButtons;
    }

    private static List<BuildNewButtonController> GetActiveNewButtons(GameObject root)
    {
        BuildNewButtonController[] buttons = root.GetComponentsInChildren<BuildNewButtonController>(true);
        List<BuildNewButtonController> activeButtons = new();

        foreach (BuildNewButtonController button in buttons)
        {
            if (button == null || button.gameObject == null || !button.gameObject.activeInHierarchy)
                continue;

            activeButtons.Add(button);
        }

        return activeButtons;
    }

    private static int FindActiveIndex<TButton>(IReadOnlyList<TButton> buttons, GameObject targetButton)
        where TButton : Component
    {
        for (int i = 0; i < buttons.Count; i++)
        {
            TButton? button = buttons[i];
            if (button != null && button.gameObject == targetButton)
                return i;
        }

        return -1;
    }

    internal sealed class RoadButtonCaptureState
    {
        public RoadButtonCaptureState(
            int areaId,
            int tileRow,
            int tileColumn,
            int beforeRoadLevel,
            int beforeUpgradeTimeLeft,
            int activeCount,
            int activeIndex,
            string buttonKind)
        {
            AreaId = areaId;
            TileRow = tileRow;
            TileColumn = tileColumn;
            BeforeRoadLevel = beforeRoadLevel;
            BeforeUpgradeTimeLeft = beforeUpgradeTimeLeft;
            ActiveCount = activeCount;
            ActiveIndex = activeIndex;
            ButtonKind = buttonKind;
        }

        public int AreaId { get; }
        public int TileRow { get; }
        public int TileColumn { get; }
        public int BeforeRoadLevel { get; }
        public int BeforeUpgradeTimeLeft { get; }
        public int ActiveCount { get; }
        public int ActiveIndex { get; }
        public string ButtonKind { get; }
    }

    private readonly record struct RoadTileContext(int AreaId, int TileRow, int TileColumn, float ClickTime)
    {
        public static RoadTileContext None => new(-1, -1, -1, -9999f);

        public bool IsNone => AreaId < 0;
    }

    private readonly record struct LearnedCaptureLogState(
        string ButtonKind,
        int ActiveIndex,
        int AreaId,
        int TileRow,
        int TileColumn,
        int ActiveCount,
        float LogTime)
    {
        public static LearnedCaptureLogState None => new(string.Empty, -1, -1, -1, -1, -1, -9999f);

        public bool IsNone => ActiveIndex < 0;
    }
}
