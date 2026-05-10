using System;
using MelonLoader;
using UnityEngine;

namespace ExpMultiplierMod;

public partial class Plugin
{
    private const float FloatingCanvasWidth = 1920f;
    private const float FloatingCanvasHeight = 1080f;
    private const float DragThreshold = 4f;

    private FloatingButtonGroupState _tradeButtonGroupState = null!;
    private FloatingButtonState _identifyButtonState = null!;
    private FloatingButtonState _governTributeButtonState = null!;
    private FloatingButtonGroupState _auctionButtonGroupState = null!;
    private FloatingButtonState _breakthroughButtonState = null!;
    private FloatingButtonState _forgeButtonState = null!;
    private FloatingButtonState _fightMatchRewardButtonState = null!;

    private sealed class FloatingButtonState
    {
        public FloatingButtonState(MelonPreferences_Entry<float> xEntry, MelonPreferences_Entry<float> yEntry, float defaultX, float defaultY, float width, float height)
        {
            XEntry = xEntry;
            YEntry = yEntry;
            DefaultX = defaultX;
            DefaultY = defaultY;
            Rect = new Rect(defaultX, defaultY, width, height);
        }

        public MelonPreferences_Entry<float> XEntry { get; }
        public MelonPreferences_Entry<float> YEntry { get; }
        public float DefaultX { get; }
        public float DefaultY { get; }
        public Rect Rect { get; set; }
        public bool IsVisible { get; set; }
        public bool IsDragging { get; set; }
        public bool DragMoved { get; set; }
        public Vector2 DragOffset { get; set; }
        public Vector2 MouseDownPosition { get; set; }
    }

    private sealed class FloatingButtonGroupState
    {
        public FloatingButtonGroupState(MelonPreferences_Entry<float> xEntry, MelonPreferences_Entry<float> yEntry, float defaultX, float defaultY, float buttonWidth, float buttonHeight, float gap, int buttonCount)
        {
            XEntry = xEntry;
            YEntry = yEntry;
            DefaultX = defaultX;
            DefaultY = defaultY;
            ButtonWidth = buttonWidth;
            ButtonHeight = buttonHeight;
            Gap = gap;
            ButtonCount = buttonCount;
            Rect = new Rect(defaultX, defaultY, buttonWidth * buttonCount + gap * (buttonCount - 1), buttonHeight);
        }

        public MelonPreferences_Entry<float> XEntry { get; }
        public MelonPreferences_Entry<float> YEntry { get; }
        public float DefaultX { get; }
        public float DefaultY { get; }
        public float ButtonWidth { get; }
        public float ButtonHeight { get; }
        public float Gap { get; }
        public int ButtonCount { get; }
        public Rect Rect { get; set; }
        public bool IsVisible { get; set; }
        public bool IsDragging { get; set; }
        public bool DragMoved { get; set; }
        public Vector2 DragOffset { get; set; }
        public Vector2 MouseDownPosition { get; set; }
        public int MouseDownButtonIndex { get; set; } = -1;
    }

    private void InitializeFloatingButtonStates()
    {
        _tradeButtonGroupState = CreateFloatingButtonGroupState("tradeGroupFixed", 919f / 2560f * 1920f, 100f, ((1640f - 919f) / 2560f * 1920f - 24f) / 3f, 50f, 12f, 3);
        _identifyButtonState = CreateFloatingButtonState("identify", 1920f / 2f + 400f, 160f, 160f, 50f);
        _governTributeButtonState = CreateFloatingButtonState("governTributeChoose", 1159f / 2560f * 1920f, 1050f / 1440f * 1080f, 180f, 50f);
        _auctionButtonGroupState = CreateFloatingButtonGroupState("auctionGroup", 1920f / 2f + 400f, 160f, 160f, 50f, 12f, 2);
        _breakthroughButtonState = CreateFloatingButtonState("breakthrough", 1920f / 2f + 400f, 160f, 170f, 50f);
        _forgeButtonState = CreateFloatingButtonState("forge", 1920f / 2f + 400f, 160f, 170f, 50f);
        _fightMatchRewardButtonState = CreateFloatingButtonState("fightMatchReward", 1920f / 2f + 380f, 120f, 170f, 50f);
    }

