using System;
using System.Collections.Generic;

namespace BabyMonkey;

public sealed class GameSession
{
    public event Action<GameSession> StateChanged;
    public event Action<int> ScoreChanged;
    public event Action<int> CoinsChanged;
    public event Action<int> StreakChanged;

    private const float PixelsPerDistancePoint = 25.0f;

    private readonly HashSet<string> _unlockedCostumes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        StoreCatalog.DefaultCostumeId
    };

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
    public int RevivesUsedThisRun { get; private set; }
    public int BananasCollected { get; private set; }
    public int RipeBananasCollected { get; private set; }
    public int TotalBananasCollected { get; private set; }
    public int BananaRewardCoins { get; private set; }
    public float ComboTimer { get; private set; }
    public string EquippedCostumeId { get; private set; } = StoreCatalog.DefaultCostumeId;
    public IReadOnlyCollection<string> UnlockedCostumes => _unlockedCostumes;

    public bool IsNewHighScore => Score > PreviousHighScore && Score > 0;
    public string RankText => IsNewHighScore ? "1st" : "2nd";

    public void SetSavedStats(
        int highScore,
        int totalCoins,
        int wingsCount = 0,
        int recordStreak = 0,
        IEnumerable<string> unlockedCostumes = null,
        string equippedCostumeId = null,
        int totalBananas = 0)
    {
        HighScore = Math.Max(0, highScore);
        PreviousHighScore = HighScore;
        TotalCoins = Math.Max(0, totalCoins);
        WingsCount = Math.Max(0, wingsCount);
        RecordStreak = Math.Max(0, recordStreak);
        TotalBananasCollected = Math.Max(0, totalBananas);

        _unlockedCostumes.Clear();
        _unlockedCostumes.Add(StoreCatalog.DefaultCostumeId);
        if (unlockedCostumes != null)
        {
            foreach (string costumeId in unlockedCostumes)
            {
                if (StoreCatalog.IsValidCostumeId(costumeId))
                {
                    _unlockedCostumes.Add(costumeId.ToLowerInvariant());
                }
            }
        }

        if (!string.IsNullOrEmpty(equippedCostumeId) &&
            StoreCatalog.IsValidCostumeId(equippedCostumeId) &&
            _unlockedCostumes.Contains(equippedCostumeId))
        {
            EquippedCostumeId = equippedCostumeId.ToLowerInvariant();
        }
        else
        {
            EquippedCostumeId = StoreCatalog.DefaultCostumeId;
        }

        NotifyChanged();
    }

    public bool IsCostumeUnlocked(string costumeId)
    {
        if (string.IsNullOrEmpty(costumeId))
        {
            return false;
        }

        return _unlockedCostumes.Contains(costumeId);
    }

    public bool IsCostumeEquipped(string costumeId)
    {
        if (string.IsNullOrEmpty(costumeId))
        {
            return false;
        }

        return string.Equals(EquippedCostumeId, costumeId, StringComparison.OrdinalIgnoreCase);
    }

    public bool TryBuyWings(int cost = StoreCatalog.AngelWingsPrice)
    {
        if (cost < 0 || TotalCoins < cost)
        {
            return false;
        }

        TotalCoins -= cost;
        WingsCount++;
        NotifyChanged();
        return true;
    }

    public bool TryUseWings()
    {
        if (WingsCount <= 0)
        {
            return false;
        }

        WingsCount--;
        RevivesUsedThisRun++;
        NotifyChanged();
        return true;
    }

    public bool TryBuyCostume(string costumeId, int cost)
    {
        if (!StoreCatalog.IsValidCostumeId(costumeId) || cost < 0)
        {
            return false;
        }

        if (_unlockedCostumes.Contains(costumeId) || TotalCoins < cost)
        {
            return false;
        }

        string normalized = costumeId.ToLowerInvariant();
        TotalCoins -= cost;
        _unlockedCostumes.Add(normalized);
        EquippedCostumeId = normalized;
        NotifyChanged();
        return true;
    }

    public bool TryExchangeBananasForCoins(int bananaCost, int coinReward)
    {
        if (bananaCost < 0 || TotalBananasCollected < bananaCost || coinReward <= 0)
        {
            return false;
        }

        TotalBananasCollected -= bananaCost;
        TotalCoins += coinReward;
        NotifyChanged();
        return true;
    }

    public bool TryEquipCostume(string costumeId)
    {
        if (string.IsNullOrEmpty(costumeId) ||
            string.Equals(costumeId, StoreCatalog.DefaultCostumeId, StringComparison.OrdinalIgnoreCase))
        {
            EquippedCostumeId = StoreCatalog.DefaultCostumeId;
            NotifyChanged();
            return true;
        }

        if (!_unlockedCostumes.Contains(costumeId))
        {
            return false;
        }

        EquippedCostumeId = costumeId.ToLowerInvariant();
        NotifyChanged();
        return true;
    }

    public void UnequipCostume()
    {
        if (string.Equals(EquippedCostumeId, StoreCatalog.DefaultCostumeId, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        EquippedCostumeId = StoreCatalog.DefaultCostumeId;
        NotifyChanged();
    }

    public void AddTotalCoins(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        TotalCoins += amount;
        NotifyChanged();
    }

    public void CollectBanana(bool isRipe)
    {
        if (isRipe)
        {
            RipeBananasCollected++;
            BananasCollected++;
            TotalBananasCollected++;
            AddCoin(2);
        }
        else
        {
            BananasCollected++;
            TotalBananasCollected++;
            AddCoin(1);
        }
    }

    public void ResetRun()
    {
        PreviousHighScore = HighScore;
        DistanceTraveled = 0.0f;
        DistanceScore = 0;
        BonusScore = 0;
        Score = 0;
        Coins = 0;
        BananasCollected = 0;
        RipeBananasCollected = 0;
        BananaRewardCoins = 0;
        Streak = 0;
        LongestStreak = 0;
        RevivesUsedThisRun = 0;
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
