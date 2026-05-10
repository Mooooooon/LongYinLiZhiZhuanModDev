using Il2Cpp;
using MelonLoader;
using UnityEngine;

namespace ExpMultiplierMod;

public partial class Plugin
{
    private enum HotkeyAction
    {
        ToggleWindow,
        RefreshContext,
        SelectTreasure,
        BuyTreasures,
        BuyHighGradeTreasures,
        BuyMaterials
    }

    private sealed class HotkeyBinding
    {
        private readonly string _prefix;
        private readonly bool _defaultAlt;
        private readonly bool _defaultCtrl;
        private readonly bool _defaultShift;
        private readonly KeyCode _defaultKey;

        public HotkeyBinding(string prefix, string displayName, bool defaultAlt, bool defaultCtrl, bool defaultShift, KeyCode defaultKey)
        {
            _prefix = prefix;
            DisplayName = displayName;
            _defaultAlt = defaultAlt;
            _defaultCtrl = defaultCtrl;
            _defaultShift = defaultShift;
            _defaultKey = defaultKey;
        }

        public string DisplayName { get; }
        private MelonPreferences_Entry<bool> AltEntry { get; set; } = null!;
        private MelonPreferences_Entry<bool> CtrlEntry { get; set; } = null!;
        private MelonPreferences_Entry<bool> ShiftEntry { get; set; } = null!;
        private MelonPreferences_Entry<string> KeyEntry { get; set; } = null!;

        public void Initialize(MelonPreferences_Category category)
        {
            AltEntry = category.CreateEntry($"{_prefix}HotkeyAlt", _defaultAlt, description: $"{DisplayName} 快捷键 Alt");
            CtrlEntry = category.CreateEntry($"{_prefix}HotkeyCtrl", _defaultCtrl, description: $"{DisplayName} 快捷键 Ctrl");
            ShiftEntry = category.CreateEntry($"{_prefix}HotkeyShift", _defaultShift, description: $"{DisplayName} 快捷键 Shift");
            KeyEntry = category.CreateEntry($"{_prefix}HotkeyKey", _defaultKey.ToString(), description: $"{DisplayName} 快捷键主键");
        }

        public bool RequiresAlt => AltEntry.Value;
        public bool RequiresCtrl => CtrlEntry.Value;
        public bool RequiresShift => ShiftEntry.Value;
        public KeyCode KeyCode => ParseKeyCode(KeyEntry.Value, _defaultKey);

        public string GetDisplayText()
        {
            return FormatHotkey(RequiresAlt, RequiresCtrl, RequiresShift, KeyCode);
        }

        public void Apply(bool alt, bool ctrl, bool shift, KeyCode keyCode)
        {
            AltEntry.Value = alt;
            CtrlEntry.Value = ctrl;
            ShiftEntry.Value = shift;
            KeyEntry.Value = keyCode.ToString();
        }

        public void ResetToDefault()
        {
            Apply(_defaultAlt, _defaultCtrl, _defaultShift, _defaultKey);
        }
    }

    private HotkeyBinding _toggleWindowHotkey = null!;
    private HotkeyBinding _refreshContextHotkey = null!;
    private HotkeyBinding _selectTreasureHotkey = null!;
    private HotkeyBinding _buyTreasuresHotkey = null!;
    private HotkeyBinding _buyHighGradeTreasuresHotkey = null!;
    private HotkeyBinding _buyMaterialsHotkey = null!;
    private HotkeyAction? _capturingHotkeyAction;

    private void InitializeHotkeyBindings()
    {
        _toggleWindowHotkey = CreateHotkeyBinding("toggleWindow", "打开工具箱", true, false, false, KeyCode.E);
        _refreshContextHotkey = CreateHotkeyBinding("refreshContext", "刷新/重ROLL", true, false, false, KeyCode.R);
        _selectTreasureHotkey = CreateHotkeyBinding("selectTreasure", "一键挑宝", true, false, false, KeyCode.F);
        _buyTreasuresHotkey = CreateHotkeyBinding("buyTreasures", "珍宝捡漏", true, false, false, KeyCode.B);
        _buyHighGradeTreasuresHotkey = CreateHotkeyBinding("buyHighGradeTreasures", "高品珍宝", true, false, false, KeyCode.N);
        _buyMaterialsHotkey = CreateHotkeyBinding("buyMaterials", "材料扫货", true, false, false, KeyCode.M);
    }

