using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;

namespace BabyMonkey;

public sealed class InputBindingConfig
{
    private static readonly string DefaultConfigPath = "user://config.json";

    public Key PrimaryJumpKey { get; set; } = Key.Space;
    public List<Key> AlternateJumpKeys { get; } = new List<Key> { Key.Up, Key.W };

    public string GetPrimaryJumpKeyName()
    {
        return FormatKeyName(PrimaryJumpKey);
    }

    public static string FormatKeyName(Key key)
    {
        return key switch
        {
            Key.Space => "SPACE",
            Key.Up => "UP ARROW",
            Key.Down => "DOWN ARROW",
            Key.Left => "LEFT ARROW",
            Key.Right => "RIGHT ARROW",
            Key.Enter => "ENTER",
            Key.KpEnter => "NUMPAD ENTER",
            _ => key.ToString().ToUpperInvariant()
        };
    }

    public bool IsJumpKey(Key key)
    {
        if (key == PrimaryJumpKey)
        {
            return true;
        }

        for (int i = 0; i < AlternateJumpKeys.Count; i++)
        {
            if (AlternateJumpKeys[i] == key)
            {
                return true;
            }
        }

        return false;
    }

    public void SetPrimaryJumpKey(Key key)
    {
        PrimaryJumpKey = key;
        for (int i = AlternateJumpKeys.Count - 1; i >= 0; i--)
        {
            if (AlternateJumpKeys[i] == key)
            {
                AlternateJumpKeys.RemoveAt(i);
            }
        }
    }

    public void ResetToDefaults()
    {
        PrimaryJumpKey = Key.Space;
        AlternateJumpKeys.Clear();
        AlternateJumpKeys.Add(Key.Up);
        AlternateJumpKeys.Add(Key.W);
    }

    public void Load()
    {
        string targetPath = ProjectSettings.GlobalizePath(DefaultConfigPath);
        if (!File.Exists(targetPath))
        {
            return;
        }

        try
        {
            string json = File.ReadAllText(targetPath);
            using JsonDocument doc = JsonDocument.Parse(json);
            JsonElement root = doc.RootElement;

            if (root.TryGetProperty("primary_jump_key", out JsonElement primaryElement))
            {
                if (Enum.TryParse(primaryElement.GetString(), true, out Key parsedPrimary))
                {
                    PrimaryJumpKey = parsedPrimary;
                }
            }

            if (root.TryGetProperty("alternate_jump_keys", out JsonElement altElement) && altElement.ValueKind == JsonValueKind.Array)
            {
                AlternateJumpKeys.Clear();
                foreach (JsonElement item in altElement.EnumerateArray())
                {
                    if (Enum.TryParse(item.GetString(), true, out Key parsedAlt))
                    {
                        if (parsedAlt != PrimaryJumpKey && !AlternateJumpKeys.Contains(parsedAlt))
                        {
                            AlternateJumpKeys.Add(parsedAlt);
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            GameLog.Warn("InputBindingConfig", $"Failed loading input configuration: {ex.Message}");
        }
    }

    public void Save()
    {
        string targetPath = ProjectSettings.GlobalizePath(DefaultConfigPath);
        string tempPath = targetPath + ".tmp";

        try
        {
            List<string> altStrings = new List<string>(AlternateJumpKeys.Count);
            for (int i = 0; i < AlternateJumpKeys.Count; i++)
            {
                altStrings.Add(AlternateJumpKeys[i].ToString());
            }

            var payload = new
            {
                primary_jump_key = PrimaryJumpKey.ToString(),
                alternate_jump_keys = altStrings
            };

            string json = JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
            string directory = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(tempPath, json);
            File.Move(tempPath, targetPath, true);
            GameLog.Info("InputBindingConfig", $"Saved input configuration with primary jump: {PrimaryJumpKey}");
        }
        catch (Exception ex)
        {
            GameLog.Error("InputBindingConfig", $"Failed saving input configuration: {ex.Message}");
            if (File.Exists(tempPath))
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch
                {
                }
            }
        }
    }
}
