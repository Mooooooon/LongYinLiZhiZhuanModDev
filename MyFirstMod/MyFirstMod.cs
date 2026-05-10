using System.Globalization;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(ExpMultiplierMod.Plugin), "小李工具箱", "1.9.0", "小李&安洁（B站ID：木子月）")]
[assembly: MelonGame("TppStudio", "LongYinLiZhiZhuan")]
[assembly: MelonPlatformDomain(MelonPlatformDomainAttribute.CompatibleDomains.IL2CPP)]

namespace ExpMultiplierMod;

public partial class Plugin : MelonMod
{
    public static Plugin Instance = null!;
    public static readonly MelonLogger.Instance LOG = Melon<Plugin>.Logger;
    // ── MelonPreferences（自动持久化到 UserData/MelonPreferences.cfg）──
    private MelonPreferences_Category? _cat;
    public MelonPreferences_Entry<float> CombatPracticeExpRate = null!;
    public MelonPreferences_Entry<float> SeclusionTrainingExpRate = null!;
    public MelonPreferences_Entry<float> TheoryExpRate = null!;
    public MelonPreferences_Entry<float> LivingSkillExpRate = null!;
    public MelonPreferences_Entry<float> TreasureProfitRate = null!;
    public MelonPreferences_Entry<float> TreasureSellPriceRate = null!;
    public MelonPreferences_Entry<int> TreasureMinProfit = null!;
    public MelonPreferences_Entry<int> MaterialPurchaseMinRareLv = null!;
    public MelonPreferences_Entry<int> MaterialPurchaseMinItemLv = null!;
    public MelonPreferences_Entry<bool> TradeActionsUseRightList = null!;
    public MelonPreferences_Entry<bool> RevealExploreGoalInFog = null!;
    public MelonPreferences_Entry<bool> AutoFillDrinkToTen = null!;
    public MelonPreferences_Entry<bool> AutoHideMissionUi = null!;
    public MelonPreferences_Entry<bool> AutoEnableAllBattleAuto = null!;
    public MelonPreferences_Entry<bool> DisableQinggongMinigameHit = null!;
    public MelonPreferences_Entry<bool> MiddleMouseAutoClickEnabled = null!;
    public MelonPreferences_Entry<bool> AutoAuctionBidEnabled = null!;
    public MelonPreferences_Entry<bool> AutoRepeatBookWriterWork = null!;

    // ── GUI 状态 ──────────────────────────────────────────────
    public bool _showWindow = false;
    public Rect _windowRect = new(100, 100, 960, 720);
    private bool _windowPositionInitialized = false;
    private string _statusMsg = "";
    private float _statusTimer = 0f;

    // 输入框临时字符串
    private string? _combatExpInput;
    private string? _theoryExpInput;
    private string? _livingSkillExpInput;
    private string? _treasureProfitInput;
    private string? _treasureSellPriceInput;
    private string? _treasureMinProfitInput;
    private string? _materialRareInput;
    private string? _materialItemLvInput;