    private HotkeyBinding CreateHotkeyBinding(string prefix, string displayName, bool defaultAlt, bool defaultCtrl, bool defaultShift, KeyCode defaultKey)
    {
        var binding = new HotkeyBinding(prefix, displayName, defaultAlt, defaultCtrl, defaultShift, defaultKey);
        binding.Initialize(_cat!);
        return binding;
    }

    private void HandleConfiguredHotkeys()
    {
        if (_capturingHotkeyAction.HasValue)
            return;

        if (TryExecuteHotkey(_toggleWindowHotkey, ToggleWindow))
            return;
        if (TryExecuteHotkey(_refreshContextHotkey, TriggerRefreshContextAction))
            return;
        if (TryExecuteHotkey(_selectTreasureHotkey, AutoSelectTreasure, CanAutoSelectTreasure))
            return;
        if (TryExecuteHotkey(_buyTreasuresHotkey, AutoBuyTreasures, CanAutoBuyTreasures))
            return;
        if (TryExecuteHotkey(_buyHighGradeTreasuresHotkey, AutoBuyHighGradeTreasures, CanAutoBuyHighGradeTreasures))
            return;

        TryExecuteHotkey(_buyMaterialsHotkey, AutoBuyMaterials, CanAutoBuyMaterials);
    }

    private bool TryExecuteHotkey(HotkeyBinding binding, Action action, Func<bool>? canExecute = null)
    {
        if (canExecute != null && !canExecute())
            return false;
        if (!IsHotkeyPressed(binding))
            return false;

        action();
        return true;
    }

    private bool IsHotkeyPressed(HotkeyBinding binding)
    {
        KeyCode keyCode = binding.KeyCode;
        if (!IsBindableKey(keyCode))
            return false;

        bool altPressed = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
        bool ctrlPressed = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
        bool shiftPressed = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        return altPressed == binding.RequiresAlt
            && ctrlPressed == binding.RequiresCtrl
            && shiftPressed == binding.RequiresShift
            && Input.GetKeyDown(keyCode);
    }

