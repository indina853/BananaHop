using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Godot;

namespace BabyMonkey;

public readonly struct SpatialProfile
{
    public readonly float AttenuationDb;
    public readonly float ReferenceDistance;
    public readonly float MaximumDistance;

    public SpatialProfile(float attenuationDb, float referenceDistance, float maximumDistance)
    {
        AttenuationDb = attenuationDb;
        ReferenceDistance = referenceDistance;
        MaximumDistance = maximumDistance;
    }

    public bool IsPositional => MaximumDistance > 0.0f;
}

public readonly struct RemasterResult
{
    public readonly bool Success;
    public readonly string SourcePath;
    public readonly string OutputPath;
    public readonly float MeasuredDbfs;
    public readonly SpatialProfile Profile;

    public RemasterResult(bool success, string sourcePath, string outputPath, float measuredDbfs, SpatialProfile profile)
    {
        Success = success;
        SourcePath = sourcePath;
        OutputPath = outputPath;
        MeasuredDbfs = measuredDbfs;
        Profile = profile;
    }
}

public static class AudioRemaster
{
    public const int TargetSampleRate = 48000;
    public const int TargetBitDepth = 24;
    public const float LoudnessTarget = -16.0f;
    public const float TruePeakCeiling = -1.5f;
    public const string RemasteredFolder = "res://assets/audio_hq";

    public const float AmbientFalloffDb = -3.0f;
    public const float AmbientReference = 1200.0f;
    public const float AmbientMax = 4800.0f;

    public const float ImpactFalloffDb = -6.0f;
    public const float ImpactReference = 260.0f;
    public const float ImpactMax = 1600.0f;

    public const float CollectibleReference = 320.0f;
    public const float CollectibleMax = 1400.0f;

    public static string RemasteredPath(string name)
    {
        return RemasteredFolder + "/" + name + ".flac";
    }

    public static string ResolveStream(string name)
    {
        string remastered = RemasteredPath(name);
        if (!string.IsNullOrEmpty(name) && ResourceLoader.Exists(remastered))
        {
            return remastered;
        }
        return name;
    }

    public static SpatialProfile ProfileFor(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return new SpatialProfile(0.0f, 0.0f, 0.0f);
        }

        string lower = name.ToLowerInvariant();
        if (lower.Contains("intro") || lower.Contains("outro") || lower.Contains("loopable") || lower.Contains("ambient") || lower.Contains("music"))
        {
            return new SpatialProfile(AmbientFalloffDb, AmbientReference, AmbientMax);
        }
        if (lower.Contains("ui") || lower.Contains("click") || lower.Contains("coins_") || lower.Contains("purchase"))
        {
            return new SpatialProfile(0.0f, 0.0f, 0.0f);
        }
        if (lower.Contains("pepper") || lower.Contains("gem") || lower.Contains("coin"))
        {
            return new SpatialProfile(ImpactFalloffDb, CollectibleReference, CollectibleMax);
        }
        return new SpatialProfile(ImpactFalloffDb, ImpactReference, ImpactMax);
    }

    public static bool Remaster(string name, string sourcePath)
    {
        return Remaster(name, sourcePath, out RemasterResult _);
    }

    public static bool Remaster(string name, string sourcePath, out RemasterResult result)
    {
        result = default;
        string globalSource = ProjectSettings.GlobalizePath(sourcePath);
        if (!File.Exists(globalSource))
        {
            return false;
        }

        string output = ProjectSettings.GlobalizePath(RemasteredPath(name));
        string dir = Path.GetDirectoryName(output);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        float measured = MeasureDbfs(globalSource);
        string filter = string.Format(
            CultureInfo.InvariantCulture,
            "loudnorm=I={0}:TP={1}:LRA=11,aresample={2}",
            LoudnessTarget,
            TruePeakCeiling,
            TargetSampleRate);

        string[] args =
        {
            "-y",
            "-hide_banner",
            "-loglevel", "error",
            "-i", globalSource,
            "-af", filter,
            "-ar", TargetSampleRate.ToString(CultureInfo.InvariantCulture),
            "-ac", "2",
            "-sample_fmt", "s32",
            "-c:a", "flac",
            output
        };

        bool ok = RunFfmpeg(args);
        result = new RemasterResult(ok, sourcePath, RemasteredPath(name), measured, ProfileFor(name));
        return ok;
    }

    private static float MeasureDbfs(string globalSource)
    {
        string[] args =
        {
            "-hide_banner",
            "-loglevel", "error",
            "-i", globalSource,
            "-f", "f32le",
            "-ac", "1",
            "-ar", "48000",
            "-"
        };

        byte[] raw = RunFfmpegCapture(args);
        if (raw == null || raw.Length < 4)
        {
            return 0.0f;
        }

        double sum = 0.0;
        int count = raw.Length / 4;
        for (int i = 0; i < count; i++)
        {
            float sample = BitConverter.ToSingle(raw, i * 4);
            sum += sample * sample;
        }

        double rms = Math.Sqrt(sum / Math.Max(1, count));
        if (rms <= 1e-7)
        {
            return -120.0f;
        }
        return (float)(20.0 * Math.Log10(rms));
    }

    private static bool RunFfmpeg(string[] args)
    {
        byte[] output = RunFfmpegCapture(args);
        return output != null;
    }

    private static byte[] RunFfmpegCapture(string[] args)
    {
        try
        {
            ProcessStartInfo info = new ProcessStartInfo
            {
                FileName = "ffmpeg",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            foreach (string arg in args)
            {
                info.ArgumentList.Add(arg);
            }

            using Process process = Process.Start(info);
            if (process == null)
            {
                return null;
            }

            using MemoryStream buffer = new MemoryStream();
            process.StandardOutput.BaseStream.CopyTo(buffer);
            process.StandardError.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0)
            {
                return null;
            }
            return buffer.ToArray();
        }
        catch
        {
            return null;
        }
    }
}