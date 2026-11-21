using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using Godot;

namespace BabyMonkey;

public sealed class LocalPlatform : IPlatformServices
{
    private readonly string _leaderboardPath;
    private readonly string _cloudSavePath;
    private readonly List<LeaderboardEntry> _cachedScores = new List<LeaderboardEntry>();

    public bool IsAuthenticated { get; private set; } = true;
    public string PlayerId => "PC_LOCAL_PLAYER";
    public string PlayerDisplayName => "Baby Monkey Rider";

    public LocalPlatform()
    {
        _leaderboardPath = ProjectSettings.GlobalizePath("user://leaderboard_local.json");
        _cloudSavePath = ProjectSettings.GlobalizePath("user://cloud_save_local.dat");
        LoadLocalLeaderboard();
    }

    public void Authenticate(Action<bool> onComplete)
    {
        IsAuthenticated = true;
        GameLog.Info("LocalPlatform", $"Authenticated as {PlayerDisplayName} ({PlayerId})");
        onComplete?.Invoke(true);
    }

    public void SubmitScore(string leaderboardId, long score, Action<bool> onComplete = null)
    {
        _cachedScores.Add(new LeaderboardEntry(PlayerDisplayName, score, 0));
        _cachedScores.Sort((a, b) => b.Score.CompareTo(a.Score));

        List<LeaderboardEntry> ranked = new List<LeaderboardEntry>(_cachedScores.Count);
        for (int i = 0; i < _cachedScores.Count; i++)
        {
            ranked.Add(new LeaderboardEntry(_cachedScores[i].PlayerName, _cachedScores[i].Score, i + 1));
        }

        _cachedScores.Clear();
        _cachedScores.AddRange(ranked);
        SaveLocalLeaderboard();
        onComplete?.Invoke(true);
    }

    public void LoadScores(string leaderboardId, Action<List<LeaderboardEntry>> onComplete)
    {
        onComplete?.Invoke(new List<LeaderboardEntry>(_cachedScores));
    }

    public void SaveCloudData(string key, byte[] data, Action<bool> onComplete = null)
    {
        if (data == null)
        {
            onComplete?.Invoke(false);
            return;
        }

        try
        {
            using SHA256 sha = SHA256.Create();
            byte[] hash = sha.ComputeHash(data);
            byte[] package = new byte[hash.Length + data.Length];
            Buffer.BlockCopy(hash, 0, package, 0, hash.Length);
            Buffer.BlockCopy(data, 0, package, hash.Length, data.Length);
            File.WriteAllBytes(_cloudSavePath, package);
            onComplete?.Invoke(true);
        }
        catch (Exception ex)
        {
            GameLog.Error("LocalPlatform", $"SaveCloudData failed: {ex.Message}");
            onComplete?.Invoke(false);
        }
    }

    public void LoadCloudData(string key, Action<byte[]> onComplete)
    {
        if (!File.Exists(_cloudSavePath))
        {
            onComplete?.Invoke(null);
            return;
        }

        try
        {
            byte[] package = File.ReadAllBytes(_cloudSavePath);
            if (package.Length <= 32)
            {
                onComplete?.Invoke(null);
                return;
            }

            byte[] storedHash = new byte[32];
            byte[] data = new byte[package.Length - 32];
            Buffer.BlockCopy(package, 0, storedHash, 0, 32);
            Buffer.BlockCopy(package, 32, data, 0, data.Length);

            using SHA256 sha = SHA256.Create();
            byte[] computedHash = sha.ComputeHash(data);

            for (int i = 0; i < 32; i++)
            {
                if (storedHash[i] != computedHash[i])
                {
                    GameLog.Error("LocalPlatform", "Cloud data integrity check failed: Hash mismatch!");
                    onComplete?.Invoke(null);
                    return;
                }
            }

            onComplete?.Invoke(data);
        }
        catch (Exception ex)
        {
            GameLog.Error("LocalPlatform", $"LoadCloudData failed: {ex.Message}");
            onComplete?.Invoke(null);
        }
    }

    private void LoadLocalLeaderboard()
    {
        if (!File.Exists(_leaderboardPath))
        {
            return;
        }

        try
        {
            string json = File.ReadAllText(_leaderboardPath);
            List<LeaderboardEntry> items = JsonSerializer.Deserialize<List<LeaderboardEntry>>(json);
            if (items != null)
            {
                _cachedScores.Clear();
                _cachedScores.AddRange(items);
            }
        }
        catch (Exception ex)
        {
            GameLog.Warn("LocalPlatform", $"Failed loading local leaderboard: {ex.Message}");
        }
    }

    private void SaveLocalLeaderboard()
    {
        try
        {
            string json = JsonSerializer.Serialize(_cachedScores);
            File.WriteAllText(_leaderboardPath, json);
        }
        catch (Exception ex)
        {
            GameLog.Error("LocalPlatform", $"Failed saving local leaderboard: {ex.Message}");
        }
    }
}