    private void ResetFloatingButtonPositions()
    {
        ResetFloatingButtonGroupPosition(_tradeButtonGroupState);
        ResetFloatingButtonPosition(_identifyButtonState);
        ResetFloatingButtonPosition(_governTributeButtonState);
        ResetFloatingButtonGroupPosition(_auctionButtonGroupState);
        ResetFloatingButtonPosition(_breakthroughButtonState);
        ResetFloatingButtonPosition(_forgeButtonState);
        ResetFloatingButtonPosition(_fightMatchRewardButtonState);
        _cat?.SaveToFile(false);
        ShowStatus("✅ 已恢复悬浮按钮默认位置");
    }

    private static void ResetFloatingButtonPosition(FloatingButtonState state)
    {
        state.Rect = new Rect(state.DefaultX, state.DefaultY, state.Rect.width, state.Rect.height);
        state.XEntry.Value = state.DefaultX;
        state.YEntry.Value = state.DefaultY;
        state.IsDragging = false;
        state.DragMoved = false;
    }

    private static void ResetFloatingButtonGroupPosition(FloatingButtonGroupState state)
    {
        state.Rect = new Rect(state.DefaultX, state.DefaultY, state.Rect.width, state.Rect.height);
        state.XEntry.Value = state.DefaultX;
        state.YEntry.Value = state.DefaultY;
        state.IsDragging = false;
        state.DragMoved = false;
        state.MouseDownButtonIndex = -1;
    }

    private FloatingButtonState CreateFloatingButtonState(string key, float defaultX, float defaultY, float width, float height)
    {
        MelonPreferences_Entry<float> xEntry = _cat!.CreateEntry<float>($"{key}FloatingButtonX", defaultX, description: $"{key} 悬浮按钮 X 坐标");
        MelonPreferences_Entry<float> yEntry = _cat.CreateEntry<float>($"{key}FloatingButtonY", defaultY, description: $"{key} 悬浮按钮 Y 坐标");

        var state = new FloatingButtonState(xEntry, yEntry, defaultX, defaultY, width, height);
        state.Rect = new Rect(
            Mathf.Clamp(xEntry.Value, 0f, FloatingCanvasWidth - width),
            Mathf.Clamp(yEntry.Value, 0f, FloatingCanvasHeight - height),
            width,
            height);
        return state;
    }

    private FloatingButtonGroupState CreateFloatingButtonGroupState(string key, float defaultX, float defaultY, float buttonWidth, float buttonHeight, float gap, int buttonCount)
    {
        MelonPreferences_Entry<float> xEntry = _cat!.CreateEntry<float>($"{key}X", defaultX, description: $"{key} 悬浮按钮组 X 坐标");
        MelonPreferences_Entry<float> yEntry = _cat.CreateEntry<float>($"{key}Y", defaultY, description: $"{key} 悬浮按钮组 Y 坐标");

        float width = buttonWidth * buttonCount + gap * (buttonCount - 1);
        var state = new FloatingButtonGroupState(xEntry, yEntry, defaultX, defaultY, buttonWidth, buttonHeight, gap, buttonCount);
        state.Rect = new Rect(
            Mathf.Clamp(xEntry.Value, 0f, FloatingCanvasWidth - width),
            Mathf.Clamp(yEntry.Value, 0f, FloatingCanvasHeight - buttonHeight),
            width,
            buttonHeight);
        return state;
    }

    private void DrawTradeFloatingButtonGroup(bool visible)
    {
        _tradeButtonGroupState.IsVisible = visible;
        if (!visible)
        {
            _tradeButtonGroupState.IsDragging = false;
            _tradeButtonGroupState.DragMoved = false;
            _tradeButtonGroupState.MouseDownButtonIndex = -1;
            return;
        }

        int clickedIndex = HandleFloatingButtonGroupInteraction(_tradeButtonGroupState);
        Rect directionRect = new(
            _tradeButtonGroupState.Rect.center.x - 70f,
            _tradeButtonGroupState.Rect.y - 42f,
            140f,
            34f);
        if (DrawFlatButton(directionRect, GetTradeActionDirectionText()))
            ToggleTradeActionDirection();

        DrawRichFlatButtonVisual(GetFloatingButtonGroupItemRect(_tradeButtonGroupState, 0), GetFloatingButtonLabel("💰 珍宝捡漏", HotkeyAction.BuyTreasures), floating: true);
        DrawRichFlatButtonVisual(GetFloatingButtonGroupItemRect(_tradeButtonGroupState, 1), GetFloatingButtonLabel("💎 高品珍宝", HotkeyAction.BuyHighGradeTreasures), floating: true);
        DrawRichFlatButtonVisual(GetFloatingButtonGroupItemRect(_tradeButtonGroupState, 2), GetFloatingButtonLabel("📦 材料扫货", HotkeyAction.BuyMaterials), floating: true);

        if (clickedIndex == 0)
            AutoBuyTreasures();
        else if (clickedIndex == 1)
            AutoBuyHighGradeTreasures();
        else if (clickedIndex == 2)
            AutoBuyMaterials();
    }

