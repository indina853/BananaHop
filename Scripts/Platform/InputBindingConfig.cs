using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;

namespace BabyMonkey;

public enum RemapAction
{
    MonkeyJump,
    PigJump,
    SmartJump,
    Pause,
    Store,
    Settings
}

public enum DisplayModeOption
{
    Borderless,
    Windowed
}

public enum TextureFilterOption
{
    HighQuality,
    Standard,
    Nearest
}

public sealed class InputBindingConfig
{
    private static readonly string DefaultConfigPath = "user://config.json";

    public static readonly int[] ResolutionWidths = { 1280, 1600, 1920, 2560, 3840, 1920, 2560, 3440 };
    public static readonly int[] ResolutionHeights = { 720, 900, 1080, 1440, 2160, 1200, 1080, 1440 };
    public static readonly string[] ResolutionLabels =
    {
        "1280x720 (16:9)",
        "1600x900 (16:9)",
        "1920x1080 (16:9)",
        "2560x1440 (16:9)",
        "3840x2160 (16:9)",
        "1920x1200 (16:10)",
        "2560x1080 (21:9)",
        "3440x1440 (21:9)"
    };
    public static readonly int[] FrameRateOptions = { 0, 60, 120, 144, 180, 240 };

    public Key PrimaryJumpKey { get; set; } = Key.Space;
    public Key MonkeyJumpKey { get; set; } = Key.A;
    public Key PigJumpKey { get; set; } = Key.D;
    public Key PauseKey { get; set; } = Key.Escape;
    public Key StoreKey { get; set; } = Key.S;
    public Key SettingsKey { get; set; } = Key.O;

    public JoyButton JumpJoyButton { get; set; } = JoyButton.A;
    public JoyButton MonkeyJoyButton { get; set; } = JoyButton.X;
    public JoyButton PigJoyButton { get; set; } = JoyButton.B;
    public JoyButton PauseJoyButton { get; set; } = JoyButton.Start;
    public JoyButton StoreJoyButton { get; set; } = JoyButton.Y;

    public static readonly RemapAction[] JoypadActions =
    {
        RemapAction.SmartJump,
        RemapAction.MonkeyJump,
        RemapAction.PigJump,
        RemapAction.Pause,
        RemapAction.Store
    };

    public List<Key> AlternateJumpKeys { get; } = new List<Key> { Key.Up, Key.W };

    public DisplayModeOption DisplayMode { get; set; } = DisplayModeOption.Borderless;
    public int ResolutionWidth { get; set; } = 1920;
    public int ResolutionHeight { get; set; } = 1080;
    public int FrameRateLimit { get; set; } = 0;
    public bool VSyncEnabled { get; set; } = true;
    public GraphicsTier GraphicsTier { get; set; } = GraphicsTier.High;
    public bool ParticlesEnabled { get; set; } = true;
    public bool FullParallax { get; set; } = true;
    public TextureFilterOption TextureFilter { get; set; } = TextureFilterOption.HighQuality;
    public bool ShowTelemetryOverlay { get; set; } = false;
    public bool SoundMuted { get; set; } = false;
    public bool TutorialEnabled { get; set; } = true;

    public void CycleDisplayMode(int delta)
    {
        int count = 2;
        int next = ((int)DisplayMode + delta) % count;
        if (next < 0)
        {
            next += count;
        }
        DisplayMode = (DisplayModeOption)next;
    }

    public void CycleResolution(int delta)
    {
        int idx = FindResolutionIndex();
        int count = ResolutionWidths.Length;
        int next = (idx + delta) % count;
        if (next < 0)
        {
            next += count;
        }
        ResolutionWidth = ResolutionWidths[next];
        ResolutionHeight = ResolutionHeights[next];
    }

    public void CycleFrameRateLimit(int delta)
    {
        int idx = FindFrameRateIndex();
        int count = FrameRateOptions.Length;
        int next = (idx + delta) % count;
        if (next < 0)
        {
            next += count;
        }
        FrameRateLimit = FrameRateOptions[next];
    }

    public void CycleGraphicsTier(int delta)
    {
        int count = 3;
        int next = ((int)GraphicsTier + delta) % count;
        if (next < 0)
        {
            next += count;
        }
        GraphicsTier = (GraphicsTier)next;
        if (GraphicsTier == GraphicsTier.Low)
        {
            ParticlesEnabled = false;
            FullParallax = false;
            TextureFilter = TextureFilterOption.Standard;
        }
        else if (GraphicsTier == GraphicsTier.Medium)
        {
            ParticlesEnabled = true;
            FullParallax = true;
            TextureFilter = TextureFilterOption.Standard;
        }
        else
        {
            ParticlesEnabled = true;
            FullParallax = true;
            TextureFilter = TextureFilterOption.HighQuality;
        }
    }

    public void CycleTextureFilter(int delta)
    {
        int count = 3;
        int next = ((int)TextureFilter + delta) % count;
        if (next < 0)
        {
            next += count;
        }
        TextureFilter = (TextureFilterOption)next;
    }