    public override void OnInitializeMelon()
    {
        Instance = this;

        _cat = MelonPreferences.CreateCategory("LiToolboxMod", "小李工具箱");
        CombatPracticeExpRate = _cat.CreateEntry<float>("combatPracticeExpRate", 1f, description: "实战经验倍率（战斗/练武场）");
        SeclusionTrainingExpRate = _cat.CreateEntry<float>("seclusionTrainingExpRate", 1f, description: "实战经验倍率（闭关室修炼）");
        TheoryExpRate = _cat.CreateEntry<float>("theoryExpRate", 1f, description: "理论经验倍率（阅读秘籍）");
        LivingSkillExpRate = _cat.CreateEntry<float>("livingSkillExpRate", 1f, description: "技艺经验倍率");
        TreasureProfitRate = _cat.CreateEntry<float>("treasureProfitRate", 1.5f, description: "珍宝捡漏系数");
        TreasureSellPriceRate = _cat.CreateEntry<float>("treasureSellPriceRate", 1f, description: "珍宝出售价格系数");
        TreasureMinProfit = _cat.CreateEntry<int>("treasureMinProfit", 0, description: "自动捡漏珍宝最低利润");
        MaterialPurchaseMinRareLv = _cat.CreateEntry<int>("materialPurchaseMinRareLv", 0, description: "自动购买材料最低品级");
        MaterialPurchaseMinItemLv = _cat.CreateEntry<int>("materialPurchaseMinItemLv", 0, description: "自动购买材料最低等级");
        TradeActionsUseRightList = _cat.CreateEntry<bool>("tradeActionsUseRightList", true, description: "交易扫货按钮从右侧列表选取");
        RevealExploreGoalInFog = _cat.CreateEntry<bool>("revealExploreGoalInFog", true, description: "副本迷雾中直接显示终点");
        AutoFillDrinkToTen = _cat.CreateEntry<bool>("autoFillDrinkToTen", true, description: "斗酒时自动给对方倒到十成");
        AutoHideMissionUi = _cat.CreateEntry<bool>("autoHideMissionUi", true, description: "打开建筑或对话时自动隐藏任务传闻信件窗口");
        AutoEnableAllBattleAuto = _cat.CreateEntry<bool>("autoEnableAllBattleAuto", true, description: "进入战斗后自动开启全员自动战斗");
        DisableQinggongMinigameHit = _cat.CreateEntry<bool>("disableQinggongMinigameHit", false, description: "轻功小游戏中忽略玩家受击判定");
        MiddleMouseAutoClickEnabled = _cat.CreateEntry<bool>("middleMouseAutoClickEnabled", true, description: "按住鼠标中键时自动连点左键");
        AutoAuctionBidEnabled = _cat.CreateEntry<bool>("autoAuctionBidEnabled", false, description: "拍卖会中玩家不是首位出价者时自动出价");
        AutoRepeatBookWriterWork = _cat.CreateEntry<bool>("autoRepeatBookWriterWork", true, description: "撰写秘籍中默写完成后自动重复上一次工作（抄书已暂时禁用）");
        if (NormalizePracticalExpRates())
            _cat.SaveToFile(false);
        InitializeHotkeyBindings();
        InitializeFloatingButtonStates();

        var harmony = new HarmonyLib.Harmony("ExpMultiplierMod");
        harmony.PatchAll(typeof(StudyFightExpPatch));
        harmony.PatchAll(typeof(StudyUniqueExpPatch));
        harmony.PatchAll(typeof(StudyInternalExpPatch));
        harmony.PatchAll(typeof(StudyDodgeExpPatch));
        harmony.PatchAll(typeof(BattleSkillExpPatch));
        harmony.PatchAll(typeof(AddSkillExpPatch));
        harmony.PatchAll(typeof(ReadBookExpPatch));
        harmony.PatchAll(typeof(LivingSkillExpPatch));
        harmony.PatchAll(typeof(BreakthroughChoiceShownPatch));
        harmony.PatchAll(typeof(BreakthroughChoiceConsumePatch));
        harmony.PatchAll(typeof(BreakthroughChoiceResetBookPatch));
        harmony.PatchAll(typeof(BreakthroughChoiceResetFoodPatch));
        harmony.PatchAll(typeof(BreakthroughChoiceResetMedPatch));
        harmony.PatchAll(typeof(InputBlockPatch));
        harmony.PatchAll(typeof(InputBlockPatch_Down));
        harmony.PatchAll(typeof(InputBlockPatch_Up));
        harmony.PatchAll(typeof(DrinkUiAutoFillEnemyPatch));
        harmony.PatchAll(typeof(HideMissionUiWhenBuildingOpensPatch));
        harmony.PatchAll(typeof(HideMissionUiWhenDialogueOpensPatch));
        harmony.PatchAll(typeof(BattleStartAutoEnableAllAutoPatch));
        harmony.PatchAll(typeof(BattleAutoEnableResetPatch));
        harmony.PatchAll(typeof(StudyDodgeNoHitPatch));
        harmony.PatchAll(typeof(ExplorePanelShowFinalPatch));
        harmony.PatchAll(typeof(ExploreMapGoalRevealPatch));
        harmony.PatchAll(typeof(ExploreMoveGoalRevealPatch));
        harmony.PatchAll(typeof(AuctionAutoBidRoundPatch));
        harmony.PatchAll(typeof(AuctionAutoBidDealPatch));
        harmony.PatchAll(typeof(BookWriterWorkCapturePatch));
        harmony.PatchAll(typeof(BookWriterAutoRepeatPatch));

        LOG.Msg("小李工具箱已加载！");
    }

