using System.Globalization;
using MelonLoader;
using UnityEngine;

namespace ExpMultiplierMod;

public partial class Plugin
{
    private static readonly Color WindowFill = new(0.10f, 0.10f, 0.10f, 1f);
    private static readonly Color SectionFill = new(0.18f, 0.18f, 0.18f, 1f);
    private static readonly Color RowFill = new(0.24f, 0.24f, 0.24f, 1f);
    private static readonly Color BorderColor = new(0f, 0f, 0f, 1f);

    private void DrawWindow(int id)
    {
        EnsureUiStyles();

        DrawBorderedRect(new Rect(0f, 0f, _windowRect.width, _windowRect.height), WindowFill, BorderColor);

        GUI.Label(new Rect(16f, 8f, _windowRect.width - 32f, 30f), "小李工具箱 v1.9.0  B站ID：木子月", GetWindowHeaderStyle());

        float contentX = 12f;
        float contentWidth = _windowRect.width - 24f;
        const float columnGap = 12f;
        const float leftColumnWidth = 560f;
        float rightColumnWidth = contentWidth - leftColumnWidth - columnGap;
        float rightColumnX = contentX + leftColumnWidth + columnGap;

        Rect expRect = new(contentX, 42f, leftColumnWidth, 174f);
        Rect tradeRect = new(contentX, 228f, leftColumnWidth, 252f);
        Rect utilityRect = new(rightColumnX, 42f, rightColumnWidth, 244f);
        Rect hotkeyRect = new(contentX, 492f, contentWidth, 146f);
        Rect statusRect = new(contentX, 646f, contentWidth, 32f);
        Rect resetFloatingRect = new(_windowRect.width - 284f, _windowRect.height - 38f, 132f, 28f);
        Rect closeRect = new(_windowRect.width - 140f, _windowRect.height - 38f, 124f, 28f);

        DrawExpRateSection(expRect);
        DrawTradeAndAuctionSection(tradeRect);
        DrawExploreSection(utilityRect);
        DrawHotkeySection(hotkeyRect);
        DrawStatusSection(statusRect);

        if (DrawFlatButton(resetFloatingRect, "重置悬浮按钮"))
            ResetFloatingButtonPositions();

        if (DrawFlatButton(closeRect, "关闭"))
            _showWindow = false;

        GUI.DragWindow(new Rect(0f, 0f, _windowRect.width - 148f, 32f));
    }

    private void DrawExpRateSection(Rect rect)
    {
        DrawBorderedRect(rect, SectionFill, BorderColor);
        GUI.Label(new Rect(rect.x + 12f, rect.y + 8f, 220f, 26f), "<b>经验倍率设置</b>", GetSectionTitleStyle());

        float rowX = rect.x + 10f;
        float rowWidth = rect.width - 20f;
        DrawExpRateRow(new Rect(rowX, rect.y + 38f, rowWidth, 40f), "实战经验", ref CombatPracticeExpRate, ref _combatExpInput);
        DrawExpRateRow(new Rect(rowX, rect.y + 84f, rowWidth, 40f), "理论经验", ref TheoryExpRate, ref _theoryExpInput);
        DrawExpRateRow(new Rect(rowX, rect.y + 130f, rowWidth, 40f), "技艺经验", ref LivingSkillExpRate, ref _livingSkillExpInput);

    }

    private void DrawExpRateRow(Rect rect, string title, ref MelonPreferences_Entry<float> entry, ref string? input)
    {
        DrawBorderedRect(rect, RowFill, BorderColor);

        const float buttonGap = 6f;
        const float smallButtonWidth = 42f;
        const float largeButtonWidth = 48f;
        const float buttonHeight = 26f;
        const float inputWidth = 92f;
        float totalButtonWidth = smallButtonWidth * 3f + largeButtonWidth + buttonGap * 3f;
        float buttonsX = rect.xMax - 12f - totalButtonWidth;
        float inputX = buttonsX - 12f - inputWidth;

        GUI.Label(new Rect(rect.x + 10f, rect.y + 8f, 90f, 24f), $"<b>{title}</b>", GetTitleStyle());
        GUI.Label(new Rect(rect.x + 108f, rect.y + 9f, 88f, 22f), $"当前: ×{entry.Value:F1}", GetLabelStyle());

        input ??= entry.Value.ToString("F1", CultureInfo.InvariantCulture);
        input = GUI.TextField(new Rect(inputX, rect.y + 6f, inputWidth, 28f), input, GetInputStyle());
        AutoApplyPositiveFloatInput(ref entry, input);

        if (DrawFlatButton(new Rect(buttonsX, rect.y + 6f, smallButtonWidth, buttonHeight), "×1"))
            ApplyPreset(ref entry, ref input, 1f);
        if (DrawFlatButton(new Rect(buttonsX + smallButtonWidth + buttonGap, rect.y + 6f, smallButtonWidth, buttonHeight), "×2"))
            ApplyPreset(ref entry, ref input, 2f);
        if (DrawFlatButton(new Rect(buttonsX + (smallButtonWidth + buttonGap) * 2f, rect.y + 6f, smallButtonWidth, buttonHeight), "×5"))
            ApplyPreset(ref entry, ref input, 5f);
        if (DrawFlatButton(new Rect(buttonsX + (smallButtonWidth + buttonGap) * 3f, rect.y + 6f, largeButtonWidth, buttonHeight), "×10"))
            ApplyPreset(ref entry, ref input, 10f);
    }

