using System;
using System.Collections.Generic;
using Godot;

namespace BabyMonkey;

public readonly struct ReplayInputFrame
{
    public readonly ulong Frame;
    public readonly byte Actions;

    public const byte ActionPigJump = 1 << 0;
    public const byte ActionMonkeyJump = 1 << 1;

    public ReplayInputFrame(ulong frame, byte actions)
    {
        Frame = frame;
        Actions = actions;
    }

    public bool HasPigJump => (Actions & ActionPigJump) != 0;
    public bool HasMonkeyJump => (Actions & ActionMonkeyJump) != 0;
}

public sealed class ReplaySession
{
    public ulong Seed { get; set; }
    public SeasonType Season { get; set; }
    public int FinalScore { get; set; }
    public float FinalDistance { get; set; }
    public List<ReplayInputFrame> Frames { get; } = new List<ReplayInputFrame>(512);

    public void Reset()
    {
        Seed = 0;
        Season = SeasonType.Default;
        FinalScore = 0;
        FinalDistance = 0.0f;
        Frames.Clear();
    }
}

public sealed class ReplayRecorder
{
    private readonly ReplaySession _session = new ReplaySession();
    private byte _lastActions;

    public ReplaySession CurrentSession => _session;
    public bool IsRecording { get; private set; }

    public void Start(ulong seed, SeasonType season)
    {
        _session.Reset();
        _session.Seed = seed;
        _session.Season = season;
        _lastActions = 0;
        IsRecording = true;
    }

    public void RecordFrame(ulong frameIndex, bool pigJump, bool monkeyJump)
    {
        if (!IsRecording)
        {
            return;
        }

        byte actions = 0;
        if (pigJump) actions |= ReplayInputFrame.ActionPigJump;
        if (monkeyJump) actions |= ReplayInputFrame.ActionMonkeyJump;

        if (actions != _lastActions || _session.Frames.Count == 0)
        {
            _session.Frames.Add(new ReplayInputFrame(frameIndex, actions));
            _lastActions = actions;
        }
    }

    public void Finish(int score, float distance)
    {
        _session.FinalScore = score;
        _session.FinalDistance = distance;
        IsRecording = false;
    }
}

public sealed class ReplayPlayback
{
    private ReplaySession _session;
    private int _framePointer;

    public bool IsPlaying => _session != null && _framePointer < _session.Frames.Count;

    public void Load(ReplaySession session)
    {
        _session = session;
        _framePointer = 0;
    }

    public void Sample(ulong currentFrame, out bool pigJump, out bool monkeyJump)
    {
        pigJump = false;
        monkeyJump = false;

        if (_session == null || _session.Frames.Count == 0)
        {
            return;
        }

        while (_framePointer + 1 < _session.Frames.Count && _session.Frames[_framePointer + 1].Frame <= currentFrame)
        {
            _framePointer++;
        }

        ReplayInputFrame active = _session.Frames[_framePointer];
        pigJump = active.HasPigJump;
        monkeyJump = active.HasMonkeyJump;
    }

    public void Stop()
    {
        _session = null;
        _framePointer = 0;
    }
}