    public override void OnUpdate()
    {
        HandleConfiguredHotkeys();

        UpdateMiddleMouseAutoClick();

        HandleAutoAuctionBid();

        if (_statusTimer > 0f)
            _statusTimer -= Time.unscaledDeltaTime;
    }

    public override void OnGUI()
    {
        EnsureUiStyles();
        HandleHotkeyCaptureEvent(Event.current);
        Color oldGuiColor = GUI.color;
        Color oldBgColor = GUI.backgroundColor;
        Color oldContentColor = GUI.contentColor;
        GUI.color = Color.white;
        GUI.backgroundColor = Color.white;
        GUI.contentColor = Color.white;

        if (_showWindow)
            _windowRect = GUI.Window(20260324, _windowRect, (GUI.WindowFunction)DrawWindow, " ", GetWindowStyle());

        Matrix4x4 oldMatrix = GUI.matrix;
        float scaleX = Screen.width / 1920f;
        float scaleY = Screen.height / 1080f;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scaleX, scaleY, 1f));

        DrawTradeFloatingButtons();
        DrawGovernTributeFloatingButton();
        DrawIdentifyFloatingButton();
        DrawAuctionFloatingButton();
        DrawRerollFloatingButtons();

        GUI.matrix = oldMatrix;
        GUI.color = oldGuiColor;
        GUI.backgroundColor = oldBgColor;
        GUI.contentColor = oldContentColor;
    }

    public bool IsMouseOverWindow()
    {
        Vector2 mousePos = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
        bool overMain = _showWindow && _windowRect.Contains(mousePos);

        float scaleX = Screen.width / 1920f;
        float scaleY = Screen.height / 1080f;
        Vector2 scaledMousePos = new Vector2(mousePos.x / scaleX, mousePos.y / scaleY);

        return overMain || IsMouseOverFloatingButtons(scaledMousePos);
    }

    private void DrawTradeFloatingButtons()
    {
        DrawTradeFloatingButtonGroup(IsTradeUiVisible());
    }

    private void DrawGovernTributeFloatingButton()
    {
        DrawFloatingActionButton(_governTributeButtonState, IsGovernTributeChooseUiVisible(), "<b><size=16>批量进贡</size></b>\n<size=12>选中当前筛选</size>", BatchSelectGovernTributeItems);
    }

    private void DrawIdentifyFloatingButton()
    {
        DrawFloatingActionButton(_identifyButtonState, IsIdentifyUiVisible(), GetFloatingButtonLabel("🔍 一键挑宝", HotkeyAction.SelectTreasure), AutoSelectTreasure);
    }

    private void DrawAuctionFloatingButton()
    {
        DrawAuctionFloatingButtonGroup(IsAuctionUiVisible());
    }

    private void ShowStatus(string msg)
    {
        _statusMsg = msg;
        _statusTimer = 3f;
    }

    private void EnsureWindowDefaultPosition()
    {
        if (_windowPositionInitialized)
            return;

        _windowRect.x = Mathf.Max(0f, (Screen.width - _windowRect.width) * 0.5f);
        _windowRect.y = Mathf.Max(0f, (Screen.height - _windowRect.height) * 0.5f);
        _windowPositionInitialized = true;
    }
}
