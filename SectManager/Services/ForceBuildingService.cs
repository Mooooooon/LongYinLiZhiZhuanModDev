using System.Globalization;
using Il2Cpp;
using Il2CppInterop.Runtime;

namespace SectManagerMod;

internal static class ForceBuildingService
{
    private const string RoadDisplayName = "道路";

    private static readonly string[] RemovableObstacleKeywords =
    {
        "废墟",
        "杂草",
        "乱石",
        "碎石",
        "枯树",
        "障碍"
    };

    private static readonly Dictionary<string, string> InternalTileNameMap = new(StringComparer.Ordinal)
    {
        ["Tile_CityRoad0"] = RoadDisplayName,
        ["Tile_CityRoad1"] = RoadDisplayName,
        ["Tile_GrayGround"] = "碎石障碍",
        ["Tile_WhiteGround"] = "杂草障碍"
    };

    public static ForceBuildingSnapshot CaptureCurrentForceBuildings()
    {
        GameDataController? gameData = GameDataController.Instance;
        if (gameData == null || gameData.gameSaveData == null || gameData.gameSaveData.WorldData == null)
            return ForceBuildingSnapshot.Failure("尚未进入可读取存档。");

        WorldData world = gameData.gameSaveData.WorldData;
        HeroData? player = world.Player();
        if (player == null)
            return ForceBuildingSnapshot.Failure("未找到玩家角色数据。");

        ForceData? force = world.GetHeroForce(player.heroID);
        if (force == null)
            return ForceBuildingSnapshot.Failure("玩家当前没有所属门派。");

        Dictionary<int, AreaData> areasById = BuildAreaLookup(world);
        HashSet<int> ownedAreaIds = CollectOwnedAreaIds(force, areasById);

        List<ForceBuildingAreaSnapshot> areas = new();
        HashSet<nint> seenBuildings = new();
        int buildingCount = 0;

        foreach (int areaId in ownedAreaIds
                     .OrderByDescending(id => Plugin.Instance.GetAreaPriority(id))
                     .ThenBy(static id => id))
        {
            if (!areasById.TryGetValue(areaId, out AreaData? area) || area == null)
                continue;

            List<ForceBuildingEntrySnapshot> areaEntries = new();
            CollectAreaBuildings(area, seenBuildings, areaEntries);
            areaEntries.Sort(static (left, right) =>
            {
                int priorityCompare = left.SortPriority.CompareTo(right.SortPriority);
                if (priorityCompare != 0)
                    return priorityCompare;

                int actionCompare = left.ActionKind.CompareTo(right.ActionKind);
                if (actionCompare != 0)
                    return actionCompare;

                int levelCompare = right.Level.CompareTo(left.Level);
                if (levelCompare != 0)
                    return levelCompare;

                int nameCompare = string.Compare(left.BuildingName, right.BuildingName, StringComparison.Ordinal);
                if (nameCompare != 0)
                    return nameCompare;

                int rowCompare = left.TileRow.CompareTo(right.TileRow);
                if (rowCompare != 0)
                    return rowCompare;

                return left.TileColumn.CompareTo(right.TileColumn);
            });

            buildingCount += areaEntries.Count;
            areas.Add(new ForceBuildingAreaSnapshot(area.areaID, area.GetAreaName(), Plugin.Instance.GetAreaPriority(area.areaID), areaEntries));
        }

        return ForceBuildingSnapshot.FromAreas(
            force.GetForceName(),
            player.heroName,
            areas,
            ownedAreaIds.Count,
            buildingCount);
    }

    private static Dictionary<int, AreaData> BuildAreaLookup(WorldData world)
    {
        Dictionary<int, AreaData> result = new();
        foreach (AreaData? area in world.Areas)
        {
            if (area != null)
                result[area.areaID] = area;
        }

        return result;
    }

    private static HashSet<int> CollectOwnedAreaIds(ForceData force, Dictionary<int, AreaData> areasById)
    {
        HashSet<int> result = new();

        foreach (int areaId in force.ownAreasID)
            result.Add(areaId);

        if (result.Count > 0)
            return result;

        foreach ((int areaId, AreaData area) in areasById)
        {
            if (area.belongForceID == force.forceID)
                result.Add(areaId);
        }

        return result;
    }

