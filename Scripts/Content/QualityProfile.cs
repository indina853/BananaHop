using System;

namespace BabyMonkey;

public enum GraphicsTier
{
    Low,
    Medium,
    High
}

public sealed class QualityProfile
{
    public GraphicsTier CurrentTier { get; private set; } = GraphicsTier.High;
    public bool EnableParticles { get; private set; } = true;
    public int MaxActiveParticles { get; private set; } = 80;
    public bool EnableFullParallax { get; private set; } = true;
    public float DustSpawnInterval { get; private set; } = 0.12f;
    public bool AutoScaleEnabled { get; set; } = false;

    public void ApplyTier(GraphicsTier tier)
    {
        CurrentTier = tier;
        switch (tier)
        {
            case GraphicsTier.Low:
                EnableParticles = false;
                MaxActiveParticles = 15;
                EnableFullParallax = false;
                DustSpawnInterval = 0.35f;
                break;
            case GraphicsTier.Medium:
                EnableParticles = true;
                MaxActiveParticles = 40;
                EnableFullParallax = true;
                DustSpawnInterval = 0.18f;
                break;
            case GraphicsTier.High:
            default:
                EnableParticles = true;
                MaxActiveParticles = 80;
                EnableFullParallax = true;
                DustSpawnInterval = 0.12f;
                break;
        }
        GameLog.Info("QualityProfile", $"Applied graphics tier: {tier}");
    }

    public void SetParticlesEnabled(bool enabled)
    {
        EnableParticles = enabled;
    }

    public void SetFullParallax(bool enabled)
    {
        EnableFullParallax = enabled;
    }

    private float _lowFpsDuration;

    public void AutoEvaluate(float avgFps, float dt = 0.016f)
    {
        if (!AutoScaleEnabled)
        {
            return;
        }

        if (avgFps > 0.1f && avgFps < 24.0f)
        {
            _lowFpsDuration += dt;
            if (_lowFpsDuration >= 2.5f && CurrentTier > GraphicsTier.Low)
            {
                _lowFpsDuration = 0.0f;
                ApplyTier(CurrentTier - 1);
            }
        }
        else
        {
            _lowFpsDuration = 0.0f;
            if (avgFps >= 55.0f && CurrentTier < GraphicsTier.High)
            {
                ApplyTier(CurrentTier + 1);
            }
        }
    }
}
