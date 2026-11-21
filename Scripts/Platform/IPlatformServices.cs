using System;
using System.Collections.Generic;

namespace BabyMonkey;

public readonly struct LeaderboardEntry
{
    public readonly string PlayerName;
    public readonly long Score;
    public readonly int Rank;

    public LeaderboardEntry(string playerName, long score, int rank)
    {
        PlayerName = playerName;
        Score = score;
        Rank = rank;
    }
}

public interface IPlatformServices
{
    bool IsAuthenticated { get; }
    string PlayerId { get; }
    string PlayerDisplayName { get; }

    void Authenticate(Action<bool> onComplete);
    void SubmitScore(string leaderboardId, long score, Action<bool> onComplete = null);
    void LoadScores(string leaderboardId, Action<List<LeaderboardEntry>> onComplete);
    void SaveCloudData(string key, byte[] data, Action<bool> onComplete = null);
    void LoadCloudData(string key, Action<byte[]> onComplete);
}
