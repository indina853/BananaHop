using System;
using System.Collections.Generic;
using Godot;

namespace BabyMonkey;

public enum LogLevel
{
    Debug,
    Info,
    Warning,
    Error,
    SecurityAudit
}

public readonly struct LogEntry
{
    public readonly DateTime Timestamp;
    public readonly LogLevel Level;
    public readonly string Channel;
    public readonly string Message;

    public LogEntry(LogLevel level, string channel, string message)
    {
        Timestamp = DateTime.UtcNow;
        Level = level;
        Channel = channel;
        Message = message;
    }

    public override string ToString()
    {
        return $"[{Timestamp:HH:mm:ss.fff}] [{Level}] [{Channel}] {Message}";
    }
}

public static class GameLog
{
    private const int BufferCapacity = 256;
    private static readonly LogEntry[] RingBuffer = new LogEntry[BufferCapacity];
    private static int _head = 0;
    private static int _count = 0;
    private static readonly object SyncLock = new object();

    public static LogLevel MinimumLevel { get; set; } = LogLevel.Debug;

    public static void Log(LogLevel level, string channel, string message)
    {
        if (level < MinimumLevel)
        {
            return;
        }

        LogEntry entry = new LogEntry(level, channel, message);
        lock (SyncLock)
        {
            RingBuffer[_head] = entry;
            _head = (_head + 1) % BufferCapacity;
            if (_count < BufferCapacity)
            {
                _count++;
            }
        }

        string formatted = entry.ToString();
        if (level == LogLevel.Error || level == LogLevel.SecurityAudit)
        {
            GD.PrintErr(formatted);
        }
        else
        {
            GD.Print(formatted);
        }
    }

    public static void Debug(string channel, string message) => Log(LogLevel.Debug, channel, message);
    public static void Info(string channel, string message) => Log(LogLevel.Info, channel, message);
    public static void Warn(string channel, string message) => Log(LogLevel.Warning, channel, message);
    public static void Error(string channel, string message) => Log(LogLevel.Error, channel, message);
    public static void Audit(string channel, string message) => Log(LogLevel.SecurityAudit, channel, message);

    public static List<LogEntry> GetRecentEntries(int maxCount)
    {
        lock (SyncLock)
        {
            int returnCount = Math.Min(maxCount, _count);
            List<LogEntry> result = new List<LogEntry>(returnCount);
            int start = (_head - returnCount + BufferCapacity) % BufferCapacity;
            for (int i = 0; i < returnCount; i++)
            {
                int idx = (start + i) % BufferCapacity;
                result.Add(RingBuffer[idx]);
            }
            return result;
        }
    }
}
