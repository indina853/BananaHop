using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Godot;

namespace BabyMonkey;

public sealed class ParserAuditResult
{
    public int PlistCount { get; set; }
    public int PlistSuccess { get; set; }
    public int KssCount { get; set; }
    public int KssSuccess { get; set; }
    public int KfabCount { get; set; }
    public int KfabSuccess { get; set; }
    public int KataCount { get; set; }
    public int KataSuccess { get; set; }
    public int KsceneCount { get; set; }
    public int KsceneSuccess { get; set; }
    public int ParticleCount { get; set; }
    public int ParticleSuccess { get; set; }
    public int FontCount { get; set; }
    public int FontSuccess { get; set; }
    public int AudioCount { get; set; }
    public int AudioSuccess { get; set; }
    public List<string> Failures { get; } = new List<string>();

    public bool HasFailures => Failures.Count > 0;
}

public static class ParserAuditor
{
    public static ParserAuditResult RunAudit(string assetsDir, string reportOutputPath)
    {
        string globalAssets = ProjectSettings.GlobalizePath(assetsDir);
        string globalReport = ProjectSettings.GlobalizePath(reportOutputPath);

        ParserAuditResult res = new ParserAuditResult();
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("PARSER AUDIT AND ASSET COVERAGE REPORT");
        sb.AppendLine($"Execution Date: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
        sb.AppendLine($"Assets Directory: {globalAssets}");
        sb.AppendLine(new string('-', 60));

        if (!Directory.Exists(globalAssets))
        {
            res.Failures.Add($"Assets directory not found: {globalAssets}");
            sb.AppendLine($"CRITICAL ERROR: Directory {globalAssets} does not exist.");
            WriteReport(globalReport, sb.ToString());
            return res;
        }

        AuditPlists(globalAssets, res, sb);
        AuditSpriteSheets(globalAssets, res, sb);
        AuditKfabs(globalAssets, res, sb);
        AuditScenes(globalAssets, res, sb);
        AuditAnimations(globalAssets, res, sb);
        AuditParticles(globalAssets, res, sb);
        AuditFonts(globalAssets, res, sb);
        AuditAudio(globalAssets, res, sb);

        sb.AppendLine(new string('-', 60));
        sb.AppendLine("CONSOLIDATED SUMMARY");
        sb.AppendLine($"Plist:       {res.PlistSuccess} / {res.PlistCount} OK");
        sb.AppendLine($"SpriteSheet: {res.KssSuccess} / {res.KssCount} OK");
        sb.AppendLine($"Kfab/Prefab: {res.KfabSuccess} / {res.KfabCount} OK");
        sb.AppendLine($"Kscene:      {res.KsceneSuccess} / {res.KsceneCount} OK");
        sb.AppendLine($"Kata:        {res.KataSuccess} / {res.KataCount} OK");
        sb.AppendLine($"Particles:   {res.ParticleSuccess} / {res.ParticleCount} OK");
        sb.AppendLine($"Fonts:       {res.FontSuccess} / {res.FontCount} OK");
        sb.AppendLine($"Audio:       {res.AudioSuccess} / {res.AudioCount} OK");
        sb.AppendLine($"Total Failures: {res.Failures.Count}");
        sb.AppendLine($"Overall Status: {(res.HasFailures ? "FAILED" : "PASSED 100%")}");

        WriteReport(globalReport, sb.ToString());
        return res;
    }

    private static void AuditPlists(string baseDir, ParserAuditResult res, StringBuilder sb)
    {
        string[] files = Directory.GetFiles(baseDir, "*.plist", SearchOption.AllDirectories);
        foreach (string file in files)
        {
            if (file.EndsWith("~")) continue;
            res.PlistCount++;
            try
            {
                object parsed = PlistParser.Parse(file);
                if (parsed != null)
                {
                    res.PlistSuccess++;
                }
                else
                {
                    res.Failures.Add($"Null plist result: {file}");
                    sb.AppendLine($"[FAILURE] Null plist: {file}");
                }
            }
            catch (Exception ex)
            {
                res.Failures.Add($"Plist exception: {file} -> {ex.Message}");
                sb.AppendLine($"[ERROR] Plist exception: {file} -> {ex.Message}");
            }
        }
    }

    private static void AuditSpriteSheets(string baseDir, ParserAuditResult res, StringBuilder sb)
    {
        string[] files = Directory.GetFiles(baseDir, "*.kss", SearchOption.AllDirectories);
        foreach (string file in files)
        {
            if (file.EndsWith("~")) continue;
            res.KssCount++;
            try
            {
                string png = Path.ChangeExtension(file, ".png");
                SpriteSheet sheet = new SpriteSheet(file, png);
                if (sheet.FrameCount > 0)
                {
                    res.KssSuccess++;
                }
                else
                {
                    res.Failures.Add($"Kss frame count zero: {file}");
                    sb.AppendLine($"[FAILURE] Kss without frames: {file}");
                }
            }
            catch (Exception ex)
            {
                res.Failures.Add($"Kss exception: {file} -> {ex.Message}");
                sb.AppendLine($"[ERROR] Kss exception: {file} -> {ex.Message}");
            }
        }
    }

    private static void AuditKfabs(string baseDir, ParserAuditResult res, StringBuilder sb)
    {
        List<string> files = new List<string>(Directory.GetFiles(baseDir, "*.kfab", SearchOption.AllDirectories));
        files.AddRange(Directory.GetFiles(baseDir, "*.prefab", SearchOption.AllDirectories));

        foreach (string file in files)
        {
            if (file.EndsWith("~")) continue;
            res.KfabCount++;
            try
            {
                KFabNode node = KFabParser.Parse(file);
                if (node != null)
                {
                    res.KfabSuccess++;
                }
                else
                {
                    res.Failures.Add($"Kfab null result: {file}");
                    sb.AppendLine($"[FAILURE] Kfab null: {file}");
                }
            }
            catch (Exception ex)
            {
                res.Failures.Add($"Kfab exception: {file} -> {ex.Message}");
                sb.AppendLine($"[ERROR] Kfab exception: {file} -> {ex.Message}");
            }
        }
    }

    private static void AuditScenes(string baseDir, ParserAuditResult res, StringBuilder sb)
    {
        string[] files = Directory.GetFiles(baseDir, "*.kscene", SearchOption.AllDirectories);
        foreach (string file in files)
        {
            if (file.EndsWith("~")) continue;
            res.KsceneCount++;
            try
            {
                KSceneData scene = KSceneParser.Parse(file);
                if (scene != null && scene.RootNode != null)
                {
                    res.KsceneSuccess++;
                }
                else
                {
                    res.Failures.Add($"Kscene null result: {file}");
                    sb.AppendLine($"[FAILURE] Kscene null: {file}");
                }
            }
            catch (Exception ex)
            {
                res.Failures.Add($"Kscene exception: {file} -> {ex.Message}");
                sb.AppendLine($"[ERROR] Kscene exception: {file} -> {ex.Message}");
            }
        }
    }

    private static void AuditAnimations(string baseDir, ParserAuditResult res, StringBuilder sb)
    {
        string[] files = Directory.GetFiles(baseDir, "*.kata", SearchOption.AllDirectories);
        foreach (string file in files)
        {
            if (file.EndsWith("~")) continue;
            res.KataCount++;
            try
            {
                KAnimationData anim = KAnimationParser.Parse(file);
                if (anim != null)
                {
                    res.KataSuccess++;
                }
                else
                {
                    res.Failures.Add($"Kata null result: {file}");
                    sb.AppendLine($"[FAILURE] Kata null: {file}");
                }
            }
            catch (Exception ex)
            {
                res.Failures.Add($"Kata exception: {file} -> {ex.Message}");
                sb.AppendLine($"[ERROR] Kata exception: {file} -> {ex.Message}");
            }
        }
    }

    private static void AuditParticles(string baseDir, ParserAuditResult res, StringBuilder sb)
    {
        List<string> files = new List<string>(Directory.GetFiles(baseDir, "*.kparticle", SearchOption.AllDirectories));
        files.AddRange(Directory.GetFiles(baseDir, "*.pex", SearchOption.AllDirectories));
        string[] plists = Directory.GetFiles(baseDir, "*.plist", SearchOption.AllDirectories);
        foreach (string pl in plists)
        {
            if (pl.EndsWith("~")) continue;
            if (pl.Contains("particle", StringComparison.OrdinalIgnoreCase))
            {
                files.Add(pl);
            }
        }

        foreach (string file in files)
        {
            if (file.EndsWith("~")) continue;
            res.ParticleCount++;
            try
            {
                KParticleConfig cfg = KParticleParser.Parse(file);
                if (cfg != null)
                {
                    res.ParticleSuccess++;
                }
                else
                {
                    res.Failures.Add($"Particle null result: {file}");
                    sb.AppendLine($"[FAILURE] Particle null: {file}");
                }
            }
            catch (Exception ex)
            {
                res.Failures.Add($"Particle exception: {file} -> {ex.Message}");
                sb.AppendLine($"[ERROR] Particle exception: {file} -> {ex.Message}");
            }
        }
    }

    private static void AuditFonts(string baseDir, ParserAuditResult res, StringBuilder sb)
    {
        string[] files = Directory.GetFiles(baseDir, "*.fnt", SearchOption.AllDirectories);
        foreach (string file in files)
        {
            res.FontCount++;
            if (File.Exists(file) && new FileInfo(file).Length > 0)
            {
                res.FontSuccess++;
            }
            else
            {
                res.Failures.Add($"Font empty or missing: {file}");
                sb.AppendLine($"[FAILURE] Invalid font: {file}");
            }
        }
    }

    private static void AuditAudio(string baseDir, ParserAuditResult res, StringBuilder sb)
    {
        string[] wavFiles = Directory.GetFiles(baseDir, "*.wav", SearchOption.AllDirectories);
        string[] mp3Files = Directory.GetFiles(baseDir, "*.mp3", SearchOption.AllDirectories);

        List<string> allAudio = new List<string>(wavFiles);
        allAudio.AddRange(mp3Files);

        foreach (string file in allAudio)
        {
            res.AudioCount++;
            if (File.Exists(file) && new FileInfo(file).Length > 0)
            {
                res.AudioSuccess++;
            }
            else
            {
                res.Failures.Add($"Invalid audio: {file}");
                sb.AppendLine($"[FAILURE] Invalid audio: {file}");
            }
        }
    }

    private static void WriteReport(string path, string content)
    {
        try
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            File.WriteAllText(path, content, Encoding.UTF8);
        }
        catch
        {
        }
    }
}
