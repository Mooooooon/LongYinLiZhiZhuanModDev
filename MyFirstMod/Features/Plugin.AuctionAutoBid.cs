using Il2Cpp;
using System.Reflection;
using UnityEngine;

namespace ExpMultiplierMod;

public partial class Plugin
{
    private string _lastAuctionAutoBidSignature = string.Empty;
    private float _nextAuctionAutoBidTime;
    private float _nextAuctionAutoBidDebugLogTime;
    private bool _auctionUiHierarchyLogged;

    private void ToggleAutoAuctionBid()
    {
        AutoAuctionBidEnabled.Value = !AutoAuctionBidEnabled.Value;
        _cat?.SaveToFile(false);
        ResetAuctionAutoBidState();
        ShowStatus(AutoAuctionBidEnabled.Value ? "✅ 自动出价已开启" : "⏹ 自动出价已关闭");
    }

    internal void ResetAuctionAutoBidState()
    {
        _lastAuctionAutoBidSignature = string.Empty;
        _nextAuctionAutoBidTime = 0f;
        _nextAuctionAutoBidDebugLogTime = 0f;
        _auctionUiHierarchyLogged = false;
    }

    private void ResetAuctionAutoBidRuntimeState()
    {
        _lastAuctionAutoBidSignature = string.Empty;
        _nextAuctionAutoBidTime = 0f;
    }

    private void HandleAutoAuctionBid()
    {
        if (!AutoAuctionBidEnabled.Value)
            return;

        var auc = AuctionController.Instance;
        if (auc == null)
        {
            ResetAuctionAutoBidRuntimeState();
            return;
        }

        if (auc.offerRoundLeftTime <= 0f)
        {
            ResetAuctionAutoBidRuntimeState();
            return;
        }

        GameObject? playerAuctionUi = GetPlayerAuctionUi(auc);
        if (playerAuctionUi != null && playerAuctionUi.activeInHierarchy && !_auctionUiHierarchyLogged)
        {
            LogAuctionUiHierarchy(playerAuctionUi);
            _auctionUiHierarchyLogged = true;
        }

        GameObject? offerButton = FindAuctionButtonNode(playerAuctionUi, "OfferButton");
        GameObject? addButton = FindAuctionButtonNode(playerAuctionUi, "AddButton");
        MaybeLogAuctionAutoBidState(auc, playerAuctionUi, offerButton, addButton, "tick");
        if (playerAuctionUi == null || !playerAuctionUi.activeInHierarchy || offerButton == null || !offerButton.activeInHierarchy)
        {
            ResetAuctionAutoBidRuntimeState();
            return;
        }

        HeroData? currentOfferHero = auc.nowOfferHero;
        bool noCurrentBidder = currentOfferHero == null;
        if (!noCurrentBidder && IsPlayerHero(currentOfferHero))
        {
            MaybeLogAuctionAutoBidState(auc, playerAuctionUi, offerButton, addButton, "player_top");
            return;
        }

        if (Time.unscaledTime < _nextAuctionAutoBidTime)
        {
            MaybeLogAuctionAutoBidState(auc, playerAuctionUi, offerButton, addButton, "cooldown");
            return;
        }

        float nowOfferMoney = auc.nowOfferMoney;
        float nextOfferMoney = auc.GetNextOfferMoney();
        if (nextOfferMoney <= nowOfferMoney)
        {
            MaybeLogAuctionAutoBidState(auc, playerAuctionUi, offerButton, addButton, "money_invalid");
            return;
        }

        string signature = $"{GetHeroId(currentOfferHero)}:{nowOfferMoney}:{nextOfferMoney}";
        if (signature == _lastAuctionAutoBidSignature)
        {
            MaybeLogAuctionAutoBidState(auc, playerAuctionUi, offerButton, addButton, "same_signature");
            return;
        }

        try
        {
            auc.SureOfferMoneyButtonClicked();
            _lastAuctionAutoBidSignature = signature;
            _nextAuctionAutoBidTime = Time.unscaledTime + 0.8f;
            LOG.Msg(noCurrentBidder
                ? $"[自动出价] 开拍无人出价，已自动首口出价 {nextOfferMoney}"
                : $"[自动出价] 已自动跟价，当前价 {nowOfferMoney} -> 下一口 {nextOfferMoney}");
        }
        catch (System.Exception ex)
        {
            _nextAuctionAutoBidTime = Time.unscaledTime + 1.2f;
            LOG.Warning($"自动出价触发失败: {ex.Message}");
        }
    }

