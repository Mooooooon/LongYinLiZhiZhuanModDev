using Il2Cpp;
using UnityEngine;

namespace ExpMultiplierMod;

public partial class Plugin
{
    private static int GetMaterialPurchaseRareLevel()
    {
        return Math.Max(0, Math.Min(5, Instance.MaterialPurchaseMinRareLv.Value));
    }

    private static int GetMaterialPurchaseItemLevel()
    {
        return Math.Max(0, Math.Min(5, Instance.MaterialPurchaseMinItemLv.Value));
    }

    private static string GetRareLevelName(int rareLv)
    {
        return rareLv switch
        {
            <= 0 => "残品",
            1 => "下品",
            2 => "中品",
            3 => "上品",
            4 => "珍品",
            _ => "极品",
        };
    }

    private static Color GetRareLevelColor(int rareLv)
    {
        return GetTierColor(rareLv);
    }

    private static string GetItemLevelName(int itemLv)
    {
        return Math.Max(0, Math.Min(5, itemLv)) switch
        {
            0 => "劣质",
            1 => "普通",
            2 => "优质",
            3 => "精良",
            4 => "完美",
            _ => "绝世",
        };
    }

    private static Color GetItemLevelColor(int itemLv)
    {
        return GetTierColor(itemLv);
    }

    private static Color GetTierColor(int level)
    {
        return Math.Max(0, Math.Min(5, level)) switch
        {
            0 => new Color(0.35f, 0.35f, 0.35f, 1f),
            1 => new Color(0.11f, 0.55f, 0.20f, 1f),
            2 => new Color(0.13f, 0.39f, 0.82f, 1f),
            3 => new Color(0.52f, 0.22f, 0.72f, 1f),
            4 => new Color(0.86f, 0.46f, 0.08f, 1f),
            _ => new Color(0.76f, 0.10f, 0.10f, 1f),
        };
    }

    private void RefreshAuction()
    {
        var auc = AuctionController.Instance;
        var plot = PlotController._instance;

        if (auc == null || plot == null)
        {
            ShowStatus("❌ 未检测到拍卖会，请先进入拍卖会界面");
            LOG.Warning("RefreshAuction: AuctionController 或 PlotController 为 null");
            return;
        }

        foreach (var gm in auc.auctionItemIconList)
            if (gm != null) UnityEngine.Object.Destroy(gm);
        auc.auctionItemIconList.Clear();

        foreach (var gm in auc.heroIconList)
            if (gm != null) UnityEngine.Object.Destroy(gm);
        auc.heroIconList.Clear();

        var itemListData = new ItemListData();
        plot.GenerateAuctionItem(itemListData, auc.auctionDifficulty, null, -1);

        auc.RestartAuction(
            auc.heroList, itemListData, auc.playerSellItem,
            auc.endMatchCallPlot, auc.auctionDifficulty,
            auc.havePlayer, auc.auctionKeeper
        );

        ShowStatus("✅ 拍卖会商品已刷新！");
    }

    private void AutoSelectTreasure()
    {
        var imc = IdentifyMatchController.Instance;
        if (imc == null || imc.identifyMatchUIPanel == null || !imc.identifyMatchUIPanel.activeInHierarchy)
        {
            ShowStatus("❌ 未检测到鉴宝界面，请先开启鉴宝");
            return;
        }

        var icons = imc.identifyMatchUIPanel.GetComponentsInChildren<ItemIconController>();
        if (icons == null || icons.Length == 0)
        {
            ShowStatus("❌ 当前界面未找到任何物品");
            return;
        }

        ItemIconController? bestIcon = null;
        int maxPrice = -1;

        foreach (var icon in icons)
        {
            if (icon != null && icon.itemData != null && icon.itemData.type == ItemType.Treasure)
            {
                int price = icon.itemData.GetTreasureRealValue();
                if (price > maxPrice)
                {
                    maxPrice = price;
                    bestIcon = icon;
                }
            }
        }

        if (bestIcon != null)
        {
            imc.SetNowChooseTreasure(bestIcon.gameObject);
            ShowStatus($"✅ 已选中最值钱的珍宝！(真实价值:{maxPrice})");
        }
        else
        {
            ShowStatus("❌ 面板里没有找到珍宝");
        }
    }

