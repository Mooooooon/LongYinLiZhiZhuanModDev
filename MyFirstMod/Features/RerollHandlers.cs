using Il2Cpp;
using UnityEngine;

namespace ExpMultiplierMod;

internal static class RerollHandlers
{
    private static bool _breakthroughChoicesReady;
    private static CraftUIController? _craftSessionController;
    private static System.Collections.Generic.List<CraftResultSeed>? _craftResultSeeds;
    private static readonly System.Collections.Generic.HashSet<string> _craftKnownSignatures = new();

    private sealed class CraftResultSeed
    {
        public ItemData? OriginalItem { get; init; }
        public int CraftType { get; init; }
        public int TargetSubType { get; init; }
        public int TargetWeaponType { get; init; }
        public int TargetFoodSubType { get; init; }
        public int ItemType { get; init; }
        public int ItemLevel { get; init; }
        public int SubType { get; init; }
        public int Value { get; init; }
        public int LittleType { get; init; }
        public int AttriType { get; init; }
    }

    public static bool IsBreakthroughUiVisible()
    {
        var btc = BreakThroughController.Instance;
        if (btc == null || btc.breakThroughPanel == null || !btc.breakThroughPanel.activeInHierarchy)
        {
            _breakthroughChoicesReady = false;
            return false;
        }

        return _breakthroughChoicesReady && HasVisibleBreakthroughChoices(btc);
    }

    public static bool IsForgeEquipUiVisible()
    {
        var sec = SpeEnhanceEquipController.Instance;
        if (sec != null && sec.speEnhanceEquipUI != null && sec.speEnhanceEquipUI.activeInHierarchy && HasSpeEnhanceChoices(sec))
            return true;

        var craft = CraftUIController.Instance;
        if (IsCraftUiVisible(craft) && HasCraftResults(craft!))
            return true;

        ResetCraftRerollSession();

        return false;
    }

    public static string GetCraftRerollButtonTitle()
    {
        var sec = SpeEnhanceEquipController.Instance;
        if (sec != null && sec.speEnhanceEquipUI != null && sec.speEnhanceEquipUI.activeInHierarchy)
            return "🛠 锻造重ROLL";

        var craft = CraftUIController.Instance;
        string actionName = GetCraftActionName(craft);
        string icon = GetCraftRerollIcon(craft);
        return $"{icon} {actionName}重ROLL";
    }

    public static bool TryRerollBreakthrough(out string statusMsg)
    {
        var btc = BreakThroughController.Instance;
        if (btc == null || btc.breakThroughPanel == null || !btc.breakThroughPanel.activeInHierarchy)
        {
            statusMsg = "❌ 未处于突破选择界面，无法重试";
            return false;
        }

        if (btc.breakThroughPos == null)
        {
            statusMsg = "❌ 未找到突破选项容器";
            return false;
        }

        if (!HasVisibleBreakthroughChoices(btc))
        {
            statusMsg = "❌ 当前尚未生成突破选项";
            return false;
        }

        var oldChoices = btc.breakThroughPos.GetComponentsInChildren<BreakThroughChoiceController>();
        foreach (var choice in oldChoices)
        {
            if (choice != null && choice.gameObject != null)
                UnityEngine.Object.Destroy(choice.gameObject);
        }

        btc.StartShowBreakChoice();
        statusMsg = "✅ 已为您重新生成突破选项！";
        return true;
    }

    public static bool TryRerollForgeEquipment(out string statusMsg)
    {
        if (TryRerollSpeEnhance(out statusMsg))
            return true;

        if (TryRerollCraftResult(out statusMsg))
            return true;

        if (TryRerollEnhanceResult(out statusMsg))
            return true;

        statusMsg = "❌ 未处于锻造装备界面，无法重试";
        return false;
    }

