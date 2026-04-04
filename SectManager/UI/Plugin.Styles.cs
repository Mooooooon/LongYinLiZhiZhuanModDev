using UnityEngine;

namespace SectManagerMod;

public partial class Plugin
{
    private static readonly Color WindowFill = new(0.12f, 0.12f, 0.14f, 1f);
    private static readonly Color PanelFill = new(0.18f, 0.18f, 0.21f, 1f);
    private static readonly Color HeaderFill = new(0.24f, 0.26f, 0.31f, 1f);
    private static readonly Color RowFill = new(0.22f, 0.22f, 0.25f, 1f);
    private static readonly Color AreaFill = new(0.30f, 0.24f, 0.16f, 1f);
    private static readonly Color BorderColor = new(0.04f, 0.04f, 0.04f, 1f);
    private static readonly Color SoftText = new(0.88f, 0.88f, 0.88f, 1f);

    private GUIStyle? _windowStyle;
    private GUIStyle? _windowHeaderStyle;
    private GUIStyle? _sectionTitleStyle;
    private GUIStyle? _labelStyle;
    private GUIStyle? _mutedLabelStyle;
    private GUIStyle? _cellLabelStyle;
    private GUIStyle? _centeredLabelStyle;
    private GUIStyle? _buttonTextStyle;

    private void EnsureUiStyles()
    {
        if (_windowStyle != null)
            return;

        _windowStyle = new GUIStyle(GUI.skin.window)
        {
            fontSize = 20,
            padding = new RectOffset(10, 10, 10, 10)
        };
        _windowStyle.normal.textColor = Color.white;

        _windowHeaderStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 22,
            fontStyle = FontStyle.Bold
        };
        _windowHeaderStyle.normal.textColor = Color.white;

        _sectionTitleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 17,
            fontStyle = FontStyle.Bold,
            wordWrap = false
        };
        _sectionTitleStyle.normal.textColor = Color.white;

        _labelStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 15,
            wordWrap = false,
            clipping = TextClipping.Clip,
            padding = new RectOffset(0, 0, 0, 0)
        };
        _labelStyle.normal.textColor = Color.white;

        _mutedLabelStyle = new GUIStyle(_labelStyle);
        _mutedLabelStyle.normal.textColor = SoftText;

        _cellLabelStyle = new GUIStyle(_labelStyle)
        {
            alignment = TextAnchor.MiddleLeft,
            clipping = TextClipping.Clip
        };

        _centeredLabelStyle = new GUIStyle(_labelStyle)
        {
            alignment = TextAnchor.MiddleCenter,
            clipping = TextClipping.Clip
        };

        _buttonTextStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            wordWrap = false,
            clipping = TextClipping.Clip
        };
        _buttonTextStyle.normal.textColor = Color.black;
    }

    private GUIStyle GetWindowStyle()
    {
        EnsureUiStyles();
        return _windowStyle!;
    }

    private GUIStyle GetWindowHeaderStyle()
    {
        EnsureUiStyles();
        return _windowHeaderStyle!;
    }

    private GUIStyle GetSectionTitleStyle()
    {
        EnsureUiStyles();
        return _sectionTitleStyle!;
    }

    private GUIStyle GetLabelStyle()
    {
        EnsureUiStyles();
        return _labelStyle!;
    }

    private GUIStyle GetMutedLabelStyle()
    {
        EnsureUiStyles();
        return _mutedLabelStyle!;
    }

    private GUIStyle GetCellLabelStyle()
    {
        EnsureUiStyles();
        return _cellLabelStyle!;
    }

    private GUIStyle GetCenteredLabelStyle()
    {
        EnsureUiStyles();
        return _centeredLabelStyle!;
    }

    private void DrawFilledRect(Rect rect, Color color)
    {
        Color oldColor = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, false);
        GUI.color = oldColor;
    }

    private void DrawBorderedRect(Rect rect, Color fillColor, Color borderColor, float borderWidth = 1f)
    {
        DrawFilledRect(rect, fillColor);
        DrawFilledRect(new Rect(rect.x, rect.y, rect.width, borderWidth), borderColor);
        DrawFilledRect(new Rect(rect.x, rect.yMax - borderWidth, rect.width, borderWidth), borderColor);
        DrawFilledRect(new Rect(rect.x, rect.y, borderWidth, rect.height), borderColor);
        DrawFilledRect(new Rect(rect.xMax - borderWidth, rect.y, borderWidth, rect.height), borderColor);
    }

    private bool DrawFlatButton(Rect rect, string text)
    {
        EnsureUiStyles();
        DrawBorderedRect(rect, Color.white, Color.black);
        GUI.Label(rect, text, _buttonTextStyle!);
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }

    private bool DrawFlatButton(Rect rect, string text, Color fillColor, Color textColor)
    {
        EnsureUiStyles();
        DrawBorderedRect(rect, fillColor, Color.black);

        GUIStyle colorStyle = new(_buttonTextStyle!);
        colorStyle.normal.textColor = textColor;
        colorStyle.hover.textColor = textColor;
        colorStyle.active.textColor = textColor;
        colorStyle.focused.textColor = textColor;
        colorStyle.onNormal.textColor = textColor;
        colorStyle.onHover.textColor = textColor;
        colorStyle.onActive.textColor = textColor;
        colorStyle.onFocused.textColor = textColor;

        GUI.Label(rect, text, colorStyle);
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }
}