    private void DrawFloatingActionButton(FloatingButtonState state, bool visible, string text, Action onClick)
    {
        state.IsVisible = visible;
        if (!visible)
        {
            state.IsDragging = false;
            state.DragMoved = false;
            return;
        }

        bool clicked = HandleFloatingButtonInteraction(state);
        DrawRichFlatButtonVisual(state.Rect, text, floating: true);

        if (clicked)
            onClick();
    }

    private void DrawAuctionFloatingButtonGroup(bool visible)
    {
        _auctionButtonGroupState.IsVisible = visible;
        if (!visible)
        {
            _auctionButtonGroupState.IsDragging = false;
            _auctionButtonGroupState.DragMoved = false;
            _auctionButtonGroupState.MouseDownButtonIndex = -1;
            return;
        }

        int clickedIndex = HandleFloatingButtonGroupInteraction(_auctionButtonGroupState);
        DrawRichFlatButtonVisual(GetFloatingButtonGroupItemRect(_auctionButtonGroupState, 0), GetFloatingButtonLabel("🔄 刷新商品", HotkeyAction.RefreshContext), floating: true);

        string autoBidText = Instance.AutoAuctionBidEnabled.Value
            ? "<b><size=16>🤖 自动出价</size></b>\n<size=12>已开启</size>"
            : "<b><size=16>🤖 自动出价</size></b>\n<size=12>已关闭</size>";
        DrawRichFlatButtonVisual(GetFloatingButtonGroupItemRect(_auctionButtonGroupState, 1), autoBidText, floating: true);

        if (clickedIndex == 0)
            RefreshAuction();
        else if (clickedIndex == 1)
            ToggleAutoAuctionBid();
    }

    private bool HandleFloatingButtonInteraction(FloatingButtonState state)
    {
        Event currentEvent = Event.current;
        if (currentEvent == null)
            return false;

        Rect rect = state.Rect;
        switch (currentEvent.type)
        {
            case EventType.MouseDown:
                if (currentEvent.button == 0 && rect.Contains(currentEvent.mousePosition))
                {
                    state.IsDragging = true;
                    state.DragMoved = false;
                    state.DragOffset = currentEvent.mousePosition - rect.position;
                    state.MouseDownPosition = currentEvent.mousePosition;
                    GUI.FocusControl(null);
                    currentEvent.Use();
                }
                break;

            case EventType.MouseDrag:
                if (state.IsDragging)
                {
                    Vector2 targetPosition = currentEvent.mousePosition - state.DragOffset;
                    targetPosition = ClampFloatingPosition(targetPosition, rect.size);
                    if (!state.DragMoved && Vector2.Distance(currentEvent.mousePosition, state.MouseDownPosition) >= DragThreshold)
                        state.DragMoved = true;

                    state.Rect = new Rect(targetPosition.x, targetPosition.y, rect.width, rect.height);
                    currentEvent.Use();
                }
                break;

            case EventType.MouseUp:
                if (currentEvent.button == 0 && state.IsDragging)
                {
                    bool isClick = !state.DragMoved && state.Rect.Contains(currentEvent.mousePosition);
                    PersistFloatingPosition(state.XEntry, state.YEntry, state.Rect.position);
                    state.IsDragging = false;
                    state.DragMoved = false;
                    currentEvent.Use();
                    return isClick;
                }
                break;
        }

        return false;
    }

