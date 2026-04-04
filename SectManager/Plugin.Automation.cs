using Il2Cpp;
using UnityEngine;

namespace SectManagerMod;

public partial class Plugin
{
    private const float AutoActionIntervalSeconds = 0.6f;

    private readonly Queue<QueuedAutoAction> _autoActionQueue = new();
    private readonly HashSet<string> _queuedAutoActionKeys = new();
    private float _nextAutoActionTime;

    private void PollWorldDateAndRunAutomation()
    {
        int dateKey = GetWorldDateKey();
        if (dateKey > 0 && dateKey != _lastObservedDateKey)
        {
            bool hadPreviousDate = _lastObservedDateKey > 0;
            _lastObservedDateKey = dateKey;

            if (hadPreviousDate)
                QueueAutoBuildingActions(dateKey);
        }

        ProcessAutoActionQueue();
    }

    private int GetWorldDateKey()
    {
        GameDataController? gameData = GameDataController.Instance;
        TimeData? time = gameData?.gameSaveData?.WorldData?.worldTime;
        if (time == null)
            return -1;

        return time.year * 10000 + time.month * 100 + time.day;
    }

    private void QueueAutoBuildingActions(int dateKey)
    {
        ClearAutoActionQueue();

        ForceBuildingSnapshot snapshot;
        try
        {
            snapshot = ForceBuildingService.CaptureCurrentForceBuildings();
        }
        catch (Exception ex)
        {
            Log.Error(ex);
            return;
        }

        foreach (ForceBuildingAreaSnapshot area in snapshot.Areas)
        {
            bool areaAutoUpgradeEnabled = IsAreaAutoUpgradeEnabled(area.AreaId);
            bool areaAutoRoadUpgradeEnabled = IsAreaAutoRoadUpgradeEnabled(area.AreaId);
            bool areaAutoDestroyEnabled = IsAreaAutoDestroyEnabled(area.AreaId);
            if (!areaAutoUpgradeEnabled && !areaAutoRoadUpgradeEnabled && !areaAutoDestroyEnabled)
                continue;

            foreach (ForceBuildingEntrySnapshot entry in area.Entries)
            {
                if (entry.ActionKind == BuildingActionKind.Upgrade)
                {
                    if (entry.EntryType != ForceBuildingEntryType.Road && areaAutoUpgradeEnabled)
                    {
                        EnqueueAutoAction(entry);
                        continue;
                    }

                    if (entry.EntryType == ForceBuildingEntryType.Road && areaAutoRoadUpgradeEnabled && CanAutoUpgradeRoad(area.AreaId))
                    {
                        EnqueueAutoAction(entry);
                        continue;
                    }
                }

                if (entry.ActionKind == BuildingActionKind.Destroy && areaAutoDestroyEnabled)
                    EnqueueAutoAction(entry);
            }
        }

        _nextAutoActionTime = Time.unscaledTime + 0.15f;
    }

    private void ProcessAutoActionQueue()
    {
        if (_autoActionQueue.Count == 0)
            return;

        if (Time.unscaledTime < _nextAutoActionTime)
            return;

        ForceBuildingSnapshot snapshot;
        try
        {
            snapshot = ForceBuildingService.CaptureCurrentForceBuildings();
        }
        catch (Exception ex)
        {
            Log.Error(ex);
            ClearAutoActionQueue();
            return;
        }

        while (_autoActionQueue.Count > 0)
        {
            QueuedAutoAction queued = _autoActionQueue.Dequeue();
            _queuedAutoActionKeys.Remove(queued.Key);

            if (!TryResolveQueuedAction(snapshot, queued, out ForceBuildingEntrySnapshot? entry))
                continue;

            if (BuildingActionService.TryExecute(entry!, out string message, out _))
                Log.Msg("[自动处理] " + message);
            else
                Log.Warning("[自动处理] " + message);

            _nextAutoActionTime = Time.unscaledTime + AutoActionIntervalSeconds;
            if (_showWindow)
                RefreshSnapshot(true);
            return;
        }

        if (_showWindow)
            RefreshSnapshot(true);
    }

    private bool TryResolveQueuedAction(
        ForceBuildingSnapshot snapshot,
        QueuedAutoAction queued,
        out ForceBuildingEntrySnapshot? entry)
    {
        entry = null;

        foreach (ForceBuildingAreaSnapshot area in snapshot.Areas)
        {
            if (area.AreaId != queued.AreaId)
                continue;

            bool areaAutoUpgradeEnabled = IsAreaAutoUpgradeEnabled(area.AreaId);
            bool areaAutoRoadUpgradeEnabled = IsAreaAutoRoadUpgradeEnabled(area.AreaId);
            bool areaAutoDestroyEnabled = IsAreaAutoDestroyEnabled(area.AreaId);

            foreach (ForceBuildingEntrySnapshot candidate in area.Entries)
            {
                if (candidate.AreaId != queued.AreaId
                    || candidate.TileRow != queued.TileRow
                    || candidate.TileColumn != queued.TileColumn
                    || candidate.EntryType != queued.EntryType
                    || candidate.ActionKind != queued.ActionKind)
                {
                    continue;
                }

                if (candidate.ActionKind == BuildingActionKind.Upgrade)
                {
                    if (candidate.EntryType != ForceBuildingEntryType.Road && areaAutoUpgradeEnabled)
                    {
                        entry = candidate;
                        return true;
                    }

                    if (candidate.EntryType == ForceBuildingEntryType.Road && areaAutoRoadUpgradeEnabled && CanAutoUpgradeRoad(area.AreaId))
                    {
                        entry = candidate;
                        return true;
                    }
                }

                if (candidate.ActionKind == BuildingActionKind.Destroy && areaAutoDestroyEnabled)
                {
                    entry = candidate;
                    return true;
                }
            }

            break;
        }

        return false;
    }

    private void EnqueueAutoAction(ForceBuildingEntrySnapshot entry)
    {
        QueuedAutoAction queued = new(
            entry.AreaId,
            entry.TileRow,
            entry.TileColumn,
            entry.EntryType,
            entry.ActionKind);

        if (!_queuedAutoActionKeys.Add(queued.Key))
            return;

        _autoActionQueue.Enqueue(queued);
    }

    private void ClearAutoActionQueue()
    {
        _autoActionQueue.Clear();
        _queuedAutoActionKeys.Clear();
    }

    private bool CanAutoUpgradeRoad(int areaId)
    {
        if (!RoadUpgradeLearningService.HasLearnedRoadUpgradeButton())
            return false;

        AreaController? areaController = AreaController.Instance;
        return areaController?.areaData != null && areaController.areaData.areaID == areaId;
    }

    private readonly record struct QueuedAutoAction(
        int AreaId,
        int TileRow,
        int TileColumn,
        ForceBuildingEntryType EntryType,
        BuildingActionKind ActionKind)
    {
        public string Key => $"{AreaId}:{TileRow}:{TileColumn}:{(int)EntryType}:{(int)ActionKind}";
    }
}
