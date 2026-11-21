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

    public void AutoEvaluate(float avgFps)
    {
        if (avgFps < 28.0f && CurrentTier > GraphicsTier.Low)
        {
            ApplyTier(CurrentTier - 1);
        }
        else if (avgFps >= 58.0f && CurrentTier < GraphicsTier.High)
        {
            ApplyTier(CurrentTier + 1);
        }
    }
}
