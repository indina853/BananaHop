using System;
using System.Collections.Generic;
using Godot;

namespace BabyMonkey;

public enum MissionType
{
    Distance,
    CollectBananas,
    ReachMultiplier,
    JumpObstacles,
    SurviveWithoutPowerup
}

public sealed class Mission
{
    public string Id { get; }
    public string Description { get; }
    public MissionType Type { get; }
    public int TargetValue { get; }
    public int CurrentProgress { get; set; }
    public int CoinReward { get; }
    public bool IsCompleted => CurrentProgress >= TargetValue;

    public Mission(string id, string description, MissionType type, int targetValue, int coinReward)
    {
        Id = id;
        Description = description;
        Type = type;
        TargetValue = targetValue;
        CoinReward = coinReward;
    }
}

public sealed class MissionManager
{
    private readonly List<Mission> _activeMissions = new List<Mission>(3);
    private int _completedMissionsCount;

    public IReadOnlyList<Mission> ActiveMissions => _activeMissions;
    public int CompletedCount => _completedMissionsCount;

    public event Action<Mission> MissionCompleted;

    public MissionManager()
    {
        InitializeDefaultMissions();
    }

    private void InitializeDefaultMissions()
    {
        _activeMissions.Clear();
        _activeMissions.Add(new Mission("dist_500", "Run 500 meters", MissionType.Distance, 500, 50));
        _activeMissions.Add(new Mission("banana_25", "Collect 25 bananas", MissionType.CollectBananas, 25, 75));
        _activeMissions.Add(new Mission("combo_x2", "Reach 2.0x combo multiplier", MissionType.ReachMultiplier, 2, 100));
    }

    public void ReportProgress(MissionType type, int amount)
    {
        for (int i = 0; i < _activeMissions.Count; i++)
        {
            Mission m = _activeMissions[i];
            if (m.Type != type || m.IsCompleted)
            {
                continue;
            }

            if (type == MissionType.ReachMultiplier || type == MissionType.Distance)
            {
                m.CurrentProgress = Math.Max(m.CurrentProgress, amount);
            }
            else
            {
                m.CurrentProgress += amount;
            }

            if (m.IsCompleted)
            {
                _completedMissionsCount++;
                MissionCompleted?.Invoke(m);
                ReplaceCompletedMission(i);
            }
        }
    }

    private void ReplaceCompletedMission(int index)
    {
        int tier = _completedMissionsCount + 1;
        Mission next = (_activeMissions[index].Type) switch
        {
            MissionType.Distance => new Mission($"dist_{tier * 500}", $"Run {tier * 500} meters", MissionType.Distance, tier * 500, 50 * tier),
            MissionType.CollectBananas => new Mission($"banana_{tier * 25}", $"Collect {tier * 25} bananas", MissionType.CollectBananas, tier * 25, 60 * tier),
            MissionType.ReachMultiplier => new Mission($"combo_x{Math.Min(5, tier + 1)}", $"Reach {Math.Min(5, tier + 1)}.0x combo", MissionType.ReachMultiplier, Math.Min(5, tier + 1), 80 * tier),
            _ => new Mission($"jump_{tier * 10}", $"Jump over {tier * 10} obstacles", MissionType.JumpObstacles, tier * 10, 50 * tier)
        };
        _activeMissions[index] = next;
    }
}