    private void DrawTradeAndAuctionSection(Rect rect)
    {
        DrawBorderedRect(rect, SectionFill, BorderColor);
        GUI.Label(new Rect(rect.x + 12f, rect.y + 8f, 220f, 26f), "<b>交易与拍卖</b>", GetSectionTitleStyle());

        GUI.Label(new Rect(rect.x + 12f, rect.y + 40f, 96f, 24f), "珍宝捡漏系数", GetLabelStyle());
        _treasureProfitInput ??= TreasureProfitRate.Value.ToString("F1", CultureInfo.InvariantCulture);
        _treasureProfitInput = GUI.TextField(new Rect(rect.x + 108f, rect.y + 36f, 56f, 28f), _treasureProfitInput, GetInputStyle());
        GUI.Label(new Rect(rect.x + 174f, rect.y + 40f, 96f, 24f), "珍宝出售系数", GetLabelStyle());
        _treasureSellPriceInput ??= TreasureSellPriceRate.Value.ToString("F1", CultureInfo.InvariantCulture);
        _treasureSellPriceInput = GUI.TextField(new Rect(rect.x + 270f, rect.y + 36f, 56f, 28f), _treasureSellPriceInput, GetInputStyle());
        GUI.Label(new Rect(rect.x + 336f, rect.y + 40f, 86f, 24f), "最低利润", GetLabelStyle());
        _treasureMinProfitInput ??= TreasureMinProfit.Value.ToString(CultureInfo.InvariantCulture);
        _treasureMinProfitInput = GUI.TextField(new Rect(rect.x + 420f, rect.y + 36f, 68f, 28f), _treasureMinProfitInput, GetInputStyle());

        int currentRareLv = GetMaterialPurchaseRareLevel();
        int currentItemLv = GetMaterialPurchaseItemLevel();
        DrawMaterialSelectorRow(
            new Rect(rect.x + 12f, rect.y + 76f, rect.width - 24f, 72f),
            "材料品级",
            currentRareLv,
            ref _materialRareInput,
            GetRareLevelName,
            GetRareLevelColor,
            "残品", "下品", "中品", "上品", "珍品", "极品");
        DrawMaterialSelectorRow(
            new Rect(rect.x + 12f, rect.y + 152f, rect.width - 24f, 72f),
            "材料等级",
            currentItemLv,
            ref _materialItemLvInput,
            GetItemLevelName,
            GetItemLevelColor,
            "劣质", "普通", "优质", "精良", "完美", "绝世");
        AutoApplyTradeInputs();

    }

    private void DrawMaterialSelectorRow(
        Rect rect,
        string title,
        int currentValue,
        ref string? input,
        Func<int, string> getName,
        Func<int, Color> getColor,
        params string[] optionLabels)
    {
        const float inputWidth = 42f;
        const float buttonGap = 6f;

        GUI.Label(new Rect(rect.x, rect.y, rect.width - inputWidth - 12f, 24f), $"{title} >= {getName(currentValue)}({currentValue})", GetLabelStyle());
        input ??= currentValue.ToString(CultureInfo.InvariantCulture);
        input = GUI.TextField(new Rect(rect.xMax - inputWidth, rect.y - 4f, inputWidth, 28f), input, GetInputStyle());

        float buttonsY = rect.y + 30f;
        float buttonWidth = (rect.width - buttonGap * (optionLabels.Length - 1)) / optionLabels.Length;
        for (int i = 0; i < optionLabels.Length; i++)
        {
            Rect buttonRect = new Rect(rect.x + i * (buttonWidth + buttonGap), buttonsY, buttonWidth, 28f);
            if (DrawFlatButton(buttonRect, optionLabels[i], getColor(i)))
                input = i.ToString(CultureInfo.InvariantCulture);
        }
    }

