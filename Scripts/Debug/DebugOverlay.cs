using System;
using Godot;

namespace BabyMonkey;

public sealed class DebugOverlay
{
    private const float RefreshIntervalSeconds = 0.25f;
    private readonly string[] _lines = new string[9];
    private int _lastAuditCount = -1;
    private bool _lastJumpDown;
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

    public void ForceRefresh()
    {
        _refreshTimer = 0.0f;
    }

    public void Draw(
        CanvasItem canvas,
        Telemetry telemetry,
        MemoryAuditor auditor,
        QualityProfile quality,
        SeasonType season,
        IPlatformServices platform,
        InputBindingConfig inputConfig,
        bool isJumpDown,
        string activeInputDevice,
        string displayModeLabel,
        int resWidth,
        int resHeight,
        bool vsyncEnabled,
        int fpsLimit,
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
        if (_refreshTimer <= 0.0f || _lastAuditCount != auditor.TotalAudits || _lastJumpDown != isJumpDown || _lines[0] == null)
        {
            _refreshTimer = RefreshIntervalSeconds;
            _lastAuditCount = auditor.TotalAudits;
            _lastJumpDown = isJumpDown;

            double workingSetMb = auditor.WorkingSetBytes / (1024.0 * 1024.0);
            double heapMb = auditor.CurrentHeapBytes / (1024.0 * 1024.0);
            string jumpKeyName = inputConfig != null ? inputConfig.GetPrimaryJumpKeyName() : "SPACE";
            string jumpState = isJumpDown ? "DOWN" : "UP";
            string vsyncText = vsyncEnabled ? "On" : "Off";
            string capText = fpsLimit > 0 ? $"{fpsLimit} FPS" : "Uncapped";

            _lines[0] = $"FPS: {telemetry.CurrentFps:F1} ({telemetry.AvgFrameTimeMs:F2} ms | Peak: {telemetry.PeakFrameTimeMs:F2} ms)";
            _lines[1] = $"Memory: {workingSetMb:F1} MB RAM | {heapMb:F2} MB GC Heap";
            _lines[2] = $"GC Collections: G0:{auditor.GcGen0Count} G1:{auditor.GcGen1Count} G2:{auditor.GcGen2Count}";
            _lines[3] = $"Display: {resWidth}x{resHeight} | {displayModeLabel}";
            _lines[4] = $"Sync: VSync {vsyncText} | Cap: {capText}";
            _lines[5] = $"Input: {activeInputDevice} | Jump [{jumpKeyName}]: {jumpState}";
            _lines[6] = $"Entities: {telemetry.ActiveEntities} | Particles: {telemetry.ActiveParticles}";
            _lines[7] = $"Quality: {quality.CurrentTier} | Season: {season}";
            _lines[8] = $"Platform: {platform.PlayerDisplayName} [Auth: {platform.IsAuthenticated}]";
        }

        float s = Mathf.Max(1.0f, uiScale);
        Vector2 pos = new Vector2(originX, originY);
        Vector2 boxSize = new Vector2(440.0f * s, 214.0f * s);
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
