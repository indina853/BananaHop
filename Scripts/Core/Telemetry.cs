using System;
using System.Collections.Generic;

namespace BabyMonkey;

public sealed class Telemetry
{
    private const int SampleWindow = 60;
    private readonly float[] _frameTimes = new float[SampleWindow];
    private int _sampleIndex = 0;
    private int _sampleCount = 0;

    public float CurrentFps { get; private set; }
    public float AvgFrameTimeMs { get; private set; }
    public float PeakFrameTimeMs { get; private set; }
    public int ActiveEntities { get; set; }
    public int ActiveParticles { get; set; }
    public int ActivePoolObjects { get; set; }

    public void RecordFrame(float deltaSeconds)
    {
        float ms = deltaSeconds * 1000.0f;
        _frameTimes[_sampleIndex] = ms;
        _sampleIndex = (_sampleIndex + 1) % SampleWindow;
        if (_sampleCount < SampleWindow)
        {
            _sampleCount++;
        }

        float sum = 0.0f;
        float peak = 0.0f;
        for (int i = 0; i < _sampleCount; i++)
        {
            float t = _frameTimes[i];
            sum += t;
            if (t > peak)
            {
                peak = t;
            }
        }

        AvgFrameTimeMs = _sampleCount > 0 ? (sum / _sampleCount) : 0.0f;
        PeakFrameTimeMs = peak;
        CurrentFps = AvgFrameTimeMs > 0.0001f ? (1000.0f / AvgFrameTimeMs) : 0.0f;
    }
}
