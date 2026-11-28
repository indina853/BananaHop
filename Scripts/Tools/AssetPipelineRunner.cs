using System;
using System.IO;
using Godot;

namespace BabyMonkey;

public static class AssetPipelineRunner
{
    public static int ModernizeTextures(string directoryResPath = "res://assets", bool overwrite = false)
    {
        string globalDir = ProjectSettings.GlobalizePath(directoryResPath);
        if (!Directory.Exists(globalDir))
        {
            return 0;
        }

        string[] pngFiles = Directory.GetFiles(globalDir, "*.png", SearchOption.AllDirectories);
        int processed = 0;

        foreach (string file in pngFiles)
        {
            string fileName = Path.GetFileName(file);
            if (fileName.EndsWith(TextureUpscaler.HighQualitySuffix + ".png", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string rel = Path.GetRelativePath(globalDir, file).Replace('\\', '/');
            string resPath = directoryResPath.TrimEnd('/') + "/" + rel;
            string targetHq = TextureUpscaler.HighQualityPath(resPath);
            string globalTarget = ProjectSettings.GlobalizePath(targetHq);

            if (!overwrite && File.Exists(globalTarget))
            {
                continue;
            }

            if (TextureUpscaler.Remaster(resPath, TextureUpscaler.DefaultScale))
            {
                processed++;
            }
        }

        return processed;
    }

    public static int ModernizeAudio(string directoryResPath = "res://assets", bool overwrite = false)
    {
        string globalDir = ProjectSettings.GlobalizePath(directoryResPath);
        if (!Directory.Exists(globalDir))
        {
            return 0;
        }

        string[] files = Directory.GetFiles(globalDir, "*.*", SearchOption.AllDirectories);
        int processed = 0;

        foreach (string file in files)
        {
            string ext = Path.GetExtension(file).ToLowerInvariant();
            if (ext != ".wav" && ext != ".mp3")
            {
                continue;
            }

            string nameNoExt = Path.GetFileNameWithoutExtension(file);
            string targetPath = ProjectSettings.GlobalizePath(AudioRemaster.RemasteredPath(nameNoExt));

            if (!overwrite && File.Exists(targetPath))
            {
                continue;
            }

            string rel = Path.GetRelativePath(ProjectSettings.GlobalizePath("res://"), file).Replace('\\', '/');
            string resPath = "res://" + rel;

            if (AudioRemaster.Remaster(nameNoExt, resPath))
            {
                processed++;
            }
        }

        return processed;
    }

    public static void RunAll(bool overwrite = false)
    {
        ModernizeTextures("res://assets", overwrite);
        ModernizeAudio("res://assets", overwrite);
    }
}