    private static bool TryRerollSpeEnhance(out string statusMsg)
    {
        var sec = SpeEnhanceEquipController.Instance;
        if (sec == null || sec.speEnhanceEquipUI == null || !sec.speEnhanceEquipUI.activeInHierarchy)
        {
            statusMsg = "";
            return false;
        }

        if (sec.enhanceChoiceGrid == null)
        {
            statusMsg = "❌ 未找到锻造选项容器";
            return false;
        }

        var oldChoices = sec.enhanceChoiceGrid.GetComponentsInChildren<SpeEnhanceEquipChoiceController>();
        if (!HasSpeEnhanceChoices(sec) || oldChoices == null || oldChoices.Length == 0)
        {
            statusMsg = "❌ 当前尚未生成锻造选项";
            return false;
        }

        sec.ClearAllChoice();
        sec.GenerateChoice();
        sec.RefreshEnhanceButtonState();

        statusMsg = "✅ 已为您重新生成锻造装备选项！";
        return true;
    }

    private static bool TryRerollCraftResult(out string statusMsg)
    {
        var craft = CraftUIController.Instance;
        if (!IsCraftUiVisible(craft))
        {
            ResetCraftRerollSession();
            statusMsg = "";
            return false;
        }

        try
        {
            if (!HasCraftResults(craft))
            {
                ResetCraftRerollSession();
                statusMsg = $"❌ 当前尚未生成可重ROLL的{GetCraftActionName(craft)}候选";
                return false;
            }

            var beforeSignature = BuildCraftResultSignature(craft.craftResultList);
            EnsureCraftRerollSession(craft, beforeSignature);

            // 只重建候选数据，不调用 CraftButtonClicked，避免扣钱/扣材料/扣时间。
            bool forcedChanged = ForceReplaceCraftResultList(craft);
            var afterSignature = BuildCraftResultSignature(craft.craftResultList);

            if (!forcedChanged || beforeSignature == afterSignature)
            {
                statusMsg = "⚠ 已触发重ROLL，但当前材料组合结果固定，暂未变化";
                return true;
            }

            statusMsg = $"✅ 已重ROLL{GetCraftActionName(craft)}候选（不消耗金钱/材料/时间）";
            return true;
        }
        catch (System.Exception ex)
        {
            Plugin.LOG.Warning($"TryRerollCraftResult 失败: {ex.Message}");
            statusMsg = $"❌ {GetCraftActionName(craft)}重ROLL失败，请先完成材料选择";
            return false;
        }
    }

    private static bool TryRerollEnhanceResult(out string statusMsg)
    {
        var enhance = EnhanceUIController.Instance;
        if (enhance == null || enhance.enhanceUIPanel == null || !enhance.enhanceUIPanel.activeInHierarchy)
        {
            statusMsg = "";
            return false;
        }

        // 普通强化界面没有显式“候选项列表”，只能刷新面板数值。
        enhance.Update();
        statusMsg = "✅ 已刷新强化面板状态";
        return true;
    }

    private static string BuildCraftResultSignature(Il2CppSystem.Collections.Generic.List<ItemData>? list)
    {
        if (list == null || list.Count == 0)
            return string.Empty;

        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < list.Count; i++)
        {
            var item = list[i];
            if (item == null)
            {
                sb.Append("null|");
                continue;
            }

            sb.Append(item.itemID).Append(':')
              .Append(item.itemLv).Append(':')
              .Append(item.rareLv).Append(':')
              .Append(item.subType).Append(':')
              .Append(item.value);

            var eq = item.equipmentData;
            if (eq != null)
            {
                sb.Append(':').Append(eq.littleType)
                  .Append(':').Append(eq.attriType)
                  .Append(':').Append(eq.GetExtraAddName());
            }

            sb.Append('|');
        }