    private static bool IsSameHero(object? left, object? right)
    {
        if (left == null || right == null)
            return false;
        if (ReferenceEquals(left, right))
            return true;

        int leftId = GetHeroId(left);
        int rightId = GetHeroId(right);
        return leftId != 0 && leftId == rightId;
    }

    private static int GetHeroId(object? hero)
    {
        return hero is HeroData heroData ? heroData.heroID : 0;
    }

    private static T? ReadMemberValue<T>(object obj, string memberName) where T : class
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        System.Type type = obj.GetType();

        PropertyInfo? property = type.GetProperty(memberName, Flags);
        if (property != null)
            return property.GetValue(obj) as T;

        FieldInfo? field = type.GetField(memberName, Flags);
        if (field != null)
            return field.GetValue(obj) as T;

        return null;
    }

    private static GameObject? GetPlayerAuctionUi(AuctionController auc)
    {
        object? uiObject = ReadMemberValue<object>(auc, "playerAuctionUI");
        if (uiObject is GameObject gameObject)
            return gameObject;
        if (uiObject is Component component)
            return component.gameObject;
        return null;
    }

    private static bool IsPlayerHero(HeroData? hero)
    {
        return hero != null && hero.heroID == 0;
    }

    private static GameObject? FindAuctionButtonNode(GameObject? root, string nodeName)
    {
        if (root == null)
            return null;

        Transform? node = root.transform.Find(nodeName);
        return node?.gameObject;
    }

    private void LogAuctionUiHierarchy(GameObject root)
    {
        Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
        int count = 0;
        foreach (Transform transform in transforms)
        {
            if (transform == null || transform.gameObject == null)
                continue;

            GameObject go = transform.gameObject;
            UILabel? label = go.GetComponent<UILabel>();
            UIButton? button = go.GetComponent<UIButton>();
            string labelText = label != null ? (label.text ?? string.Empty).Trim() : string.Empty;
            string depth = GetTransformPath(transform, root.transform);
            LOG.Msg($"[自动出价层级] path={depth}; active={go.activeInHierarchy}; button={(button != null ? "Y" : "N")}; label={labelText}");

            count++;
            if (count >= 120)
            {
                LOG.Msg("[自动出价层级] 已截断，最多输出 120 条");
                break;
            }
        }
    }

    private static string GetTransformPath(Transform current, Transform root)
    {
        System.Collections.Generic.Stack<string> names = new();
        Transform? cursor = current;
        while (cursor != null)
        {
            names.Push(cursor.name ?? string.Empty);
            if (cursor == root)
                break;
            cursor = cursor.parent;
        }

        return string.Join("/", names);
    }

    private void MaybeLogAuctionAutoBidState(AuctionController auc, GameObject? playerAuctionUi, GameObject? offerButton, GameObject? addButton, string stage)
    {
        if (Time.unscaledTime < _nextAuctionAutoBidDebugLogTime)
            return;

        _nextAuctionAutoBidDebugLogTime = Time.unscaledTime + 1.2f;

        HeroData? currentOfferHero = auc.nowOfferHero;
        string topInfo = DescribeHero(currentOfferHero);
        string uiInfo = playerAuctionUi == null
            ? "null"
            : $"{playerAuctionUi.name},active={playerAuctionUi.activeInHierarchy}";
        string offerInfo = DescribeButtonNode(offerButton);
        string addInfo = DescribeButtonNode(addButton);

        LOG.Msg($"[自动出价调试] stage={stage}; leftTime={auc.offerRoundLeftTime:F2}; now={auc.nowOfferMoney}; next={auc.GetNextOfferMoney()}; top={topInfo}; ui={uiInfo}; offer={offerInfo}; add={addInfo}");
    }

    private static string DescribeButtonNode(GameObject? button)
    {
        if (button == null)
            return "null";

        string labelText = string.Empty;
        UILabel[] labels = button.GetComponentsInChildren<UILabel>(true);
        foreach (UILabel label in labels)
        {
            if (label == null)
                continue;

            string text = label.text ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(text))
            {
                labelText = text.Trim();
                break;
            }
        }

        return $"{button.name},active={button.activeInHierarchy},label={labelText}";
    }

    private static string DescribeHero(HeroData? hero)
    {
        if (hero == null)
            return "null";

        string heroName = hero.heroName ?? string.Empty;
        return $"{heroName}#{hero.heroID}";
    }
}
