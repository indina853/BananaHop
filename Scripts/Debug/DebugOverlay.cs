using System;
using Godot;

namespace BabyMonkey;

public sealed class DebugOverlay
{
    public bool Visible { get; set; } = false;

    public void Toggle()
    {
        Visible = !Visible;
    }

    public void Draw(
        CanvasItem canvas,
        Telemetry telemetry,
        MemoryAuditor auditor,
        QualityProfile quality,
        SeasonType season,
        IPlatformServices platform,
        Font font)
    {
        if (!Visible || canvas == null || font == null)
        {
            return;
        }

        Vector2 pos = new Vector2(10.0f, 10.0f);
        Vector2 boxSize = new Vector2(300.0f, 180.0f);
        canvas.DrawRect(new Rect2(pos, boxSize), new Color(0.0f, 0.0f, 0.0f, 0.85f), true);
        canvas.DrawRect(new Rect2(pos, boxSize), Colors.Cyan, false, 1.5f);

        float y = pos.Y + 20.0f;
        float x = pos.X + 12.0f;
        int fontSize = 14;

        string[] lines =
        {
            $"FPS: {telemetry.CurrentFps:F1} ({telemetry.AvgFrameTimeMs:F2} ms)",
            $"Peak Frame: {telemetry.PeakFrameTimeMs:F2} ms",
            $"Heap: {auditor.CurrentHeapBytes / 1024} KB (Peak: {auditor.PeakHeapBytes / 1024} KB)",
            $"GC Collections: G0:{auditor.GcGen0Count} G1:{auditor.GcGen1Count} G2:{auditor.GcGen2Count}",
            $"Entities: {telemetry.ActiveEntities} | Particles: {telemetry.ActiveParticles}",
            $"Graphics Tier: {quality.CurrentTier}",
            $"Season: {season}",
            $"Platform: {platform.PlayerDisplayName} [Auth: {platform.IsAuthenticated}]"
        };

        for (int i = 0; i < lines.Length; i++)
        {
            canvas.DrawString(font, new Vector2(x, y), lines[i], HorizontalAlignment.Left, -1.0f, fontSize, Colors.White);
            y += 19.0f;
        }
    }
}
