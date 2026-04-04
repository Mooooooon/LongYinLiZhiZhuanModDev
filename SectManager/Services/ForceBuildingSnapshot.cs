namespace SectManagerMod;

public sealed class ForceBuildingSnapshot
{
    public ForceBuildingSnapshot(
        bool success,
        string forceName,
        string playerName,
        string message,
        IReadOnlyList<ForceBuildingAreaSnapshot> areas,
        int areaCount,
        int buildingCount)
    {
        Success = success;
        ForceName = forceName;
        PlayerName = playerName;
        Message = message;
        Areas = areas;
        AreaCount = areaCount;
        BuildingCount = buildingCount;
    }

    public bool Success { get; }
    public string ForceName { get; }
    public string PlayerName { get; }
    public string Message { get; }
    public IReadOnlyList<ForceBuildingAreaSnapshot> Areas { get; }
    public int AreaCount { get; }
    public int BuildingCount { get; }

    public static ForceBuildingSnapshot Failure(string message)
    {
        return new ForceBuildingSnapshot(false, string.Empty, string.Empty, message, Array.Empty<ForceBuildingAreaSnapshot>(), 0, 0);
    }

    public static ForceBuildingSnapshot FromAreas(
        string forceName,
        string playerName,
        IReadOnlyList<ForceBuildingAreaSnapshot> areas,
        int areaCount,
        int buildingCount)
    {
        string message = buildingCount == 0
            ? "当前门派暂无可读取的建筑。"
            : $"共读取 {areaCount} 个据点 / {buildingCount} 座建筑。";

        return new ForceBuildingSnapshot(true, forceName, playerName, message, areas, areaCount, buildingCount);
    }
}

public sealed class ForceBuildingAreaSnapshot
{
    public ForceBuildingAreaSnapshot(int areaId, string areaName, int priority, IReadOnlyList<ForceBuildingEntrySnapshot> entries)
    {
        AreaId = areaId;
        AreaName = areaName;
        Priority = priority;
        Entries = entries;
    }

    public int AreaId { get; }
    public string AreaName { get; }
    public int Priority { get; }
    public IReadOnlyList<ForceBuildingEntrySnapshot> Entries { get; }
}

public sealed class ForceBuildingEntrySnapshot
{
    public ForceBuildingEntrySnapshot(
        int areaId,
        int tileRow,
        int tileColumn,
        ForceBuildingEntryType entryType,
        string buildingName,
        int level,
        int sortPriority,
        BuildingActionKind actionKind,
        string stateText,
        string produceRateText)
    {
        AreaId = areaId;
        TileRow = tileRow;
        TileColumn = tileColumn;
        EntryType = entryType;
        BuildingName = buildingName;
        Level = level;
        SortPriority = sortPriority;
        ActionKind = actionKind;
        StateText = stateText;
        ProduceRateText = produceRateText;
    }

    public int AreaId { get; }
    public int TileRow { get; }
    public int TileColumn { get; }
    public ForceBuildingEntryType EntryType { get; }
    public string BuildingName { get; }
    public int Level { get; }
    public int SortPriority { get; }
    public BuildingActionKind ActionKind { get; }
    public string StateText { get; }
    public string ProduceRateText { get; }

    public string ActionLabel => ActionKind switch
    {
        BuildingActionKind.Upgrade => "升级",
        BuildingActionKind.Destroy => "拆除",
        _ => string.Empty
    };
}

public enum ForceBuildingEntryType
{
    Building = 0,
    Road = 1
}

public enum BuildingActionKind
{
    None = 0,
    Upgrade = 1,
    Destroy = 2
}
