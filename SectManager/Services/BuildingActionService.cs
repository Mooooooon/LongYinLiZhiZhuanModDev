using Il2Cpp;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace SectManagerMod;

internal static class BuildingActionService
{
    public static bool TryExecute(ForceBuildingEntrySnapshot entry, out string message, out BuildingActionFailureKind failureKind)
    {
        message = string.Empty;
        failureKind = BuildingActionFailureKind.None;

        if (entry.ActionKind == BuildingActionKind.None)
        {
            message = "该建筑当前没有可执行操作。";
            failureKind = BuildingActionFailureKind.NotAvailable;
            return false;
        }

        if (!TryFindTile(entry, out AreaTileData? tile))
        {
            message = "未找到目标地点。";
            failureKind = BuildingActionFailureKind.NotFound;
            return false;
        }

        try
        {
            switch (entry.EntryType)
            {
                case ForceBuildingEntryType.Building:
                    return TryExecuteBuildingAction(tile!, entry.ActionKind, out message, out failureKind);

                case ForceBuildingEntryType.Road:
                    return TryExecuteRoadAction(tile!, entry.ActionKind, out message, out failureKind);

                default:
                    message = "未知条目类型。";
                    failureKind = BuildingActionFailureKind.NotAvailable;
                    return false;
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.Error(ex);
            message = "建筑操作失败，请查看日志。";
            failureKind = BuildingActionFailureKind.Error;
            return false;
        }
    }

    private static bool TryFindTile(ForceBuildingEntrySnapshot entry, out AreaTileData? foundTile)
    {
        foundTile = null;

        GameDataController? gameData = GameDataController.Instance;
        if (gameData?.gameSaveData?.WorldData == null)
            return false;

        foreach (AreaData? area in gameData.gameSaveData.WorldData.Areas)
        {
            if (area == null || area.areaID != entry.AreaId)
                continue;

            foreach (AreaTileData? tile in area.areaTiles)
            {
                if (tile == null)
                    continue;

                if (tile.row == entry.TileRow && tile.column == entry.TileColumn)
                {
                    foundTile = tile;
                    return true;
                }
            }
        }

        return false;
    }

    private static bool TryExecuteBuildingAction(
        AreaTileData tile,
        BuildingActionKind actionKind,
        out string message,
        out BuildingActionFailureKind failureKind)
    {
        message = string.Empty;
        failureKind = BuildingActionFailureKind.None;

        if (tile.building == null)
        {
            message = "未找到目标建筑。";
            failureKind = BuildingActionFailureKind.NotFound;
            return false;
        }

        GameController? controller = GameController.Instance;
        if (controller == null)
        {
            message = "游戏控制器未初始化。";
            failureKind = BuildingActionFailureKind.Error;
            return false;
        }

        AreaBuildingData targetBuilding = tile.building;
        switch (actionKind)
        {
            case BuildingActionKind.Upgrade:
                if (!controller.BuildingCanUpgrade(targetBuilding))
                {
                    message = "当前资源不足或条件不满足，无法升级。";
                    failureKind = BuildingActionFailureKind.ResourceShortage;
                    return false;
                }

                controller.BuildingUpgradeStart(targetBuilding, true);
                message = $"已尝试升级：{ForceBuildingService.GetDisplayBuildingName(targetBuilding)}";
                return true;

            case BuildingActionKind.Destroy:
                if (!controller.ObstacleCanDestroy(targetBuilding))
                {
                    message = "当前资源不足或条件不满足，无法拆除。";
                    failureKind = BuildingActionFailureKind.ResourceShortage;
                    return false;
                }

                controller.ObstacleDestroyStart(targetBuilding, true);
                message = $"已尝试拆除：{ForceBuildingService.GetDisplayBuildingName(targetBuilding)}";
                return true;

            default:
                message = "该建筑当前没有可执行操作。";
                failureKind = BuildingActionFailureKind.NotAvailable;
                return false;
        }
    }

    private static bool TryExecuteRoadAction(
        AreaTileData tile,
        BuildingActionKind actionKind,
        out string message,
        out BuildingActionFailureKind failureKind)
    {
        message = string.Empty;
        failureKind = BuildingActionFailureKind.None;

        if (actionKind != BuildingActionKind.Upgrade)
        {
            message = "道路当前没有可执行操作。";
            failureKind = BuildingActionFailureKind.NotAvailable;
            return false;
        }

        if (tile.areaRoadData == null)
        {
            message = "未找到目标道路。";
            failureKind = BuildingActionFailureKind.NotFound;
            return false;
        }

        AreaRoadData road = tile.areaRoadData;
        if (road.upgradeTimeLeft > 0)
        {
            message = "道路已经在升级中。";
            failureKind = BuildingActionFailureKind.NotAvailable;
            return false;
        }

        return TryExecuteRoadActionViaOriginalUi(tile, out message, out failureKind);
    }

    private static bool TryExecuteRoadActionViaOriginalUi(
        AreaTileData tile,
        out string message,
        out BuildingActionFailureKind failureKind)
    {
        message = string.Empty;
        failureKind = BuildingActionFailureKind.None;

        try
        {
            AreaController? areaController = AreaController.Instance;
            AreaBuildController? buildController = AreaBuildController.Instance;
            if (areaController == null || buildController == null)
            {
                message = "未找到原版建造控制器。";
                failureKind = BuildingActionFailureKind.Error;
                return false;
            }

            if (areaController.areaData == null || areaController.areaData.areaID != tile.areaID)
            {
                message = "请先进入该地区，再使用道路升级。";
                failureKind = BuildingActionFailureKind.NotAvailable;
                return false;
            }

            UnityEngine.GameObject? grid = areaController.FindGrid(tile);
            if (grid == null)
            {
                message = "未找到道路地块。";
                failureKind = BuildingActionFailureKind.NotFound;
                return false;
            }

            AreaUnitController? unitController = grid.GetComponent<AreaUnitController>();
            if (unitController == null)
            {
                message = "未找到道路地块控制器。";
                failureKind = BuildingActionFailureKind.Error;
                return false;
            }

            bool originalBuildMode = buildController.buildMode;
            EnterOriginalBuildMode(buildController);

            bool success = TryOpenRoadBuildMenuAndUpgrade(areaController, buildController, unitController, tile);
            CleanupRoadBuildUi(buildController, originalBuildMode);

            if (success)
            {
                message = "已尝试升级：道路";
                return true;
            }

            message = "原版未启动道路升级。";
            failureKind = BuildingActionFailureKind.NotAvailable;
            return false;
        }
        catch (Il2CppException)
        {
            message = "原版道路升级调用失败。";
            failureKind = BuildingActionFailureKind.Error;
        }
        catch (NullReferenceException)
        {
            message = "原版道路升级调用失败。";
            failureKind = BuildingActionFailureKind.Error;
        }

        return false;
    }

    private static void EnterOriginalBuildMode(AreaBuildController buildController)
    {
        if (buildController.buildMode)
        {
            buildController.CloseBuildMenu();
            return;
        }

        buildController.BuildModeButtonClicked();
        buildController.CloseBuildMenu();
    }

    private static bool TryOpenRoadBuildMenuAndUpgrade(
        AreaController areaController,
        AreaBuildController buildController,
        AreaUnitController unitController,
        AreaTileData tile)
    {
        for (int attempt = 0; attempt < 2; attempt++)
        {
            buildController.CloseBuildMenu();
            unitController.OnClick();

            if (tile.areaRoadData != null && tile.areaRoadData.upgradeTimeLeft > 0)
                return true;

            if (TryClickRoadUpgradeButton(buildController))
                return tile.areaRoadData != null && tile.areaRoadData.upgradeTimeLeft > 0;

            areaController.RefreshAreaBuildingChoiceInfo();
            areaController.FreshAreaInfo(true);
            Plugin.Log.Warning($"[道路升级] 第 {attempt + 1} 次未找到原版按钮。");
        }

        return false;
    }

    private static bool TryClickRoadUpgradeButton(AreaBuildController buildController)
    {
        UnityEngine.GameObject? choiceGrid = buildController.buildChoiceGrid;
        if (choiceGrid != null && TryClickSingleActiveChoiceButton(buildController, choiceGrid))
            return true;

        UnityEngine.GameObject? newPanel = buildController.buildNewPanel;
        return newPanel != null && TryClickSingleActiveNewButton(buildController, newPanel);
    }

    private static bool TryClickSingleActiveChoiceButton(AreaBuildController buildController, UnityEngine.GameObject root)
    {
        BuildChoiceButtonController[] buttons = root.GetComponentsInChildren<BuildChoiceButtonController>(true);
        List<BuildChoiceButtonController> activeButtons = new();

        foreach (BuildChoiceButtonController button in buttons)
        {
            if (button == null || button.gameObject == null || !button.gameObject.activeInHierarchy)
                continue;

            activeButtons.Add(button);
        }

        if (activeButtons.Count == 0)
            return false;

        BuildChoiceButtonController? targetButton = SelectRoadUpgradeChoiceButton(activeButtons);
        if (targetButton == null)
        {
            Plugin.Log.Warning($"[道路升级] BuildChoiceButton 激活数量={activeButtons.Count}; 已学习={RoadUpgradeLearningService.DescribeLearnedState()}; 选项={DescribeChoiceButtons(activeButtons)}");
            return false;
        }

        buildController.BuildChoiceButtonClicked(targetButton.gameObject);
        return true;
    }

    private static bool TryClickSingleActiveNewButton(AreaBuildController buildController, UnityEngine.GameObject root)
    {
        BuildNewButtonController[] buttons = root.GetComponentsInChildren<BuildNewButtonController>(true);
        List<BuildNewButtonController> activeButtons = new();

        foreach (BuildNewButtonController button in buttons)
        {
            if (button == null || button.gameObject == null || !button.gameObject.activeInHierarchy)
                continue;

            activeButtons.Add(button);
        }

        if (activeButtons.Count == 0)
            return false;

        BuildNewButtonController? targetButton = SelectRoadUpgradeNewButton(activeButtons);
        if (targetButton == null)
        {
            Plugin.Log.Warning($"[道路升级] BuildNewButton 激活数量={activeButtons.Count}; 已学习={RoadUpgradeLearningService.DescribeLearnedState()}; 选项={DescribeNewButtons(activeButtons)}");
            return false;
        }

        buildController.BuildNewButtonClicked(targetButton.gameObject);
        return true;
    }

    private static BuildChoiceButtonController? SelectRoadUpgradeChoiceButton(IReadOnlyList<BuildChoiceButtonController> buttons)
    {
        BuildChoiceButtonController? learnedButton = RoadUpgradeLearningService.TrySelectLearnedChoiceButton(buttons);
        if (learnedButton != null)
            return learnedButton;

        BuildChoiceButtonController? defaultButton = RoadUpgradeLearningService.TrySelectDefaultChoiceButton(buttons);
        if (defaultButton != null)
            return defaultButton;

        foreach (BuildChoiceButtonController button in buttons)
        {
            string text = GetButtonText(button.gameObject);
            if (text.Contains("升级", StringComparison.Ordinal))
                return button;
        }

        foreach (BuildChoiceButtonController button in buttons)
        {
            string text = GetButtonText(button.gameObject);
            if (text.Contains("道路", StringComparison.Ordinal))
                return button;
        }

        return buttons.Count == 1 ? buttons[0] : null;
    }

    private static BuildNewButtonController? SelectRoadUpgradeNewButton(IReadOnlyList<BuildNewButtonController> buttons)
    {
        BuildNewButtonController? learnedButton = RoadUpgradeLearningService.TrySelectLearnedNewButton(buttons);
        if (learnedButton != null)
            return learnedButton;

        BuildNewButtonController? defaultButton = RoadUpgradeLearningService.TrySelectDefaultNewButton(buttons);
        if (defaultButton != null)
            return defaultButton;

        foreach (BuildNewButtonController button in buttons)
        {
            string text = GetButtonText(button.gameObject);
            if (text.Contains("升级", StringComparison.Ordinal))
                return button;
        }

        return buttons.Count == 1 ? buttons[0] : null;
    }

    private static string DescribeChoiceButtons(IReadOnlyList<BuildChoiceButtonController> buttons)
    {
        return string.Join(" | ", buttons.Select(button => $"{button.gameObject.name}:{GetButtonText(button.gameObject)}:{DescribeButtonTree(button.gameObject)}"));
    }

    private static string DescribeNewButtons(IReadOnlyList<BuildNewButtonController> buttons)
    {
        return string.Join(" | ", buttons.Select(button => $"{button.gameObject.name}:{GetButtonText(button.gameObject)}:{DescribeButtonTree(button.gameObject)}"));
    }

    private static string GetButtonText(UnityEngine.GameObject button)
    {
        UILabel[] labels = button.GetComponentsInChildren<UILabel>(true);
        foreach (UILabel label in labels)
        {
            if (label == null)
                continue;

            string text = label.text ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(text))
                return text.Trim();
        }

        return string.Empty;
    }

