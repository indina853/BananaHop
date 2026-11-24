using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;

namespace BabyMonkey;

public enum RemapAction
{
    Jump,
    MonkeyJump,
    PigJump,
    Pause
}

public sealed class InputBindingConfig
{
    private static readonly string DefaultConfigPath = "user://config.json";

    public Key PrimaryJumpKey { get; set; } = Key.Space;
    public Key MonkeyJumpKey { get; set; } = Key.A;
    public Key PigJumpKey { get; set; } = Key.D;
    public Key PauseKey { get; set; } = Key.Escape;

    public JoyButton JumpJoyButton { get; set; } = JoyButton.A;
    public JoyButton MonkeyJoyButton { get; set; } = JoyButton.X;
    public JoyButton PigJoyButton { get; set; } = JoyButton.B;
    public JoyButton PauseJoyButton { get; set; } = JoyButton.Start;

    public List<Key> AlternateJumpKeys { get; } = new List<Key> { Key.Up, Key.W };

    public string GetActionName(RemapAction action)
    {
        return action switch
        {
            RemapAction.Jump => "JUMP",
            RemapAction.MonkeyJump => "MONKEY JUMP",
            RemapAction.PigJump => "PIG JUMP",
            RemapAction.Pause => "PAUSE",
            _ => action.ToString()
        };
    }

    public Key GetKeyForAction(RemapAction action)
    {
        return action switch
        {
            RemapAction.Jump => PrimaryJumpKey,
            RemapAction.MonkeyJump => MonkeyJumpKey,
            RemapAction.PigJump => PigJumpKey,
            RemapAction.Pause => PauseKey,
            _ => Key.None
        };
    }

    public void SetKeyForAction(RemapAction action, Key key)
    {
        switch (action)
        {
            case RemapAction.Jump:
                SetPrimaryJumpKey(key);
                break;
            case RemapAction.MonkeyJump:
                MonkeyJumpKey = key;
                break;
            case RemapAction.PigJump:
                PigJumpKey = key;
                break;
            case RemapAction.Pause:
                PauseKey = key;
                break;
        }
    }

    public JoyButton GetJoyButtonForAction(RemapAction action)
    {
        return action switch
        {
            RemapAction.Jump => JumpJoyButton,
            RemapAction.MonkeyJump => MonkeyJoyButton,
            RemapAction.PigJump => PigJoyButton,
            RemapAction.Pause => PauseJoyButton,
            _ => JoyButton.Invalid
        };
    }

    public void SetJoyButtonForAction(RemapAction action, JoyButton button)
    {
        switch (action)
        {
            case RemapAction.Jump:
                JumpJoyButton = button;
                break;
            case RemapAction.MonkeyJump:
                MonkeyJoyButton = button;
                break;
            case RemapAction.PigJump:
                PigJoyButton = button;
                break;
            case RemapAction.Pause:
                PauseJoyButton = button;
                break;
        }
    }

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
            Key.Escape => "ESC",
            _ => key.ToString().ToUpperInvariant()
        };
    }

    public static string FormatJoyButtonName(JoyButton button)
    {
        return button switch
        {
            JoyButton.A => "A / CROSS",
            JoyButton.B => "B / CIRCLE",
            JoyButton.X => "X / SQUARE",
            JoyButton.Y => "Y / TRIANGLE",
            JoyButton.LeftShoulder => "LB / L1",
            JoyButton.RightShoulder => "RB / R1",
            JoyButton.Start => "START / OPTIONS",
            JoyButton.Back => "BACK / SELECT",
            JoyButton.DpadUp => "DPAD UP",
            JoyButton.DpadDown => "DPAD DOWN",
            JoyButton.DpadLeft => "DPAD LEFT",
            JoyButton.DpadRight => "DPAD RIGHT",
            _ => button.ToString().ToUpperInvariant()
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

    public bool IsMonkeyJumpKey(Key key)
    {
        if (key == PrimaryJumpKey)
        {
            return false;
        }
        return key == MonkeyJumpKey || key == Key.Left;
    }

    public bool IsPigJumpKey(Key key)
    {
        if (key == PrimaryJumpKey)
        {
            return false;
        }
        return key == PigJumpKey || key == Key.Right || key == Key.Down;
    }

    public bool IsPauseKey(Key key)
    {
        return key == PauseKey || key == Key.P;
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
        MonkeyJumpKey = Key.A;
        PigJumpKey = Key.D;
        PauseKey = Key.Escape;

        JumpJoyButton = JoyButton.A;
        MonkeyJoyButton = JoyButton.X;
        PigJoyButton = JoyButton.B;
        PauseJoyButton = JoyButton.Start;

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

            if (root.TryGetProperty("monkey_jump_key", out JsonElement monkeyElement))
            {
                if (Enum.TryParse(monkeyElement.GetString(), true, out Key parsedMonkey))
                {
                    MonkeyJumpKey = parsedMonkey;
                }
            }

            if (root.TryGetProperty("pig_jump_key", out JsonElement pigElement))
            {
                if (Enum.TryParse(pigElement.GetString(), true, out Key parsedPig))
                {
                    PigJumpKey = parsedPig;
                }
            }

            if (root.TryGetProperty("pause_key", out JsonElement pauseElement))
            {
                if (Enum.TryParse(pauseElement.GetString(), true, out Key parsedPause))
                {
                    PauseKey = parsedPause;
                }
            }

            if (root.TryGetProperty("jump_joy_button", out JsonElement jumpJoyElement))
            {
                if (Enum.TryParse(jumpJoyElement.GetString(), true, out JoyButton parsedJumpJoy))
                {
                    JumpJoyButton = parsedJumpJoy;
                }
            }

            if (root.TryGetProperty("monkey_joy_button", out JsonElement monkeyJoyElement))
            {
                if (Enum.TryParse(monkeyJoyElement.GetString(), true, out JoyButton parsedMonkeyJoy))
                {
                    MonkeyJoyButton = parsedMonkeyJoy;
                }
            }

            if (root.TryGetProperty("pig_joy_button", out JsonElement pigJoyElement))
            {
                if (Enum.TryParse(pigJoyElement.GetString(), true, out JoyButton parsedPigJoy))
                {
                    PigJoyButton = parsedPigJoy;
                }
            }

            if (root.TryGetProperty("pause_joy_button", out JsonElement pauseJoyElement))
            {
                if (Enum.TryParse(pauseJoyElement.GetString(), true, out JoyButton parsedPauseJoy))
                {
                    PauseJoyButton = parsedPauseJoy;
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
                monkey_jump_key = MonkeyJumpKey.ToString(),
                pig_jump_key = PigJumpKey.ToString(),
                pause_key = PauseKey.ToString(),
                jump_joy_button = JumpJoyButton.ToString(),
                monkey_joy_button = MonkeyJoyButton.ToString(),
                pig_joy_button = PigJoyButton.ToString(),
                pause_joy_button = PauseJoyButton.ToString(),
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
            GameLog.Info("InputBindingConfig", $"Saved input configuration successfully");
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