    public string GetDisplayModeLabel()
    {
        return DisplayMode switch
        {
            DisplayModeOption.Windowed => "Windowed",
            _ => "Borderless"
        };
    }

    public string GetResolutionLabel()
    {
        int idx = FindResolutionIndex();
        if (idx >= 0 && idx < ResolutionLabels.Length)
        {
            return ResolutionLabels[idx];
        }
        return $"{ResolutionWidth}x{ResolutionHeight}";
    }

    public string GetFrameRateLabel()
    {
        return FrameRateLimit <= 0 ? "Uncapped" : $"{FrameRateLimit} FPS";
    }

    public string GetTextureFilterLabel()
    {
        return TextureFilter switch
        {
            TextureFilterOption.HighQuality => "Bicubic + Mipmaps",
            TextureFilterOption.Standard => "Bilinear",
            _ => "Nearest (Low VRAM)"
        };
    }

    private int FindResolutionIndex()
    {
        for (int i = 0; i < ResolutionWidths.Length; i++)
        {
            if (ResolutionWidths[i] == ResolutionWidth && ResolutionHeights[i] == ResolutionHeight)
            {
                return i;
            }
        }
        return 2;
    }

    private int FindFrameRateIndex()
    {
        for (int i = 0; i < FrameRateOptions.Length; i++)
        {
            if (FrameRateOptions[i] == FrameRateLimit)
            {
                return i;
            }
        }
        return 0;
    }

    public string GetActionName(RemapAction action)
    {
        return action switch
        {
            RemapAction.MonkeyJump => "MONKEY JUMP",
            RemapAction.PigJump => "PIG JUMP",
            RemapAction.SmartJump => "SMART JUMP",
            RemapAction.Pause => "PAUSE",
            RemapAction.Store => "STORE",
            RemapAction.Settings => "SETTINGS",
            _ => action.ToString()
        };
    }

    public Key GetKeyForAction(RemapAction action)
    {
        return action switch
        {
            RemapAction.MonkeyJump => MonkeyJumpKey,
            RemapAction.PigJump => PigJumpKey,
            RemapAction.SmartJump => PrimaryJumpKey,
            RemapAction.Pause => PauseKey,
            RemapAction.Store => StoreKey,
            RemapAction.Settings => SettingsKey,
            _ => Key.None
        };
    }

    public void SetKeyForAction(RemapAction action, Key key)
    {
        switch (action)
        {
            case RemapAction.MonkeyJump:
                MonkeyJumpKey = key;
                break;
            case RemapAction.PigJump:
                PigJumpKey = key;
                break;
            case RemapAction.SmartJump:
                SetPrimaryJumpKey(key);
                break;
            case RemapAction.Pause:
                PauseKey = key;
                break;
            case RemapAction.Store:
                StoreKey = key;
                break;
            case RemapAction.Settings:
                SettingsKey = key;
                break;
        }
    }

    public string GetKeyName(RemapAction action)
    {
        return FormatKeyName(GetKeyForAction(action));
    }

    public JoyButton GetJoyButtonForAction(RemapAction action)
    {
        return action switch
        {
            RemapAction.SmartJump => JumpJoyButton,
            RemapAction.MonkeyJump => MonkeyJoyButton,
            RemapAction.PigJump => PigJoyButton,
            RemapAction.Pause => PauseJoyButton,
            RemapAction.Store => StoreJoyButton,
            _ => JoyButton.Invalid
        };
    }

    public void SetJoyButtonForAction(RemapAction action, JoyButton button)
    {
        switch (action)
        {
            case RemapAction.SmartJump:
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
            case RemapAction.Store:
                StoreJoyButton = button;
                break;
        }
    }

    public string GetJoyButtonName(RemapAction action)
    {
        return FormatJoyButtonName(GetJoyButtonForAction(action));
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
            Key.KpEnter => "NUM ENTER",
            Key.Escape => "ESC",
            Key.Tab => "TAB",
            Key.Backspace => "BACKSPACE",
            Key.Shift => "SHIFT",
            Key.Ctrl => "CTRL",
            Key.Alt => "ALT",
            Key.Capslock => "CAPS LOCK",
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
        return key == PauseKey || (PauseKey != Key.Escape && key == Key.Escape) || key == Key.P;
    }

    public bool IsStoreKey(Key key)
    {
        return key == StoreKey;
    }

