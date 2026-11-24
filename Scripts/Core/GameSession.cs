using System;

namespace BabyMonkey;

public sealed class GameSession
{
    public event Action<GameSession> StateChanged;
    public event Action<int> ScoreChanged;
    public event Action<int> CoinsChanged;
    public event Action<int> StreakChanged;

    private const float PixelsPerDistancePoint = 25.0f;

    public int Score { get; private set; }
    public int DistanceScore { get; private set; }
    public int BonusScore { get; private set; }
    public float DistanceTraveled { get; private set; }
    public int HighScore { get; private set; }
    public int PreviousHighScore { get; private set; }
    public int Coins { get; private set; }
    public int TotalCoins { get; private set; }
    public int Streak { get; private set; }
    public int LongestStreak { get; private set; }
    public int RecordStreak { get; private set; }
    public int WingsCount { get; private set; }
    public float ComboTimer { get; private set; }

    public bool IsNewHighScore => Score > PreviousHighScore && Score > 0;
    public string RankText => IsNewHighScore ? "1st" : "2nd";

    public void SetSavedStats(int highScore, int totalCoins, int wingsCount = 0, int recordStreak = 0)
    {
        HighScore = highScore;
        PreviousHighScore = highScore;
        TotalCoins = totalCoins;
        WingsCount = wingsCount;
        RecordStreak = recordStreak;
        NotifyChanged();
    }

    public bool TryBuyWings(int cost = 50)
    {
        if (TotalCoins < cost)
        {
            return false;
        }

        TotalCoins -= cost;
        WingsCount++;
        NotifyChanged();
        return true;
    }

    public void ResetRun()
    {
        PreviousHighScore = HighScore;
        DistanceTraveled = 0.0f;
        DistanceScore = 0;
        BonusScore = 0;
        Score = 0;
        Coins = 0;
        Streak = 0;
        LongestStreak = 0;
        ComboTimer = 0.0f;
        ScoreChanged?.Invoke(0);
        CoinsChanged?.Invoke(0);
        StreakChanged?.Invoke(0);
        NotifyChanged();
    }

    public void AddDistance(float deltaPixels)
    {
        if (deltaPixels <= 0.0f)
        {
            return;
        }

        DistanceTraveled += deltaPixels;
        int newDistanceScore = (int)(DistanceTraveled / PixelsPerDistancePoint);
        if (newDistanceScore != DistanceScore)
        {
            DistanceScore = newDistanceScore;
            RecalculateScore();
        }
    }

    public void AddPickupBonus(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        BonusScore += amount;
        RecalculateScore();
    }

    private void RecalculateScore()
    {
        int newScore = DistanceScore + BonusScore;
        if (newScore != Score)
        {
            Score = newScore;
            if (Score > HighScore)
            {
                HighScore = Score;
            }

            ScoreChanged?.Invoke(Score);
            NotifyChanged();
        }
    }

    public void AddCoin(int count = 1)
    {
        if (count <= 0)
        {
            return;
        }

        Coins += count;
        TotalCoins += count;
        CoinsChanged?.Invoke(Coins);
        NotifyChanged();
    }

    public void AddStreak()
    {
        Streak++;
        ComboTimer = 4.0f;
        if (Streak > LongestStreak)
        {
            LongestStreak = Streak;
        }

        StreakChanged?.Invoke(Streak);
        NotifyChanged();
    }

    public void ResetStreak()
    {
        if (Streak == 0)
        {
            return;
        }

        Streak = 0;
        ComboTimer = 0.0f;
        StreakChanged?.Invoke(0);
        NotifyChanged();
    }

    public void UpdateComboTimer(float dt)
    {
        if (Streak <= 0)
        {
            return;
        }

        ComboTimer -= dt;
        if (ComboTimer <= 0.0f)
        {
            ResetStreak();
        }
    }

    public void EndRun()
    {
        if (Score > HighScore)
        {
            HighScore = Score;
        }

        if (LongestStreak > RecordStreak)
        {
            RecordStreak = LongestStreak;
        }

        NotifyChanged();
    }

    private void NotifyChanged()
    {
        StateChanged?.Invoke(this);
    }
}
