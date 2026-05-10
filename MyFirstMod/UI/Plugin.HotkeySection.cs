using UnityEngine;

namespace ExpMultiplierMod;

public partial class Plugin
{
    private void DrawHotkeySection(Rect rect)
    {
        DrawBorderedRect(rect, SectionFill, BorderColor);
        GUI.Label(new Rect(rect.x + 12f, rect.y + 8f, 220f, 24f), "<b>快捷键设置</b>", GetSectionTitleStyle());
        GUI.Label(
            new Rect(rect.x + 170f, rect.y + 10f, rect.width - 182f, 20f),
            "录制后直接按组合键，Esc 取消；功能按钮未出现时，对应快捷键不会生效。",
            GetSmallLabelStyle());

        const float paddingX = 12f;
        const float rowHeight = 30f;
        const float rowGap = 6f;
        const float columnGap = 16f;
        float columnWidth = (rect.width - paddingX * 2f - columnGap) * 0.5f;
        float leftX = rect.x + paddingX;
        float rightX = leftX + columnWidth + columnGap;
        float row1Y = rect.y + 40f;
        float row2Y = row1Y + rowHeight + rowGap;
        float row3Y = row2Y + rowHeight + rowGap;

        DrawHotkeyRow(new Rect(leftX, row1Y, columnWidth, rowHeight), HotkeyAction.ToggleWindow, "打开工具箱");
        DrawHotkeyRow(new Rect(rightX, row1Y, columnWidth, rowHeight), HotkeyAction.RefreshContext, "刷新/重ROLL");
        DrawHotkeyRow(new Rect(leftX, row2Y, columnWidth, rowHeight), HotkeyAction.SelectTreasure, "一键挑宝");
        DrawHotkeyRow(new Rect(rightX, row2Y, columnWidth, rowHeight), HotkeyAction.BuyTreasures, "珍宝捡漏");
        DrawHotkeyRow(new Rect(leftX, row3Y, columnWidth, rowHeight), HotkeyAction.BuyMaterials, "材料扫货");
        DrawHotkeyRow(new Rect(rightX, row3Y, columnWidth, rowHeight), HotkeyAction.BuyHighGradeTreasures, "高品珍宝");
    }

    private void DrawHotkeyRow(Rect rect, HotkeyAction action, string title)
    {
        DrawBorderedRect(rect, RowFill, BorderColor);

        HotkeyBinding binding = GetHotkeyBinding(action);
        bool capturing = _capturingHotkeyAction == action;
        float labelWidth = 124f;
        float buttonWidth = 80f;
        float resetWidth = 54f;
        float gap = 8f;
        float hotkeyX = rect.x + 8f + labelWidth;
        float buttonX = rect.xMax - resetWidth - gap - buttonWidth;
        float resetX = rect.xMax - resetWidth;
        float hotkeyWidth = Mathf.Max(72f, buttonX - hotkeyX - gap);

        GUI.Label(new Rect(rect.x + 8f, rect.y + 4f, labelWidth, 22f), title, GetLabelStyle());
        GUI.Label(
            new Rect(hotkeyX, rect.y + 5f, hotkeyWidth, 20f),
            capturing ? "请按组合键..." : binding.GetDisplayText(),
            GetSmallLabelStyle());

        if (DrawFlatButton(new Rect(buttonX, rect.y + 1f, buttonWidth, 28f), capturing ? "取消录制" : "录制"))
            _capturingHotkeyAction = capturing ? null : action;

        if (DrawFlatButton(new Rect(resetX, rect.y + 1f, resetWidth, 28f), "默认"))
        {
            binding.ResetToDefault();
            PersistHotkeyBindings();
            if (capturing)
                _capturingHotkeyAction = null;
            ShowStatus($"✅ {binding.DisplayName}已恢复为 {binding.GetDisplayText()}");
        }
    }
}
