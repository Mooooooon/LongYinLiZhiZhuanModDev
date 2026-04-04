using UnityEngine;

namespace ExpMultiplierMod;

public partial class Plugin
{
    private GUIStyle? _windowStyle;
    private GUIStyle? _windowHeaderStyle;
    private GUIStyle? _titleStyle;
    private GUIStyle? _sectionTitleStyle;
    private GUIStyle? _labelStyle;
    private GUIStyle? _smallLabelStyle;
    private GUIStyle? _inputStyle;
    private GUIStyle? _buttonTextStyle;
    private GUIStyle? _richButtonTextStyle;
    private GUIStyle? _floatingButtonTextStyle;

    private void EnsureUiStyles()
    {
        if (_windowStyle != null)
            return;

        _windowStyle = new GUIStyle(GUI.skin.window);
        _windowStyle.normal.textColor = Color.white;
        _windowStyle.hover.textColor = Color.white;
        _windowStyle.active.textColor = Color.white;
        _windowStyle.focused.textColor = Color.white;
        _windowStyle.onNormal.textColor = Color.white;
        _windowStyle.onHover.textColor = Color.white;
        _windowStyle.onActive.textColor = Color.white;
        _windowStyle.onFocused.textColor = Color.white;
        _windowStyle.fontSize = 20;
        _windowStyle.padding = new RectOffset(10, 10, 10, 10);

        _windowHeaderStyle = new GUIStyle(GUI.skin.label);
        _windowHeaderStyle.alignment = TextAnchor.MiddleCenter;
        _windowHeaderStyle.fontSize = 21;
        _windowHeaderStyle.fontStyle = FontStyle.Bold;
        _windowHeaderStyle.normal.textColor = Color.white;

        _titleStyle = new GUIStyle(GUI.skin.label);
        _titleStyle.richText = true;
        _titleStyle.fontSize = 17;
        _titleStyle.fontStyle = FontStyle.Bold;
        _titleStyle.normal.textColor = Color.white;

        _sectionTitleStyle = new GUIStyle(GUI.skin.label);
        _sectionTitleStyle.richText = true;
        _sectionTitleStyle.fontSize = 17;
        _sectionTitleStyle.fontStyle = FontStyle.Bold;
        _sectionTitleStyle.normal.textColor = Color.white;

        _labelStyle = new GUIStyle(GUI.skin.label);
        _labelStyle.richText = true;
        _labelStyle.fontSize = 16;
        _labelStyle.normal.textColor = Color.white;

        _smallLabelStyle = new GUIStyle(_labelStyle);
        _smallLabelStyle.fontSize = 13;

        _inputStyle = new GUIStyle(GUI.skin.textField);
        _inputStyle.fontSize = 17;
        _inputStyle.alignment = TextAnchor.MiddleLeft;
        _inputStyle.padding = new RectOffset(8, 8, 4, 4);

        _buttonTextStyle = new GUIStyle(GUI.skin.label);
        _buttonTextStyle.alignment = TextAnchor.MiddleCenter;
        _buttonTextStyle.fontSize = 15;
        _buttonTextStyle.fontStyle = FontStyle.Bold;
        _buttonTextStyle.normal.textColor = Color.black;

        _richButtonTextStyle = new GUIStyle(_buttonTextStyle);
        _richButtonTextStyle.richText = true;

        _floatingButtonTextStyle = new GUIStyle(_buttonTextStyle);
        _floatingButtonTextStyle.richText = true;
        _floatingButtonTextStyle.fontSize = 14;
    }

    private GUIStyle GetWindowStyle()
    {
        EnsureUiStyles();
        return _windowStyle!;
    }

    private GUIStyle GetTitleStyle()
    {
        EnsureUiStyles();
        return _titleStyle!;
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

    private GUIStyle GetSmallLabelStyle()
    {
        EnsureUiStyles();
        return _smallLabelStyle!;
    }

    private GUIStyle GetInputStyle()
    {
        EnsureUiStyles();
        return _inputStyle!;
    }

    private GUIStyle GetFloatingButtonTextStyle()
    {
        EnsureUiStyles();
        return _floatingButtonTextStyle!;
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
        DrawFlatButtonVisual(rect, text);
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }

    private bool DrawFlatButton(Rect rect, string text, Color textColor)
    {
        EnsureUiStyles();
        DrawFlatButtonVisual(rect, text, textColor);
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }

    private bool DrawRichFlatButton(Rect rect, string text, bool floating = false)
    {
        EnsureUiStyles();
        DrawRichFlatButtonVisual(rect, text, floating);
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }

    private void DrawFlatButtonVisual(Rect rect, string text)
    {
        EnsureUiStyles();
        DrawBorderedRect(rect, Color.white, Color.black);
        GUI.Label(rect, text, _buttonTextStyle!);
    }

    private void DrawFlatButtonVisual(Rect rect, string text, Color textColor)
    {
        EnsureUiStyles();
        DrawBorderedRect(rect, Color.white, Color.black);

        GUIStyle colorStyle = new GUIStyle(_buttonTextStyle!);
        colorStyle.normal.textColor = textColor;
        colorStyle.hover.textColor = textColor;
        colorStyle.active.textColor = textColor;
        colorStyle.focused.textColor = textColor;
        colorStyle.onNormal.textColor = textColor;
        colorStyle.onHover.textColor = textColor;
        colorStyle.onActive.textColor = textColor;
        colorStyle.onFocused.textColor = textColor;
        GUI.Label(rect, text, colorStyle);
    }

    private void DrawRichFlatButtonVisual(Rect rect, string text, bool floating = false)
    {
        EnsureUiStyles();
        DrawBorderedRect(rect, Color.white, Color.black);
        GUI.Label(rect, text, floating ? _floatingButtonTextStyle! : _richButtonTextStyle!);
    }
}