    private static void CollectAreaBuildings(
        AreaData area,
        ISet<nint> seenBuildings,
        ICollection<ForceBuildingEntrySnapshot> entries)
    {
        foreach (AreaTileData? tile in area.areaTiles)
        {
            if (tile == null)
                continue;

            if (tile.building != null)
            {
                AreaBuildingData building = tile.building;
                nint pointer = building.Pointer;
                if (!seenBuildings.Add(pointer))
                    continue;

                string buildingName = GetSafeBuildingName(tile, building);
                BuildingActionKind actionKind = BuildActionKind(tile, building, buildingName);

                entries.Add(new ForceBuildingEntrySnapshot(
                    area.areaID,
                    tile.row,
                    tile.column,
                    ForceBuildingEntryType.Building,
                    buildingName,
                    building.lv,
                    BuildSortPriority(tile, building, buildingName, actionKind),
                    actionKind,
                    BuildStateText(tile, building, buildingName),
                    BuildProduceRateText(building.produceRate)));
                continue;
            }

            if (tile.areaRoadData != null && IsRoadTile(tile))
                CollectRoadEntry(tile, seenBuildings, entries);
        }
    }

    public static string GetDisplayBuildingName(AreaBuildingData building)
    {
        return GetSafeBuildingName(null, building);
    }

    private static string BuildStateText(AreaTileData tile, AreaBuildingData building, string buildingName)
    {
        if (building.destroyTimeLeft > 0)
            return $"拆除中 {building.destroyTimeLeft} 天";

        if (building.upgradeTimeLeft > 0)
            return $"升级中 {building.upgradeTimeLeft} 天";

        if (building.buildTimeLeft > 0)
            return $"建造中 {building.buildTimeLeft} 天";

        return string.Empty;
    }

    private static BuildingActionKind BuildActionKind(AreaTileData tile, AreaBuildingData building, string buildingName)
    {
        if (building.destroyTimeLeft > 0 || building.upgradeTimeLeft > 0 || building.buildTimeLeft > 0)
            return BuildingActionKind.None;

        if (IsObstacleBuilding(tile, buildingName))
            return CanDestroy(building) ? BuildingActionKind.Destroy : BuildingActionKind.None;

        if (CanUpgrade(building) && CanStartUpgrade(building))
            return BuildingActionKind.Upgrade;

        return BuildingActionKind.None;
    }

