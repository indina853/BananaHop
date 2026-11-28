using Godot;

namespace BabyMonkey;

public static class UiMetrics
{
    public const float ReferenceWidth = 1920.0f;
    public const float ReferenceHeight = 1080.0f;
    public const float QuantizationStep = 1.0f / 64.0f;
    public const int MinimumFontPixels = 10;
    public const int FontPixelStep = 2;

    public static float Aspect(Vector2 viewport)
    {
        return Mathf.Max(1.0f, viewport.X) / Mathf.Max(1.0f, viewport.Y);
    }

    public static float Scale(float viewportWidth, float viewportHeight)
    {
        float w = Mathf.Max(1.0f, viewportWidth);
        float h = Mathf.Max(1.0f, viewportHeight);
        return Quantize(Mathf.Min(w / ReferenceWidth, h / ReferenceHeight));
    }

    public static float Scale(Vector2 viewport)
    {
        return Scale(viewport.X, viewport.Y);
    }

    public static float Scale(float viewportWidth, float viewportHeight, float multiplier)
    {
        return Scale(viewportWidth, viewportHeight) * multiplier;
    }

    public static float Quantize(float value)
    {
        float clamped = Mathf.Max(QuantizationStep, value);
        return Mathf.Floor((clamped / QuantizationStep) + 0.5f) * QuantizationStep;
    }

    public static int FontPixels(float basePixels, float scale)
    {
        int requested = Mathf.RoundToInt(basePixels * scale);
        int stepped = Mathf.RoundToInt((float)requested / FontPixelStep) * FontPixelStep;
        return Mathf.Max(MinimumFontPixels, stepped);
    }

    public static int Pixels(float logicalPixels, float scale)
    {
        return Mathf.RoundToInt(logicalPixels * scale);
    }
}