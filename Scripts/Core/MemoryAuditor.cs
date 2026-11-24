using System;
using System.Diagnostics;

namespace BabyMonkey;

public sealed class MemoryAuditor
{
    private const float AuditIntervalSeconds = 0.5f;
    private readonly Process _currentProcess = Process.GetCurrentProcess();
    private float _timer = 0.0f;
    private long _lastBytes = 0;

    public long WorkingSetBytes { get; private set; }
    public long CurrentHeapBytes { get; private set; }
    public long PeakHeapBytes { get; private set; }
    public long DeltaBytes { get; private set; }
    public int GcGen0Count { get; private set; }
    public int GcGen1Count { get; private set; }
    public int GcGen2Count { get; private set; }
    public int TotalAudits { get; private set; }

    public void Update(float dt)
    {
        _timer += dt;
        if (_timer < AuditIntervalSeconds)
        {
            return;
        }

        _timer = 0.0f;
        PerformAudit();
    }

    public void PerformAudit()
    {
        _currentProcess.Refresh();
        WorkingSetBytes = _currentProcess.WorkingSet64;

        long current = GC.GetTotalMemory(false);
        DeltaBytes = current - _lastBytes;
        _lastBytes = current;
        CurrentHeapBytes = current;

        if (current > PeakHeapBytes)
        {
            PeakHeapBytes = current;
        }

        GcGen0Count = GC.CollectionCount(0);
        GcGen1Count = GC.CollectionCount(1);
        GcGen2Count = GC.CollectionCount(2);
        TotalAudits++;

        if (DeltaBytes > 5 * 1024 * 1024)
        {
            GameLog.Warn("MemoryAuditor", $"Heap surge detected: +{DeltaBytes / 1024} KB (Total: {CurrentHeapBytes / 1024} KB)");
        }
    }
}