    private void ToggleWindow()
    {
        _showWindow = !_showWindow;
        if (!_showWindow)
            return;

        EnsureWindowDefaultPosition();
        InitializeExpRateInputs();
        _treasureProfitInput = TreasureProfitRate.Value.ToString("F1", System.Globalization.CultureInfo.InvariantCulture);
        _treasureSellPriceInput = TreasureSellPriceRate.Value.ToString("F1", System.Globalization.CultureInfo.InvariantCulture);
        _treasureMinProfitInput = TreasureMinProfit.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        _materialRareInput = MaterialPurchaseMinRareLv.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        _materialItemLvInput = MaterialPurchaseMinItemLv.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    private void TriggerRefreshContextAction()
    {
        if (RerollHandlers.IsBreakthroughUiVisible())
        {
            AutoRerollBreakthrough();
            return;
        }

        if (RerollHandlers.IsForgeEquipUiVisible())
        {
            AutoRerollForgeEquipment();
            return;
        }

        if (FightMatchRewardHandlers.IsFightMatchUiVisible())
        {
            RefreshFightMatchReward();
            return;
        }

        if (IsAuctionUiVisible())
            RefreshAuction();
    }

    private bool CanAutoSelectTreasure()
    {
        return IsIdentifyUiVisible();
    }

    private bool CanAutoBuyTreasures()
    {
        return IsTradeUiVisible();
    }

    private bool CanAutoBuyHighGradeTreasures()
    {
        return IsTradeUiVisible();
    }

    private bool CanAutoBuyMaterials()
    {
        return IsTradeUiVisible();
    }

    private static bool IsTradeUiVisible()
    {
        var tradeUI = TradeUIController.Instance;
        return tradeUI != null && tradeUI.tradeUI != null && tradeUI.tradeUI.activeInHierarchy;
    }

    private static bool IsGovernTributeChooseUiVisible()
    {
        var choose = ChooseController.Instance;
        if (choose == null
            || choose.choosePanel == null
            || choose.itemList == null
            || !choose.choosePanel.activeInHierarchy
            || !choose.itemList.activeInHierarchy
            || choose.chooseType != ChooseType.HeroItem
            || choose.sendResultFuc != "GiveTreasureToGovernChoosen")
        {
            return false;
        }

        var icons = choose.itemList.GetComponentsInChildren<ItemIconController>();
        if (icons == null || icons.Length == 0)
            return false;

        foreach (var icon in icons)
        {
            if (icon != null && icon.gameObject != null && icon.gameObject.activeInHierarchy)
                return true;
        }

        return false;
    }

    private static bool IsIdentifyUiVisible()
    {
        var imc = IdentifyMatchController.Instance;
        return imc != null && imc.identifyMatchUIPanel != null && imc.identifyMatchUIPanel.activeInHierarchy;
    }

    private static bool IsAuctionUiVisible()
    {
        var auc = AuctionController.Instance;
        if (auc == null || auc.auctionItemIconList == null || auc.auctionItemIconList.Count == 0)
            return false;

        var firstIcon = auc.auctionItemIconList[0];
        return firstIcon != null && firstIcon.gameObject != null && firstIcon.gameObject.activeInHierarchy;
    }

    private void HandleHotkeyCaptureEvent(Event? currentEvent)
    {
        if (!_showWindow || !_capturingHotkeyAction.HasValue || currentEvent == null || currentEvent.type != EventType.KeyDown)
            return;

        if (currentEvent.keyCode == KeyCode.Escape)
        {
            _capturingHotkeyAction = null;
            currentEvent.Use();
            return;
        }

        if (!IsBindableKey(currentEvent.keyCode))
            return;

        var binding = GetHotkeyBinding(_capturingHotkeyAction.Value);
        binding.Apply(currentEvent.alt, currentEvent.control, currentEvent.shift, currentEvent.keyCode);
        PersistHotkeyBindings();
        _capturingHotkeyAction = null;
        ShowStatus($"✅ {binding.DisplayName}已改为 {binding.GetDisplayText()}");
        currentEvent.Use();
    }

    private void PersistHotkeyBindings()
    {
        _cat?.SaveToFile(false);
    }

    private HotkeyBinding GetHotkeyBinding(HotkeyAction action)
    {
        return action switch
        {
            HotkeyAction.ToggleWindow => _toggleWindowHotkey,
            HotkeyAction.RefreshContext => _refreshContextHotkey,
            HotkeyAction.SelectTreasure => _selectTreasureHotkey,
            HotkeyAction.BuyTreasures => _buyTreasuresHotkey,
            HotkeyAction.BuyHighGradeTreasures => _buyHighGradeTreasuresHotkey,
            HotkeyAction.BuyMaterials => _buyMaterialsHotkey,
            _ => _toggleWindowHotkey
        };
    }

    private string GetHotkeyText(HotkeyAction action)
    {
        return GetHotkeyBinding(action).GetDisplayText();
    }

    private string GetFloatingButtonLabel(string title, HotkeyAction action)
    {
        return $"<b><size=16>{title}</size></b>\n<size=12>({GetHotkeyText(action)})</size>";
    }

    private static string FormatHotkey(bool alt, bool ctrl, bool shift, KeyCode keyCode)
    {
        var parts = new System.Collections.Generic.List<string>(4);
        if (ctrl)
            parts.Add("Ctrl");
        if (alt)
            parts.Add("Alt");
        if (shift)
            parts.Add("Shift");
        parts.Add(GetKeyDisplayName(keyCode));
        return string.Join("+", parts);
    }

    private static string GetKeyDisplayName(KeyCode keyCode)
    {
        string name = keyCode.ToString();
        return name switch
        {
            "Alpha0" => "0",
            "Alpha1" => "1",
            "Alpha2" => "2",
            "Alpha3" => "3",
            "Alpha4" => "4",
            "Alpha5" => "5",
            "Alpha6" => "6",
            "Alpha7" => "7",
            "Alpha8" => "8",
            "Alpha9" => "9",
            _ => name
        };
    }

    private static KeyCode ParseKeyCode(string? rawValue, KeyCode fallback)
    {
        return System.Enum.TryParse(rawValue, true, out KeyCode keyCode) ? keyCode : fallback;
    }

    private static bool IsBindableKey(KeyCode keyCode)
    {
        return keyCode != KeyCode.None
            && keyCode != KeyCode.LeftShift
            && keyCode != KeyCode.RightShift
            && keyCode != KeyCode.LeftControl
            && keyCode != KeyCode.RightControl
            && keyCode != KeyCode.LeftAlt
            && keyCode != KeyCode.RightAlt
            && keyCode != KeyCode.CapsLock
            && keyCode != KeyCode.Numlock
            && keyCode != KeyCode.ScrollLock;
    }
}
