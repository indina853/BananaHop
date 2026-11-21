using System;

namespace BabyMonkey;

public sealed class DeterministicClock
{
    public const float FixedDelta = 1.0f / 60.0f;
    private const double MaxAccumulator = 0.25;

    private double _accumulator;
    private ulong _ticks;
    private double _totalTime;

    public ulong Ticks => _ticks;
    public double TotalTime => _totalTime;
    public float SubFrameInterpolation => (float)(_accumulator / FixedDelta);

    public void Reset()
    {
        _accumulator = 0.0;
        _ticks = 0;
        _totalTime = 0.0;
    }

    public int Step(double rawDelta, Action<float> fixedUpdate)
    {
        if (rawDelta < 0.0)
        {
            rawDelta = 0.0;
        }

        _accumulator += Math.Min(rawDelta, MaxAccumulator);
        int steps = 0;

        while (_accumulator >= FixedDelta)
        {
            fixedUpdate?.Invoke(FixedDelta);
            _accumulator -= FixedDelta;
            _ticks++;
            _totalTime += FixedDelta;
            steps++;
        }

        return steps;
    }
}
