using Il2Cpp;
using UnityEngine;
using ItemDataList = Il2CppSystem.Collections.Generic.List<Il2Cpp.ItemData>;
using ItemIconList = System.Collections.Generic.List<Il2Cpp.ItemIconController>;
using StringSet = System.Collections.Generic.HashSet<string>;

namespace ExpMultiplierMod;

internal static class FightMatchRewardHandlers
{
    public static bool IsFightMatchUiVisible()
    {
        var controller = FightMatchController.Instance;
        return controller != null
            && controller.fightMatchPanel != null
            && controller.fightMatchPanel.activeInHierarchy
            && controller.rewardList != null
            && controller.rewardList.Count > 0;
    }

    public static bool TryRefreshFightMatchReward(out string statusMsg)
    {
        var controller = FightMatchController.Instance;
        if (controller == null || controller.fightMatchPanel == null || !controller.fightMatchPanel.activeInHierarchy)
        {
            statusMsg = "❌ 未检测到比武大会界面";
            return false;
        }

        if (controller.rewardList == null || controller.rewardList.Count == 0)
        {
            statusMsg = "❌ 当前尚未生成可刷新的奖励";
            return false;
        }

        var oldRewardList = controller.rewardList;
        string beforeSignature = BuildRewardSignature(oldRewardList);

        ItemDataList? newRewardList = null;
        try
        {
            newRewardList = FightMatchController.GenerateFightMatchRewardItemList(
                controller.fightMatchType,
                controller.matchDifficulty,
                controller.isForceMatch,
                controller.isForceGroupMatch);
        }
        catch (System.Exception ex)
        {
            Plugin.LOG.Warning($"GenerateFightMatchRewardItemList 调用失败: {ex.Message}");
        }

        if (newRewardList == null || newRewardList.Count == 0)
        {
            statusMsg = "❌ 刷新比武奖励失败";
            return false;
        }

        controller.rewardList = newRewardList;
        RefreshFightMatchUi(controller);
        int refreshedIconCount = RefreshRewardIcons(controller, oldRewardList, newRewardList);
        string afterSignature = BuildRewardSignature(newRewardList);

        if (beforeSignature == afterSignature)
        {
            statusMsg = refreshedIconCount > 0
                ? "⚠ 已刷新奖励，但本次结果未变化"
                : "⚠ 已刷新奖励数据，但界面图标未定位到";
            return true;
        }

        statusMsg = refreshedIconCount > 0
            ? "✅ 已刷新比武大会奖励"
            : "✅ 已刷新比武奖励数据，请切换一下界面查看";
        return true;
    }

    private static int RefreshRewardIcons(FightMatchController controller, ItemDataList oldRewardList, ItemDataList newRewardList)
    {
        if (controller.fightMatchPanel == null)
            return 0;

        var icons = controller.fightMatchPanel.GetComponentsInChildren<ItemIconController>(true);
        if (icons == null || icons.Length == 0)
            return 0;

        var candidateIcons = CollectRewardIcons(icons, oldRewardList);
        if (candidateIcons.Count == 0)
        {
            for (int i = 0; i < icons.Length; i++)
            {
                var icon = icons[i];
                if (icon != null)
                    candidateIcons.Add(icon);
            }
        }

        int refreshCount = Mathf.Min(candidateIcons.Count, newRewardList.Count);
        for (int i = 0; i < refreshCount; i++)
            ApplyRewardToIcon(candidateIcons[i], newRewardList[i]);

        return refreshCount;
    }

    private static void RefreshFightMatchUi(FightMatchController controller)
    {
        try
        {
            controller.SetRound(controller.fightRound);
        }
        catch (System.Exception ex)
        {
            Plugin.LOG.Warning($"SetRound 刷新比武界面失败: {ex.Message}");
        }

        try
        {
            int nextId = controller.nextFightMatchCouple != null ? controller.nextFightMatchCouple.id : -1;
            controller.RefreshNextButton(nextId);
        }
        catch (System.Exception ex)
        {
            Plugin.LOG.Warning($"RefreshNextButton 刷新比武界面失败: {ex.Message}");
        }
    }

    private static ItemIconList CollectRewardIcons(ItemIconController[] icons, ItemDataList oldRewardList)
    {
        var result = new ItemIconList();
        var rewardKeys = new StringSet();
        for (int i = 0; i < oldRewardList.Count; i++)
        {
            var item = oldRewardList[i];
            if (item != null)
                rewardKeys.Add(BuildItemKey(item));
        }

        if (rewardKeys.Count == 0)
            return result;

        for (int i = 0; i < icons.Length; i++)
        {
            var icon = icons[i];
            if (icon == null || icon.itemData == null)
                continue;

            if (rewardKeys.Contains(BuildItemKey(icon.itemData)))
                result.Add(icon);
        }

        return result;
    }

    private static void ApplyRewardToIcon(ItemIconController icon, ItemData item)
    {
        icon.itemData = item;
        icon.needRefreshPriceIcon = true;
        icon.inited = false;
        icon.AutoSetName();

        if (icon.gameObject != null)
        {
            icon.gameObject.SetActive(false);
            icon.gameObject.SetActive(true);
        }
    }

    private static string BuildRewardSignature(ItemDataList rewardList)
    {
        if (rewardList == null || rewardList.Count == 0)
            return string.Empty;

        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < rewardList.Count; i++)
        {
            var item = rewardList[i];
            sb.Append(BuildItemKey(item)).Append('|');
        }

        return sb.ToString();
    }

    private static string BuildItemKey(ItemData? item)
    {
        if (item == null)
            return "null";

        var sb = new System.Text.StringBuilder();
        sb.Append(item.itemID).Append(':')
          .Append(item.itemLv).Append(':')
          .Append(item.rareLv).Append(':')
          .Append(item.subType).Append(':')
          .Append(item.value);

        if (item.equipmentData != null)
        {
            sb.Append(':').Append(item.equipmentData.littleType)
              .Append(':').Append(item.equipmentData.attriType);
        }

        return sb.ToString();
    }
}
