using System;
using Godot;

namespace BabyMonkey;

public sealed class DebugOverlay
{
    private readonly string[] _lines = new string[8];
    private int _lastAuditCount = -1;
    private float _refreshTimer = 0.0f;

    public bool Visible { get; set; } = false;

    public void Toggle()
    {
        Visible = !Visible;
        if (Visible)
        {
            _refreshTimer = 0.0f;
        }
    }

    public void Draw(
        CanvasItem canvas,
        Telemetry telemetry,
        MemoryAuditor auditor,
        QualityProfile quality,
        SeasonType season,
        IPlatformServices platform,
        Font font,
        float dt = 0.016f,
        float originX = 16.0f,
        float originY = 16.0f,
        float uiScale = 1.0f)
    {
        if (!Visible || canvas == null || font == null)
        {
            return;
        }

        _refreshTimer -= dt;
        if (_refreshTimer <= 0.0f || _lastAuditCount != auditor.TotalAudits || _lines[0] == null)
        {
            _refreshTimer = 0.15f;
            _lastAuditCount = auditor.TotalAudits;
            _lines[0] = $"FPS: {telemetry.CurrentFps:F1} ({telemetry.AvgFrameTimeMs:F2} ms)";
            _lines[1] = $"Peak Frame: {telemetry.PeakFrameTimeMs:F2} ms";
            _lines[2] = $"Heap: {auditor.CurrentHeapBytes / 1024} KB (Peak: {auditor.PeakHeapBytes / 1024} KB)";
            _lines[3] = $"GC Collections: G0:{auditor.GcGen0Count} G1:{auditor.GcGen1Count} G2:{auditor.GcGen2Count}";
            _lines[4] = $"Entities: {telemetry.ActiveEntities} | Particles: {telemetry.ActiveParticles}";
            _lines[5] = $"Graphics Tier: {quality.CurrentTier}";
            _lines[6] = $"Season: {season}";
            _lines[7] = $"Platform: {platform.PlayerDisplayName} [Auth: {platform.IsAuthenticated}]";
        }

        float s = Mathf.Max(1.0f, uiScale);
        Vector2 pos = new Vector2(originX, originY);
        Vector2 boxSize = new Vector2(360.0f * s, 196.0f * s);
        canvas.DrawRect(new Rect2(pos, boxSize), new Color(0.0f, 0.0f, 0.0f, 0.85f), true);
        canvas.DrawRect(new Rect2(pos, boxSize), Colors.Cyan, false, 1.5f * s);

        float y = pos.Y + 24.0f * s;
        float x = pos.X + 14.0f * s;
        int fontSize = Mathf.RoundToInt(15.0f * s);

        for (int i = 0; i < _lines.Length; i++)
        {
            canvas.DrawString(font, new Vector2(x, y), _lines[i], HorizontalAlignment.Left, -1.0f, fontSize, Colors.White);
            y += 21.0f * s;
        }
    }
}
