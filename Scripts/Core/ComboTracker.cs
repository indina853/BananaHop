using System;
using Godot;

namespace BabyMonkey;

public sealed class ComboTracker
{
    public const float MaxComboTime = 2.5f;
    public const float MaxMultiplier = 5.0f;

    public int ComboCount { get; private set; }
    public float Multiplier { get; private set; } = 1.0f;
    public float TimeRemaining { get; private set; }
    public bool IsActive => ComboCount > 0 && TimeRemaining > 0.0f;

    public event Action<int, float> ComboStepped;
    public event Action ComboBroken;
    public event Action<string> TierAchieved;

    private int _lastTier;

    public void Reset()
    {
        ComboCount = 0;
        Multiplier = 1.0f;
        TimeRemaining = 0.0f;
        _lastTier = 0;
    }

    public void AddTrick(int basePoints = 1)
    {
        ComboCount += basePoints;
        TimeRemaining = MaxComboTime;
        Multiplier = Mathf.Min(MaxMultiplier, 1.0f + (ComboCount * 0.15f));

        int currentTier = GetTierIndex(ComboCount);
        if (currentTier > _lastTier)
        {
            _lastTier = currentTier;
            TierAchieved?.Invoke(GetTierName(currentTier));
        }

        ComboStepped?.Invoke(ComboCount, Multiplier);
    }

    public void Update(float dt)
    {
        if (ComboCount <= 0)
        {
            return;
        }

        TimeRemaining -= dt;
        if (TimeRemaining <= 0.0f)
        {
            BreakCombo();
        }
    }

    public void BreakCombo()
    {
        if (ComboCount > 0)
        {
            ComboBroken?.Invoke();
        }
        Reset();
    }

    public int CalculateScore(int rawScore)
    {
        return Mathf.RoundToInt(rawScore * Multiplier);
    }

    private static int GetTierIndex(int count)
    {
        if (count >= 25) return 5;
        if (count >= 15) return 4;
        if (count >= 10) return 3;
        if (count >= 5) return 2;
        if (count >= 2) return 1;
        return 0;
    }

    public static string GetTierName(int tierIndex)
    {
        return tierIndex switch
        {
            5 => "UNSTOPPABLE!",
            4 => "AMAZING!",
            3 => "SUPER!",
            2 => "GREAT!",
            1 => "NICE!",
            _ => string.Empty
        };
    }
}
