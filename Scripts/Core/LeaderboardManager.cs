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
    public bool IsFriend { get; set; }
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

    public int GetEntryCount(string currentPlayerId, bool friendsOnly)
    {
        if (!friendsOnly)
        {
            return _entries.Count;
        }

        int count = 0;
        for (int i = 0; i < _entries.Count; i++)
        {
            bool isMe = !string.IsNullOrEmpty(currentPlayerId) && string.Equals(_entries[i].AccountId, currentPlayerId, StringComparison.OrdinalIgnoreCase);
            if (_entries[i].IsFriend || isMe)
            {
                count++;
            }
        }
        return count;
    }

    public List<GlobalLeaderboardEntry> GetDisplayEntriesPaged(string currentPlayerId, bool friendsOnly, int offset, int maxCount = 6)
    {
        List<GlobalLeaderboardEntry> filtered = new List<GlobalLeaderboardEntry>(_entries.Count);
        for (int i = 0; i < _entries.Count; i++)
        {
            GlobalLeaderboardEntry entry = _entries[i];
            bool isMe = !string.IsNullOrEmpty(currentPlayerId) && string.Equals(entry.AccountId, currentPlayerId, StringComparison.OrdinalIgnoreCase);
            if (!friendsOnly || entry.IsFriend || isMe)
            {
                filtered.Add(entry);
            }
        }

        List<GlobalLeaderboardEntry> result = new List<GlobalLeaderboardEntry>(maxCount);
        int safeOffset = Math.Clamp(offset, 0, Math.Max(0, filtered.Count - maxCount));
        int count = Math.Min(maxCount, filtered.Count - safeOffset);

        for (int i = 0; i < count; i++)
        {
            GlobalLeaderboardEntry src = filtered[safeOffset + i];
            bool isMe = !string.IsNullOrEmpty(currentPlayerId) && string.Equals(src.AccountId, currentPlayerId, StringComparison.OrdinalIgnoreCase);
            result.Add(new GlobalLeaderboardEntry
            {
                Rank = src.Rank,
                AccountId = src.AccountId,
                PlayerName = src.PlayerName,
                Score = src.Score,
                Bananas = src.Bananas,
                Costume = src.Costume,
                Date = src.Date,
                IsFriend = src.IsFriend,
                IsCurrentPlayer = isMe
            });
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
        _entries.Add(new GlobalLeaderboardEntry { Rank = 1, AccountId = "seed_1", PlayerName = "BananaKing99", Score = 158400, Bananas = 2840, Costume = "dojo", IsFriend = true });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 2, AccountId = "seed_2", PlayerName = "SuperChimp", Score = 124800, Bananas = 2150, Costume = "super", IsFriend = true });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 3, AccountId = "seed_3", PlayerName = "PiggySpeed", Score = 98700, Bananas = 1680, Costume = "xmas", IsFriend = false });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 4, AccountId = "seed_4", PlayerName = "NinjaRider", Score = 84500, Bananas = 1420, Costume = "dojo", IsFriend = true });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 5, AccountId = "seed_5", PlayerName = "JungleHero", Score = 71200, Bananas = 1080, Costume = "default", IsFriend = false });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 6, AccountId = "seed_6", PlayerName = "GhostMonkey", Score = 58900, Bananas = 890, Costume = "halloween", IsFriend = true });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 7, AccountId = "seed_7", PlayerName = "BerryHopper", Score = 49200, Bananas = 740, Costume = "default", IsFriend = true });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 8, AccountId = "seed_8", PlayerName = "RetroRunner", Score = 42500, Bananas = 650, Costume = "super", IsFriend = false });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 9, AccountId = "seed_9", PlayerName = "PigMaster", Score = 36800, Bananas = 530, Costume = "default", IsFriend = true });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 10, AccountId = "seed_10", PlayerName = "Chimpster", Score = 31200, Bananas = 420, Costume = "default", IsFriend = false });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 11, AccountId = "seed_11", PlayerName = "SwiftTail", Score = 27500, Bananas = 370, Costume = "xmas", IsFriend = true });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 12, AccountId = "seed_12", PlayerName = "TurboOink", Score = 24100, Bananas = 310, Costume = "default", IsFriend = false });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 13, AccountId = "seed_13", PlayerName = "ApeEscape", Score = 21400, Bananas = 280, Costume = "dojo", IsFriend = true });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 14, AccountId = "seed_14", PlayerName = "BaconBlitz", Score = 18900, Bananas = 240, Costume = "halloween", IsFriend = false });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 15, AccountId = "seed_15", PlayerName = "GoldenSnack", Score = 16200, Bananas = 195, Costume = "default", IsFriend = false });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 16, AccountId = "seed_16", PlayerName = "WildChimp", Score = 13800, Bananas = 160, Costume = "super", IsFriend = true });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 17, AccountId = "seed_17", PlayerName = "PiggyPuff", Score = 11500, Bananas = 130, Costume = "default", IsFriend = false });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 18, AccountId = "seed_18", PlayerName = "JungleDash", Score = 9400, Bananas = 95, Costume = "xmas", IsFriend = true });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 19, AccountId = "seed_19", PlayerName = "MonkeyMagic", Score = 7800, Bananas = 75, Costume = "default", IsFriend = false });
        _entries.Add(new GlobalLeaderboardEntry { Rank = 20, AccountId = "seed_20", PlayerName = "OinkRider", Score = 5600, Bananas = 50, Costume = "default", IsFriend = false });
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