    private void AutoBuyTreasures()
    {
        var tradeUI = TradeUIController.Instance;
        if (tradeUI == null || tradeUI.tradeUI == null || !tradeUI.tradeUI.activeInHierarchy)
        {
            ShowStatus("❌ 未处于交易/商店界面，请先打开商店");
            return;
        }

        if (tradeUI.rightList == null)
            return;

        var icons = tradeUI.rightList.GetComponentsInChildren<ItemIconController>();
        if (icons == null || icons.Length == 0)
        {
            ShowStatus("❌ 商店中暂无商品");
            return;
        }

        int count = 0;
        foreach (var icon in icons)
        {
            if (icon == null || icon.itemData == null || icon.itemData.type != ItemType.Treasure)
                continue;

            int playerPrice = icon.itemData.GetTreasureValue();
            int realValue = icon.itemData.GetTreasureRealValue();
            int baseValue = icon.itemData.value;
            int getPriceTrue = icon.GetItemPrice(true);

            int storePrice = getPriceTrue;
            if (storePrice <= 0)
                storePrice = baseValue;

            float sellPriceRate = TreasureSellPriceRate.Value;
            float targetValue = realValue * sellPriceRate;
            float requiredCost = storePrice * TreasureProfitRate.Value;
            float estimatedProfit = targetValue - storePrice;
            if (storePrice <= 0 || requiredCost >= targetValue || estimatedProfit <= TreasureMinProfit.Value)
                continue;

            tradeUI.TradeIconClicked(icon.gameObject);
            count++;
        }

        if (count > 0)
        {
            ShowStatus($"✅ 已挑选 {count} 件有利可图的珍宝到交易区！");
        }
        else
        {
            ShowStatus("❌ 商店中没有符合捡漏条件的珍宝");
        }
    }

    private void AutoBuyMaterials()
    {
        var tradeUI = TradeUIController.Instance;
        if (tradeUI == null || tradeUI.tradeUI == null || !tradeUI.tradeUI.activeInHierarchy)
        {
            ShowStatus("❌ 未处于交易/商店界面，请先打开商店");
            return;
        }

        if (tradeUI.rightList == null)
            return;

        var icons = tradeUI.rightList.GetComponentsInChildren<ItemIconController>();
        if (icons == null || icons.Length == 0)
        {
            ShowStatus("❌ 商店中暂无商品");
            return;
        }

        int minRareLv = GetMaterialPurchaseRareLevel();
        int minItemLv = GetMaterialPurchaseItemLevel();
        int foundMaterialCount = 0;
        int selectedCount = 0;

        foreach (var icon in icons)
        {
            if (icon == null || icon.itemData == null || icon.itemData.type != ItemType.Material)
                continue;

            foundMaterialCount++;

            int rareLv = icon.itemData.rareLv;
            int itemLv = icon.itemData.itemLv;
            if (rareLv < minRareLv || itemLv < minItemLv)
                continue;

            tradeUI.TradeIconClicked(icon.gameObject);
            selectedCount++;
        }

        if (foundMaterialCount == 0)
        {
            ShowStatus("❌ 当前商店页没有材料，请先切到材料页");
            return;
        }

        if (selectedCount > 0)
        {
            ShowStatus($"✅ 已选中 {selectedCount} 件品级≥{GetRareLevelName(minRareLv)}({minRareLv}) 且等级≥{GetItemLevelName(minItemLv)}({minItemLv}) 的材料");
        }
        else
        {
            ShowStatus($"❌ 当前商店没有满足品级≥{GetRareLevelName(minRareLv)}({minRareLv}) 且等级≥{GetItemLevelName(minItemLv)}({minItemLv}) 的材料");
        }
    }
}