    private static string DescribeButtonTree(UnityEngine.GameObject button)
    {
        Transform[] transforms = button.GetComponentsInChildren<Transform>(true);
        List<string> parts = new();

        foreach (Transform transform in transforms)
        {
            if (transform == null || transform.gameObject == null)
                continue;

            string componentNames = string.Join(",", transform.gameObject
                .GetComponents<UnityEngine.Component>()
                .Where(static component => component != null)
                .Select(static component => component!.GetType().Name));

            string labelText = GetDirectLabelText(transform.gameObject);
            string labelPart = string.IsNullOrWhiteSpace(labelText) ? string.Empty : $"[{labelText}]";
            parts.Add($"{transform.name}{labelPart}<{componentNames}>");
        }

        return string.Join(">", parts);
    }

    private static string GetDirectLabelText(UnityEngine.GameObject gameObject)
    {
        UILabel? label = gameObject.GetComponent<UILabel>();
        if (label == null)
            return string.Empty;

        string text = label.text ?? string.Empty;
        return text.Trim();
    }

    private static void CleanupRoadBuildUi(AreaBuildController buildController, bool originalBuildMode)
    {
        try
        {
            buildController.CloseBuildMenu();
            if (!originalBuildMode)
                buildController.ChangeBuildMode(false);
        }
        catch (Il2CppException)
        {
        }
        catch (NullReferenceException)
        {
        }
    }
}

internal enum BuildingActionFailureKind
{
    None = 0,
    NotAvailable = 1,
    NotFound = 2,
    ResourceShortage = 3,
    Error = 4
}