    private static string BuildProduceRateText(float produceRate)
    {
        if (produceRate <= 0f)
            return "-";

        return "x" + produceRate.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private static int BuildSortPriority(AreaTileData tile, AreaBuildingData building, string buildingName, BuildingActionKind actionKind)
    {
        if (building.upgradeTimeLeft > 0 || building.buildTimeLeft > 0 || building.destroyTimeLeft > 0)
            return 0;

        if (actionKind == BuildingActionKind.Upgrade)
            return 1;

        if (IsRoadEntry(tile, buildingName))
            return 2;

        if (actionKind == BuildingActionKind.Destroy)
            return 3;

        return 4;
    }

    private static string GetSafeBuildingName(AreaTileData? tile, AreaBuildingData building)
    {
        try
        {
            string? name = building.Name(false);
            if (!string.IsNullOrWhiteSpace(name))
                return name;
        }
        catch (Il2CppException)
        {
        }
        catch (NullReferenceException)
        {
        }

        try
        {
            AreaBuildingDataBase? dataBase = building.DataBase();
            if (dataBase != null && !string.IsNullOrWhiteSpace(dataBase.name))
                return dataBase.name;
        }
        catch (Il2CppException)
        {
        }
        catch (NullReferenceException)
        {
        }

        if (tile != null && !string.IsNullOrWhiteSpace(tile.name))
            return NormalizeTileName(tile.name);

        if (tile != null && !string.IsNullOrWhiteSpace(tile.spriteName))
            return NormalizeTileName(tile.spriteName);

        return building.buildingID >= 0 ? $"建筑#{building.buildingID}" : "未知障碍";
    }

    private static bool CanUpgrade(AreaBuildingData building)
    {
        try
        {
            return building.CanUpgrade();
        }
        catch (Il2CppException)
        {
            return false;
        }
        catch (NullReferenceException)
        {
            return false;
        }
    }

    private static bool CanStartUpgrade(AreaBuildingData building)
    {
        try
        {
            GameController? controller = GameController.Instance;
            return controller != null && controller.BuildingCanUpgrade(building);
        }
        catch (Il2CppException)
        {
            return false;
        }
        catch (NullReferenceException)
        {
            return false;
        }
    }

    private static bool CanDestroy(AreaBuildingData building)
    {
        try
        {
            GameController? controller = GameController.Instance;
            return controller != null && controller.ObstacleCanDestroy(building);
        }
        catch (Il2CppException)
        {
            return false;
        }
        catch (NullReferenceException)
        {
            return false;
        }
    }

    private static bool IsObstacleBuilding(AreaTileData tile, string buildingName)
    {
        foreach (string keyword in RemovableObstacleKeywords)
        {
            if (buildingName.Contains(keyword, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    private static void CollectRoadEntry(
        AreaTileData tile,
        ISet<nint> seenBuildings,
        ICollection<ForceBuildingEntrySnapshot> entries)
    {
        AreaRoadData road = tile.areaRoadData!;
        nint pointer = road.Pointer;
        if (!seenBuildings.Add(pointer))
            return;

        entries.Add(new ForceBuildingEntrySnapshot(
            tile.areaID,
            tile.row,
            tile.column,
            ForceBuildingEntryType.Road,
            GetRoadName(tile, road),
            road.roadLv,
            BuildRoadSortPriority(road),
            BuildRoadActionKind(tile, road),
            BuildRoadStateText(road),
            "-"));
    }

    private static int BuildRoadSortPriority(AreaRoadData road)
    {
        return road.upgradeTimeLeft > 0 ? 0 : 2;
    }

    private static string BuildRoadStateText(AreaRoadData road)
    {
        return road.upgradeTimeLeft > 0 ? $"升级中 {road.upgradeTimeLeft} 天" : string.Empty;
    }

    private static BuildingActionKind BuildRoadActionKind(AreaTileData tile, AreaRoadData road)
    {
        try
        {
            if (road.upgradeTimeLeft > 0)
                return BuildingActionKind.None;

            AreaController? areaController = AreaController.Instance;
            if (areaController?.areaData == null || areaController.areaData.areaID != tile.areaID)
                return BuildingActionKind.None;

            return BuildingActionKind.Upgrade;
        }
        catch (Il2CppException)
        {
            return BuildingActionKind.None;
        }
        catch (NullReferenceException)
        {
            return BuildingActionKind.None;
        }
    }

    private static string GetRoadName(AreaTileData tile, AreaRoadData road)
    {
        try
        {
            string? describe = road.GetRoadDescribe();
            if (!string.IsNullOrWhiteSpace(describe) && describe.Contains(RoadDisplayName, StringComparison.Ordinal))
                return RoadDisplayName;
        }
        catch (Il2CppException)
        {
        }
        catch (NullReferenceException)
        {
        }

        if (!string.IsNullOrWhiteSpace(tile.name))
            return NormalizeTileName(tile.name);

        if (!string.IsNullOrWhiteSpace(tile.spriteName))
            return NormalizeTileName(tile.spriteName);

        return RoadDisplayName;
    }

    private static bool IsRoadEntry(AreaTileData tile, string buildingName)
    {
        return IsRoadTile(tile) || string.Equals(buildingName, RoadDisplayName, StringComparison.Ordinal);
    }

    private static bool IsRoadTile(AreaTileData tile)
    {
        return (int)tile.tileType == 1 || IsRoadTileName(tile.name) || IsRoadTileName(tile.spriteName);
    }

    private static bool IsRoadTileName(string? rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName))
            return false;

        return rawName.Contains("Road", StringComparison.OrdinalIgnoreCase)
            || rawName.Contains("道路", StringComparison.Ordinal);
    }

    private static string NormalizeTileName(string rawName)
    {
        if (InternalTileNameMap.TryGetValue(rawName, out string? mapped))
            return mapped;

        if (rawName.StartsWith("Tile_", StringComparison.Ordinal))
            return "障碍地块";

        return rawName;
    }
}