    public bool IsSettingsKey(Key key)
    {
        return key == SettingsKey;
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
        StoreKey = Key.S;
        SettingsKey = Key.O;

        JumpJoyButton = JoyButton.A;
        MonkeyJoyButton = JoyButton.X;
        PigJoyButton = JoyButton.B;
        PauseJoyButton = JoyButton.Start;
        StoreJoyButton = JoyButton.Y;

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

            if (root.TryGetProperty("store_key", out JsonElement storeElement))
            {
                if (Enum.TryParse(storeElement.GetString(), true, out Key parsedStore))
                {
                    StoreKey = parsedStore;
                }
            }

            if (root.TryGetProperty("settings_key", out JsonElement settingsElement))
            {
                if (Enum.TryParse(settingsElement.GetString(), true, out Key parsedSettings))
                {
                    SettingsKey = parsedSettings;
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

            if (root.TryGetProperty("store_joy_button", out JsonElement storeJoyElement))
            {
                if (Enum.TryParse(storeJoyElement.GetString(), true, out JoyButton parsedStoreJoy))
                {
                    StoreJoyButton = parsedStoreJoy;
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

            if (root.TryGetProperty("display_mode", out JsonElement dmEl) && dmEl.ValueKind == JsonValueKind.String)
            {
                if (Enum.TryParse(dmEl.GetString(), true, out DisplayModeOption parsedDm))
                {
                    DisplayMode = parsedDm;
                }
                else
                {
                    DisplayMode = DisplayModeOption.Borderless;
                }
            }

            if (root.TryGetProperty("resolution_width", out JsonElement rwEl) && rwEl.ValueKind == JsonValueKind.Number)
            {
                int w = rwEl.GetInt32();
                if (w >= 640 && w <= 7680)
                {
                    ResolutionWidth = w;
                }
            }

            if (root.TryGetProperty("resolution_height", out JsonElement rhEl) && rhEl.ValueKind == JsonValueKind.Number)
            {
                int h = rhEl.GetInt32();
                if (h >= 360 && h <= 4320)
                {
                    ResolutionHeight = h;
                }
            }

            if (root.TryGetProperty("frame_rate_limit", out JsonElement fpsEl) && fpsEl.ValueKind == JsonValueKind.Number)
            {
                int fps = fpsEl.GetInt32();
                if (fps == 0 || fps == 60 || fps == 120 || fps == 144 || fps == 180 || fps == 240)
                {
                    FrameRateLimit = fps;
                }
            }

            if (root.TryGetProperty("vsync_enabled", out JsonElement vsEl) && (vsEl.ValueKind == JsonValueKind.True || vsEl.ValueKind == JsonValueKind.False))
            {
                VSyncEnabled = vsEl.GetBoolean();
            }

            if (root.TryGetProperty("graphics_tier", out JsonElement gtEl) && gtEl.ValueKind == JsonValueKind.String)
            {
                if (Enum.TryParse(gtEl.GetString(), true, out GraphicsTier parsedTier))
                {
                    GraphicsTier = parsedTier;
                }
            }

            if (root.TryGetProperty("particles_enabled", out JsonElement peEl) && (peEl.ValueKind == JsonValueKind.True || peEl.ValueKind == JsonValueKind.False))
            {
                ParticlesEnabled = peEl.GetBoolean();
            }

            if (root.TryGetProperty("full_parallax", out JsonElement fpEl) && (fpEl.ValueKind == JsonValueKind.True || fpEl.ValueKind == JsonValueKind.False))
            {
                FullParallax = fpEl.GetBoolean();
            }

            if (root.TryGetProperty("texture_filter", out JsonElement tfEl) && tfEl.ValueKind == JsonValueKind.String)
            {
                if (Enum.TryParse(tfEl.GetString(), true, out TextureFilterOption parsedTf))
                {
                    TextureFilter = parsedTf;
                }
            }

            if (root.TryGetProperty("show_telemetry_overlay", out JsonElement stEl) && (stEl.ValueKind == JsonValueKind.True || stEl.ValueKind == JsonValueKind.False))
            {
                ShowTelemetryOverlay = stEl.GetBoolean();
            }

            if (root.TryGetProperty("sound_muted", out JsonElement smEl) && (smEl.ValueKind == JsonValueKind.True || smEl.ValueKind == JsonValueKind.False))
            {
                SoundMuted = smEl.GetBoolean();
            }

            if (root.TryGetProperty("tutorial_enabled", out JsonElement teEl) && (teEl.ValueKind == JsonValueKind.True || teEl.ValueKind == JsonValueKind.False))
            {
                TutorialEnabled = teEl.GetBoolean();
            }
        }
        catch (Exception ex)
        {
            GameLog.Warn("InputBindingConfig", $"Failed loading configuration: {ex.Message}");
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
                store_key = StoreKey.ToString(),
                settings_key = SettingsKey.ToString(),
                jump_joy_button = JumpJoyButton.ToString(),
                monkey_joy_button = MonkeyJoyButton.ToString(),
                pig_joy_button = PigJoyButton.ToString(),
                pause_joy_button = PauseJoyButton.ToString(),
                store_joy_button = StoreJoyButton.ToString(),
                alternate_jump_keys = altStrings,
                display_mode = DisplayMode.ToString(),
                resolution_width = ResolutionWidth,
                resolution_height = ResolutionHeight,
                frame_rate_limit = FrameRateLimit,
                vsync_enabled = VSyncEnabled,
                graphics_tier = GraphicsTier.ToString(),
                particles_enabled = ParticlesEnabled,
                full_parallax = FullParallax,
                texture_filter = TextureFilter.ToString(),
                show_telemetry_overlay = ShowTelemetryOverlay,
                sound_muted = SoundMuted,
                tutorial_enabled = TutorialEnabled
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
