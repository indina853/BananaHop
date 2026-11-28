using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;

namespace BabyMonkey;

public sealed class GlobalLeaderboardEntry
{
    public int Rank { get; set; }
    public string AccountId { get; set; } = "";
    public string PlayerName { get; set; } = "";
    public int Score { get; set; }
    public int Bananas { get; set; }
    public string Costume { get; set; } = StoreCatalog.DefaultCostumeId;
    public long Date { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    public bool IsCurrentPlayer { get; set; }
}

public sealed class LeaderboardManager
{
    private const string LeaderboardFileName = "user://leaderboard_global.json";
    private readonly string _leaderboardPath;
    private readonly List<GlobalLeaderboardEntry> _entries = new List<GlobalLeaderboardEntry>();

    public LeaderboardManager()
    {
        _leaderboardPath = ProjectSettings.GlobalizePath(LeaderboardFileName);
        LoadLeaderboard();
        if (_entries.Count == 0)
        {
            SeedInitialLeaderboard();
            SaveLeaderboard();
        }
    }

    public void SubmitScore(string accountId, string playerName, int score, int bananas, string costumeId)
    {
        if (score <= 0)
        {
            return;
        }

        string effectiveId = string.IsNullOrEmpty(accountId) ? "guest_player" : accountId;
        string effectiveName = string.IsNullOrEmpty(playerName) ? "Guest Rider" : playerName;

        GlobalLeaderboardEntry existing = null;
        for (int i = 0; i < _entries.Count; i++)
        {
            if (string.Equals(_entries[i].AccountId, effectiveId, StringComparison.OrdinalIgnoreCase))
            {
                existing = _entries[i];
                break;
            }
        }

        if (existing != null)
        {
            if (score > existing.Score)
            {
                existing.Score = score;
                existing.Bananas = Math.Max(existing.Bananas, bananas);
                existing.Costume = costumeId;
                existing.Date = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            }
            existing.PlayerName = effectiveName;
        }
        else
        {
            _entries.Add(new GlobalLeaderboardEntry
            {
                AccountId = effectiveId,
                PlayerName = effectiveName,
                Score = score,
                Bananas = bananas,
                Costume = costumeId,
                Date = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            });
        }

        RecomputeRanks();
        SaveLeaderboard();
    }

    public List<GlobalLeaderboardEntry> GetDisplayEntries(string currentPlayerId, int maxCount = 10)
    {
        List<GlobalLeaderboardEntry> result = new List<GlobalLeaderboardEntry>();
        int count = Math.Min(maxCount, _entries.Count);

        bool currentPlayerIncluded = false;
        for (int i = 0; i < count; i++)
        {
            GlobalLeaderboardEntry src = _entries[i];
            bool isMe = !string.IsNullOrEmpty(currentPlayerId) && string.Equals(src.AccountId, currentPlayerId, StringComparison.OrdinalIgnoreCase);
            if (isMe)
            {
                currentPlayerIncluded = true;
            }

            result.Add(new GlobalLeaderboardEntry
            {
                Rank = src.Rank,
                AccountId = src.AccountId,
                PlayerName = src.PlayerName,
                Score = src.Score,
                Bananas = src.Bananas,
                Costume = src.Costume,
                Date = src.Date,
                IsCurrentPlayer = isMe
            });
        }

        if (!currentPlayerIncluded && !string.IsNullOrEmpty(currentPlayerId))
        {
            for (int i = count; i < _entries.Count; i++)
            {
                GlobalLeaderboardEntry src = _entries[i];
                if (string.Equals(src.AccountId, currentPlayerId, StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(new GlobalLeaderboardEntry
                    {
                        Rank = src.Rank,
                        AccountId = src.AccountId,
                        PlayerName = src.PlayerName,
                        Score = src.Score,
                        Bananas = src.Bananas,
                        Costume = src.Costume,
                        Date = src.Date,
                        IsCurrentPlayer = true
                    });
                    break;
                }
            }
        }

        return result;
    }

    public int GetPlayerRank(string accountId)
    {
        if (string.IsNullOrEmpty(accountId))
        {
            return -1;
        }

        for (int i = 0; i < _entries.Count; i++)
        {
            if (string.Equals(_entries[i].AccountId, accountId, StringComparison.OrdinalIgnoreCase))
            {
                return _entries[i].Rank;
            }
        }
        return -1;
    }

    private void RecomputeRanks()
    {
        _entries.Sort((a, b) => b.Score.CompareTo(a.Score));
        for (int i = 0; i < _entries.Count; i++)
        {
            _entries[i].Rank = i + 1;
        }
    }

    private void SeedInitialLeaderboard()
    {
        _entries.Clear();
        _entries.Add(new GlobalLeaderboardEntry { Rank = 1, AccountId = "seed_1", PlayerName = "BananaKing99", Score = 148250, Bananas = 2450, Costume = "dojo" });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 2, AccountId = "seed_2", PlayerName = "SuperChimp", Score = 112400, Bananas = 1820, Costume = "super" });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 3, AccountId = "seed_3", PlayerName = "PiggySpeed", Score = 94800, Bananas = 1530, Costume = "xmas" });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 4, AccountId = "seed_4", PlayerName = "NinjaRider", Score = 81500, Bananas = 1290, Costume = "dojo" });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 5, AccountId = "seed_5", PlayerName = "JungleHero", Score = 67200, Bananas = 980, Costume = "default" });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 6, AccountId = "seed_6", PlayerName = "GhostMonkey", Score = 55900, Bananas = 840, Costume = "halloween" });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 7, AccountId = "seed_7", PlayerName = "BerryHopper", Score = 48300, Bananas = 710, Costume = "default" });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 8, AccountId = "seed_8", PlayerName = "RetroRunner", Score = 41100, Bananas = 630, Costume = "super" });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 9, AccountId = "seed_9", PlayerName = "PigMaster", Score = 35400, Bananas = 520, Costume = "default" });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 10, AccountId = "seed_10", PlayerName = "Chimpster", Score = 29800, Bananas = 410, Costume = "default" });
        RecomputeRanks();
    }

    private void LoadLeaderboard()
    {
        if (!File.Exists(_leaderboardPath))
        {
            return;
        }

        try
        {
            string json = File.ReadAllText(_leaderboardPath);
            List<GlobalLeaderboardEntry> list = JsonSerializer.Deserialize<List<GlobalLeaderboardEntry>>(json);
            if (list != null && list.Count > 0)
            {
                _entries.Clear();
                _entries.AddRange(list);
                RecomputeRanks();
            }
        }
        catch (Exception ex)
        {
            GameLog.Warn("LeaderboardManager", $"Failed loading leaderboard: {ex.Message}");
        }
    }

    private void SaveLeaderboard()
    {
        try
        {
            string json = JsonSerializer.Serialize(_entries, new JsonSerializerOptions { WriteIndented = true });
            string dir = Path.GetDirectoryName(_leaderboardPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            File.WriteAllText(_leaderboardPath, json);
        }
        catch (Exception ex)
        {
            GameLog.Error("LeaderboardManager", $"Failed saving leaderboard: {ex.Message}");
        }
    }
}
