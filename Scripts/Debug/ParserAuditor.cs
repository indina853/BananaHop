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
        sb.AppendLine("AUDITORIA DE PARSERS E COBERTURA DE ASSETS");
        sb.AppendLine($"Data da Execucao: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
        sb.AppendLine($"Diretorio de Assets: {globalAssets}");
        sb.AppendLine(new string('-', 60));

        if (!Directory.Exists(globalAssets))
        {
            res.Failures.Add($"Diretorio de assets nao encontrado: {globalAssets}");
            sb.AppendLine($"ERRO CRITICO: Diretorio {globalAssets} nao existe.");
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
        sb.AppendLine("RESUMO CONSOLIDADO");
        sb.AppendLine($"Plist:      {res.PlistSuccess} / {res.PlistCount} OK");
        sb.AppendLine($"SpriteSheet:{res.KssSuccess} / {res.KssCount} OK");
        sb.AppendLine($"Kfab/Prefab:{res.KfabSuccess} / {res.KfabCount} OK");
        sb.AppendLine($"Kscene:     {res.KsceneSuccess} / {res.KsceneCount} OK");
        sb.AppendLine($"Kata:       {res.KataSuccess} / {res.KataCount} OK");
        sb.AppendLine($"Particulas: {res.ParticleSuccess} / {res.ParticleCount} OK");
        sb.AppendLine($"Fontes:     {res.FontSuccess} / {res.FontCount} OK");
        sb.AppendLine($"Audio:      {res.AudioSuccess} / {res.AudioCount} OK");
        sb.AppendLine($"Falhas Totais: {res.Failures.Count}");
        sb.AppendLine($"Status Geral: {(res.HasFailures ? "REPROVADO" : "APROVADO 100%")}");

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
                    res.Failures.Add($"Plist falhou retorno nulo: {file}");
                    sb.AppendLine($"[FALHA] Plist nulo: {file}");
                }
            }
            catch (Exception ex)
            {
                res.Failures.Add($"Plist excecao: {file} -> {ex.Message}");
                sb.AppendLine($"[ERRO] Plist excecao: {file} -> {ex.Message}");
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
                    res.Failures.Add($"Kss frames zero: {file}");
                    sb.AppendLine($"[FALHA] Kss sem frames: {file}");
                }
            }
            catch (Exception ex)
            {
                res.Failures.Add($"Kss excecao: {file} -> {ex.Message}");
                sb.AppendLine($"[ERRO] Kss excecao: {file} -> {ex.Message}");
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
                    res.Failures.Add($"Kfab nulo: {file}");
                    sb.AppendLine($"[FALHA] Kfab nulo: {file}");
                }
            }
            catch (Exception ex)
            {
                res.Failures.Add($"Kfab excecao: {file} -> {ex.Message}");
                sb.AppendLine($"[ERRO] Kfab excecao: {file} -> {ex.Message}");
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
                    res.Failures.Add($"Kscene nulo: {file}");
                    sb.AppendLine($"[FALHA] Kscene nulo: {file}");
                }
            }
            catch (Exception ex)
            {
                res.Failures.Add($"Kscene excecao: {file} -> {ex.Message}");
                sb.AppendLine($"[ERRO] Kscene excecao: {file} -> {ex.Message}");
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
                    res.Failures.Add($"Kata nulo: {file}");
                    sb.AppendLine($"[FALHA] Kata nulo: {file}");
                }
            }
            catch (Exception ex)
            {
                res.Failures.Add($"Kata excecao: {file} -> {ex.Message}");
                sb.AppendLine($"[ERRO] Kata excecao: {file} -> {ex.Message}");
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
                    res.Failures.Add($"Particula nula: {file}");
                    sb.AppendLine($"[FALHA] Particula nula: {file}");
                }
            }
            catch (Exception ex)
            {
                res.Failures.Add($"Particula excecao: {file} -> {ex.Message}");
                sb.AppendLine($"[ERRO] Particula excecao: {file} -> {ex.Message}");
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
                res.Failures.Add($"Fonte vazia ou inexistente: {file}");
                sb.AppendLine($"[FALHA] Fonte invalida: {file}");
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
                res.Failures.Add($"Audio invalido: {file}");
                sb.AppendLine($"[FALHA] Audio invalido: {file}");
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
