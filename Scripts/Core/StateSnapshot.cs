using System;

namespace BabyMonkey;

public readonly struct GameStateSnapshot
{
    public readonly ulong Tick;
    public readonly int Score;
    public readonly int Coins;
    public readonly int Streak;
    public readonly float CurrentSpeed;
    public readonly float PigAltitude;
    public readonly float PigVy;
    public readonly bool PigGrounded;
    public readonly float MonkeyAltitude;
    public readonly float MonkeyVy;
    public readonly bool MonkeyGrounded;
    public readonly bool IsInvincible;
    public readonly float InvincibleTimer;

    public GameStateSnapshot(
        ulong tick,
        int score,
        int coins,
        int streak,
        float currentSpeed,
        float pigAltitude,
        float pigVy,
        bool pigGrounded,
        float monkeyAltitude,
        float monkeyVy,
        bool monkeyGrounded,
        bool isInvincible,
        float invincibleTimer)
    {
        Tick = tick;
        Score = score;
        Coins = coins;
        Streak = streak;
        CurrentSpeed = currentSpeed;
        PigAltitude = pigAltitude;
        PigVy = pigVy;
        PigGrounded = pigGrounded;
        MonkeyAltitude = monkeyAltitude;
        MonkeyVy = monkeyVy;
        MonkeyGrounded = monkeyGrounded;
        IsInvincible = isInvincible;
        InvincibleTimer = invincibleTimer;
    }
}

public sealed class StateRollbackManager
{
    private const int BufferCapacity = 120;
    private readonly GameStateSnapshot[] _buffer = new GameStateSnapshot[BufferCapacity];
    private int _head = 0;
    private int _count = 0;

    public int Count => _count;

    public void Clear()
    {
        _head = 0;
        _count = 0;
    }

    public void Push(in GameStateSnapshot snapshot)
    {
        _buffer[_head] = snapshot;
        _head = (_head + 1) % BufferCapacity;
        if (_count < BufferCapacity)
        {
            _count++;
        }
    }

    public bool TryRollback(int framesBack, out GameStateSnapshot snapshot)
    {
        if (framesBack <= 0 || framesBack > _count)
        {
            snapshot = default;
            return false;
        }

        int targetIdx = (_head - framesBack + BufferCapacity) % BufferCapacity;
        snapshot = _buffer[targetIdx];
        _head = targetIdx;
        _count -= framesBack;
        return true;
    }
}