        return sb.ToString();
    }

    private static bool ForceReplaceCraftResultList(CraftUIController craft)
    {
        if (_craftResultSeeds == null || _craftResultSeeds.Count == 0)
            return false;

        var game = GameController._instance;
        if (game == null)
            return false;

        HeroData? targetHero = null;
        var heroDetail = HeroDetailController._instance;
        if (heroDetail != null)
            targetHero = heroDetail.nowShowHero;

        var newList = new Il2CppSystem.Collections.Generic.List<ItemData>();
        bool changed = false;

        for (int i = 0; i < _craftResultSeeds.Count; i++)
        {
            var seed = _craftResultSeeds[i];
            if (seed.OriginalItem == null)
            {
                continue;
            }

            int subType = ResolveCraftTargetSubType(seed);
            int littleType = ResolveCraftTargetLittleType(seed, subType);
            int weaponType = ResolveCraftTargetWeaponType(seed, subType);

            var rebuilt = RebuildCraftResultItem(game, seed, targetHero, subType, littleType, weaponType);

            if (rebuilt != null)
            {
                newList.Add(rebuilt);
                changed = true;
            }
            else
            {
                newList.Add(seed.OriginalItem);
            }
        }

        if (!changed)
            return false;

        craft.craftResultList = newList;
        string afterSignature = BuildCraftResultSignature(newList);
        if (!string.IsNullOrEmpty(afterSignature))
            _craftKnownSignatures.Add(afterSignature);
        craft.ShowCraftResultChoosePanel();
        return true;
    }

    public static void MarkBreakthroughChoicesReady(bool ready)
    {
        _breakthroughChoicesReady = ready;
    }

    private static bool HasVisibleBreakthroughChoices(BreakThroughController btc)
    {
        if (btc.breakThroughPos == null)
            return false;

        var choices = btc.breakThroughPos.GetComponentsInChildren<BreakThroughChoiceController>(true);
        if (choices == null || choices.Length == 0)
            return false;

        foreach (var choice in choices)
        {
            if (choice != null && choice.gameObject != null && choice.gameObject.activeInHierarchy)
                return true;
        }

        return false;
    }

    private static bool HasSpeEnhanceChoices(SpeEnhanceEquipController sec)
    {
        return sec.enhanceChoiceGrid != null
            && sec.enhanceChoiceGrid.transform != null
            && sec.enhanceChoiceGrid.transform.childCount > 0;
    }

    private static bool HasCraftResults(CraftUIController craft)
    {
        return craft.craftResultList != null && craft.craftResultList.Count > 0;
    }

    private static bool IsCraftUiVisible(CraftUIController? craft)
    {
        return craft != null
            && craft.creaftUIPanel != null
            && craft.creaftUIPanel.activeInHierarchy;
    }

    private static void EnsureCraftRerollSession(CraftUIController craft, string currentSignature)
    {
        if (_craftSessionController == craft
            && _craftResultSeeds != null
            && _craftResultSeeds.Count > 0
            && !string.IsNullOrEmpty(currentSignature)
            && _craftKnownSignatures.Contains(currentSignature))
            return;

        _craftSessionController = craft;
        _craftResultSeeds = SnapshotCraftResultList(craft);
        _craftKnownSignatures.Clear();
        if (!string.IsNullOrEmpty(currentSignature))
            _craftKnownSignatures.Add(currentSignature);
    }

    private static System.Collections.Generic.List<CraftResultSeed> SnapshotCraftResultList(CraftUIController craft)
    {
        var seeds = new System.Collections.Generic.List<CraftResultSeed>();
        var list = craft.craftResultList;
        if (list == null)
            return seeds;

        for (int i = 0; i < list.Count; i++)
        {
            var item = list[i];
            if (item == null)
                continue;

            var eq = item.equipmentData;
            seeds.Add(new CraftResultSeed
            {
                OriginalItem = item,
                CraftType = (int)craft.craftType,
                TargetSubType = craft.targetSubType,
                TargetWeaponType = craft.targetWeaponType,
                TargetFoodSubType = craft.targetFoodSubType,
                ItemType = (int)item.type,
                ItemLevel = item.itemLv,
                SubType = item.subType,
                Value = item.value,
                LittleType = eq != null ? eq.littleType : -1,
                AttriType = eq != null ? eq.attriType : -1
            });
        }

        return seeds;
    }

    private static void ResetCraftRerollSession()
    {
        _craftSessionController = null;
        _craftResultSeeds = null;
        _craftKnownSignatures.Clear();
    }

    private static int ResolveCraftTargetSubType(CraftResultSeed seed)
    {
        if (seed.CraftType == (int)CraftType.Equipment && seed.TargetSubType >= 0)
            return seed.TargetSubType;

        return seed.SubType;
    }

    private static int ResolveCraftTargetLittleType(CraftResultSeed seed, int resolvedSubType)
    {
        if (IsCraftWeaponSeed(seed, resolvedSubType))
            return -1;

        if (IsFoodCraftType(seed.CraftType) && seed.TargetFoodSubType >= 0)
            return seed.TargetFoodSubType;

        return seed.LittleType;
    }

    private static int ResolveCraftTargetWeaponType(CraftResultSeed seed, int resolvedSubType)
    {
        if (seed.CraftType == (int)CraftType.Equipment
            && resolvedSubType == seed.TargetSubType
            && IsWeaponTargetType(seed.TargetWeaponType))
            return seed.TargetWeaponType;

        return seed.AttriType;
    }

    private static ItemData? RebuildCraftResultItem(
        GameController game,
        CraftResultSeed seed,
        HeroData? targetHero,
        int subType,
        int littleType,
        int weaponType)
    {
        return game.GenerateRandomItemValue(
            seed.Value,
            seed.ItemType,
            1f,
            subType,
            littleType,
            targetHero,
            weaponType
        );
    }

    private static bool IsCraftWeaponSeed(CraftResultSeed seed, int resolvedSubType)
    {
        return seed.CraftType == (int)CraftType.Equipment
            && IsWeaponSubType(resolvedSubType)
            && resolvedSubType == seed.TargetSubType
            && IsWeaponTargetType(seed.TargetWeaponType);
    }

    private static bool IsWeaponSubType(int subType)
    {
        return subType == 0;
    }

    private static bool IsWeaponTargetType(int targetWeaponType)
    {
        return targetWeaponType >= 0 && targetWeaponType <= 5;
    }

    private static string GetCraftActionName(CraftUIController? craft)
    {
        if (craft == null)
            return "制作";

        return GetCraftActionName((int)craft.craftType);
    }

    private static string GetCraftActionName(int craftType)
    {
        if (craftType == (int)CraftType.Equipment)
            return "锻造";
        if (IsMedicineCraftType(craftType))
            return "炼药";
        if (IsFoodCraftType(craftType))
            return "烹饪";
        return "制作";
    }

    private static string GetCraftRerollIcon(CraftUIController? craft)
    {
        if (craft == null)
            return "🧪";

        int craftType = (int)craft.craftType;
        if (craftType == (int)CraftType.Equipment)
            return "🛠";
        if (IsMedicineCraftType(craftType))
            return "⚗";
        if (IsFoodCraftType(craftType))
            return "🍳";
        return "🧪";
    }

    private static bool IsMedicineCraftType(int craftType)
    {
        return CraftTypeNameMatches(craftType, "Medicine", "Med", "Alchemy");
    }

    private static bool IsFoodCraftType(int craftType)
    {
        return CraftTypeNameMatches(craftType, "Food", "Cook", "Cooking");
    }

    private static bool CraftTypeNameMatches(int craftType, params string[] candidates)
    {
        string? name = System.Enum.GetName(typeof(CraftType), (CraftType)craftType);
        if (string.IsNullOrEmpty(name))
            return false;

        for (int i = 0; i < candidates.Length; i++)
        {
            if (string.Equals(name, candidates[i], System.StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

}
