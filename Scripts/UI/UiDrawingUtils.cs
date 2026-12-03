using System;
using Godot;

namespace BabyMonkey;

public static class UiDrawingUtils
{
    public static void DrawShadowedString(
        CanvasItem canvas,
        Font font,
        Vector2 pos,
        string text,
        int fontSize,
        Color color,
        Vector2 shadowOffset,
        float shadowAlpha = 0.68f)
    {
        canvas.DrawString(font, pos + shadowOffset, text, HorizontalAlignment.Left, -1.0f, fontSize, new Color(0.0f, 0.0f, 0.0f, shadowAlpha));
        canvas.DrawString(font, pos, text, HorizontalAlignment.Left, -1.0f, fontSize, color);
    }

    public static int FitFontSize(Font font, string text, int baseSize, float maxWidth, int minSize = 12)
    {
        if (maxWidth <= 0.0f || string.IsNullOrEmpty(text))
        {
            return baseSize;
        }

        Vector2 measured = font.GetStringSize(text, HorizontalAlignment.Left, -1.0f, baseSize);
        if (measured.X > maxWidth && measured.X > 1.0f)
        {
            return Mathf.Max(minSize, Mathf.FloorToInt(baseSize * (maxWidth / measured.X)));
        }
        return baseSize;
    }

    public static void DrawCartoonButton(
        CanvasItem canvas,
        Rect2 rect,
        string label,
        bool highlighted,
        Font font,
        int baseFontSize,
        float uiScale,
        Color fillColor,
        Color borderColor,
        Color textColor)
    {
        float pad = 3.0f * uiScale;
        Rect2 outerRect = new Rect2(rect.Position - new Vector2(pad, pad), rect.Size + new Vector2(pad * 2.0f, pad * 2.0f));
        canvas.DrawRect(outerRect, new Color(0.22f, 0.11f, 0.03f, 0.95f), true);
        canvas.DrawRect(rect, fillColor, true);
        Rect2 glossRect = new Rect2(rect.Position.X + 2.0f * uiScale, rect.Position.Y + 2.0f * uiScale, Mathf.Max(0.0f, rect.Size.X - 4.0f * uiScale), rect.Size.Y * 0.38f);
        canvas.DrawRect(glossRect, new Color(1.0f, 0.92f, 0.65f, highlighted ? 0.18f : 0.11f), true);
        canvas.DrawRect(rect, borderColor, false, (highlighted ? 3.8f : 2.8f) * uiScale);

        int fitSz = FitFontSize(font, label, baseFontSize, rect.Size.X - 24.0f * uiScale, 12);
        Vector2 sz = font.GetStringSize(label, HorizontalAlignment.Left, -1.0f, fitSz);
        Vector2 textPos = new Vector2(rect.Position.X + (rect.Size.X - sz.X) * 0.5f, rect.Position.Y + (rect.Size.Y + sz.Y * 0.56f) * 0.5f);
        DrawShadowedString(canvas, font, textPos, label, fitSz, textColor, new Vector2(2.0f, 2.0f) * uiScale, 0.70f);
    }

    public static void DrawPauseButton(CanvasItem canvas, Rect2 rect, string label, bool highlighted, Font font, int fontSize, float uiScale)
    {
        Color fill = highlighted ? new Color(0.52f, 0.28f, 0.06f, 0.96f) : new Color(0.40f, 0.21f, 0.05f, 0.94f);
        Color border = highlighted ? Colors.Yellow : Colors.Gold;
        Color textCol = highlighted ? new Color(1.15f, 1.15f, 0.90f) : Colors.White;
        DrawCartoonButton(canvas, rect, label, highlighted, font, fontSize, uiScale, fill, border, textCol);
    }

}