    private int HandleFloatingButtonGroupInteraction(FloatingButtonGroupState state)
    {
        Event currentEvent = Event.current;
        if (currentEvent == null)
            return -1;

        Rect rect = state.Rect;
        switch (currentEvent.type)
        {
            case EventType.MouseDown:
                if (currentEvent.button == 0 && rect.Contains(currentEvent.mousePosition))
                {
                    state.IsDragging = true;
                    state.DragMoved = false;
                    state.DragOffset = currentEvent.mousePosition - rect.position;
                    state.MouseDownPosition = currentEvent.mousePosition;
                    state.MouseDownButtonIndex = GetFloatingButtonGroupItemIndex(state, currentEvent.mousePosition);
                    GUI.FocusControl(null);
                    currentEvent.Use();
                }
                break;

            case EventType.MouseDrag:
                if (state.IsDragging)
                {
                    Vector2 targetPosition = currentEvent.mousePosition - state.DragOffset;
                    targetPosition = ClampFloatingPosition(targetPosition, rect.size);
                    if (!state.DragMoved && Vector2.Distance(currentEvent.mousePosition, state.MouseDownPosition) >= DragThreshold)
                        state.DragMoved = true;

                    state.Rect = new Rect(targetPosition.x, targetPosition.y, rect.width, rect.height);
                    currentEvent.Use();
                }
                break;

            case EventType.MouseUp:
                if (currentEvent.button == 0 && state.IsDragging)
                {
                    int releaseButtonIndex = GetFloatingButtonGroupItemIndex(state, currentEvent.mousePosition);
                    bool isClick = !state.DragMoved
                        && releaseButtonIndex >= 0
                        && releaseButtonIndex == state.MouseDownButtonIndex;

                    PersistFloatingPosition(state.XEntry, state.YEntry, state.Rect.position);
                    state.IsDragging = false;
                    state.DragMoved = false;
                    state.MouseDownButtonIndex = -1;
                    currentEvent.Use();
                    return isClick ? releaseButtonIndex : -1;
                }
                break;
        }

        return -1;
    }

    private static Rect GetFloatingButtonGroupItemRect(FloatingButtonGroupState state, int index)
    {
        return new Rect(
            state.Rect.x + index * (state.ButtonWidth + state.Gap),
            state.Rect.y,
            state.ButtonWidth,
            state.ButtonHeight);
    }

    private static int GetFloatingButtonGroupItemIndex(FloatingButtonGroupState state, Vector2 mousePosition)
    {
        for (int i = 0; i < state.ButtonCount; i++)
        {
            if (GetFloatingButtonGroupItemRect(state, i).Contains(mousePosition))
                return i;
        }

        return -1;
    }

    private static Vector2 ClampFloatingPosition(Vector2 targetPosition, Vector2 size)
    {
        return new Vector2(
            Mathf.Clamp(targetPosition.x, 0f, FloatingCanvasWidth - size.x),
            Mathf.Clamp(targetPosition.y, 0f, FloatingCanvasHeight - size.y));
    }

    private void PersistFloatingPosition(MelonPreferences_Entry<float> xEntry, MelonPreferences_Entry<float> yEntry, Vector2 position)
    {
        xEntry.Value = position.x;
        yEntry.Value = position.y;
        _cat?.SaveToFile(false);
    }

    private bool IsMouseOverFloatingButtons(Vector2 scaledMousePos)
    {
        return IsFloatingButtonGroupHovered(_tradeButtonGroupState, scaledMousePos)
            || IsTradeDirectionButtonHovered(scaledMousePos)
            || IsFloatingButtonHovered(_identifyButtonState, scaledMousePos)
            || IsFloatingButtonHovered(_governTributeButtonState, scaledMousePos)
            || IsFloatingButtonGroupHovered(_auctionButtonGroupState, scaledMousePos)
            || IsFloatingButtonHovered(_breakthroughButtonState, scaledMousePos)
            || IsFloatingButtonHovered(_forgeButtonState, scaledMousePos)
            || IsFloatingButtonHovered(_fightMatchRewardButtonState, scaledMousePos);
    }

    private static bool IsFloatingButtonHovered(FloatingButtonState state, Vector2 scaledMousePos)
    {
        return state.IsVisible && state.Rect.Contains(scaledMousePos);
    }

    private bool IsTradeDirectionButtonHovered(Vector2 scaledMousePos)
    {
        if (!_tradeButtonGroupState.IsVisible)
            return false;

        Rect directionRect = new(
            _tradeButtonGroupState.Rect.center.x - 70f,
            _tradeButtonGroupState.Rect.y - 42f,
            140f,
            34f);
        return directionRect.Contains(scaledMousePos);
    }

    private static bool IsFloatingButtonGroupHovered(FloatingButtonGroupState state, Vector2 scaledMousePos)
    {
        return state.IsVisible && state.Rect.Contains(scaledMousePos);
    }
}