    private void DrawStatusSection(Rect rect)
    {
        if (_statusTimer <= 0f)
            return;

        DrawBorderedRect(rect, SectionFill, BorderColor);
        GUIStyle labelStyle = new GUIStyle(GetLabelStyle());
        if (_statusMsg.StartsWith("✅"))
            labelStyle.normal.textColor = new Color(0.53f, 1f, 0.53f, 1f);
        else if (_statusMsg.StartsWith("⚠"))
            labelStyle.normal.textColor = new Color(1f, 0.84f, 0.4f, 1f);
        else
            labelStyle.normal.textColor = new Color(1f, 0.53f, 0.53f, 1f);

        GUI.Label(new Rect(rect.x + 10f, rect.y + 8f, rect.width - 20f, 24f), _statusMsg, labelStyle);
    }

    private void AutoApplyPositiveFloatInput(ref MelonPreferences_Entry<float> entry, string? input)
    {
        if (!TryApplyPositiveFloat(input, out float value))
            return;

        if (ReferenceEquals(entry, CombatPracticeExpRate) || ReferenceEquals(entry, SeclusionTrainingExpRate))
        {
            if (!Mathf.Approximately(PracticalExpRateValue, value))
            {
                ApplyPracticalExpRate(value);
                _cat?.SaveToFile(false);
            }

            return;
        }

        if (Mathf.Approximately(entry.Value, value))
            return;

        entry.Value = value;
        _cat?.SaveToFile(false);
    }

    private void AutoApplyTradeInputs()
    {
        bool changed = false;

        if (TryApplyPositiveFloat(_treasureProfitInput, out float treasureProfit) &&
            !Mathf.Approximately(TreasureProfitRate.Value, treasureProfit))
        {
            TreasureProfitRate.Value = treasureProfit;
            changed = true;
        }

        if (TryApplyPositiveFloat(_treasureSellPriceInput, out float treasureSellPrice) &&
            !Mathf.Approximately(TreasureSellPriceRate.Value, treasureSellPrice))
        {
            TreasureSellPriceRate.Value = treasureSellPrice;
            changed = true;
        }

        if (TryApplyNonNegativeInt(_treasureMinProfitInput, out int treasureMinProfit) &&
            TreasureMinProfit.Value != treasureMinProfit)
        {
            TreasureMinProfit.Value = treasureMinProfit;
            changed = true;
        }

        if (TryApplyRareLevel(_materialRareInput, out int materialRareLv) &&
            MaterialPurchaseMinRareLv.Value != materialRareLv)
        {
            MaterialPurchaseMinRareLv.Value = materialRareLv;
            changed = true;
        }

        if (TryApplyRareLevel(_materialItemLvInput, out int materialItemLv) &&
            MaterialPurchaseMinItemLv.Value != materialItemLv)
        {
            MaterialPurchaseMinItemLv.Value = materialItemLv;
            changed = true;
        }

        if (changed)
            _cat?.SaveToFile(false);
    }

    private static bool TryApplyPositiveFloat(string? input, out float value)
    {
        if (float.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && value > 0f)
            return true;

        value = 0f;
        return false;
    }

    private static bool TryApplyRareLevel(string? input, out int rareLv)
    {
        if (int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out rareLv))
        {
            rareLv = Mathf.Clamp(rareLv, 0, 5);
            return true;
        }

        rareLv = 0;
        return false;
    }

    private static bool TryApplyNonNegativeInt(string? input, out int value)
    {
        if (int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out value) && value >= 0)
            return true;

        value = 0;
        return false;
    }

    private static void ApplyPreset(ref MelonPreferences_Entry<float> entry, ref string? input, float val)
    {
        if (ReferenceEquals(entry, Instance.CombatPracticeExpRate) || ReferenceEquals(entry, Instance.SeclusionTrainingExpRate))
            Instance.ApplyPracticalExpRate(val);
        else
            entry.Value = val;

        input = val.ToString("F1", CultureInfo.InvariantCulture);
        Instance._cat?.SaveToFile(false);
    }
}
