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

    public const int MaxGamepadProbe = 4;

    public static readonly RemapAction[] RemappableActions =
    {
        RemapAction.MonkeyJump,
        RemapAction.PigJump,
        RemapAction.SmartJump,
        RemapAction.Pause,
        RemapAction.Store,
        RemapAction.Settings
    };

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
    public Key PauseKey { get; set; } = Key.P;
    public Key StoreKey { get; set; } = Key.S;
    public Key SettingsKey { get; set; } = Key.O;
    public Key StartKey { get; set; } = Key.Enter;

    public JoyButton SmartJumpButton { get; set; } = JoyButton.A;
    public JoyButton MonkeyJumpButton { get; set; } = JoyButton.X;
    public JoyButton PigJumpButton { get; set; } = JoyButton.B;
    public JoyButton PauseButton { get; set; } = JoyButton.Start;
    public JoyButton StoreButton { get; set; } = JoyButton.LeftShoulder;
    public JoyButton SettingsButton { get; set; } = JoyButton.Y;

    public GamepadFamily GamepadProfile { get; set; } = GamepadFamily.Auto;
    public float GamepadDeadzone { get; set; } = DefaultGamepadDeadzone;

    public const float DefaultGamepadDeadzone = 0.35f;
    public const float MinGamepadDeadzone = 0.10f;
    public const float MaxGamepadDeadzone = 0.80f;
    public const float GamepadDeadzoneStep = 0.05f;

    public int BindingSignature => HashCode.Combine(
        HashCode.Combine(
            PrimaryJumpKey,
            MonkeyJumpKey,
            PigJumpKey,
            PauseKey,
            StoreKey,
            SettingsKey,
            StartKey,
            AlternateJumpKeys.Count),
        SmartJumpButton,
        MonkeyJumpButton,
        PigJumpButton,
        PauseButton,
        StoreButton,
        SettingsButton,
        GamepadProfile);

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

    public JoyButton GetButtonForAction(RemapAction action)
    {
        return action switch
        {
            RemapAction.MonkeyJump => MonkeyJumpButton,
            RemapAction.PigJump => PigJumpButton,
            RemapAction.SmartJump => SmartJumpButton,
            RemapAction.Pause => PauseButton,
            RemapAction.Store => StoreButton,
            RemapAction.Settings => SettingsButton,
            _ => JoyButton.Invalid
        };
    }

    public void SetButtonForAction(RemapAction action, JoyButton button)
    {
        switch (action)
        {
            case RemapAction.MonkeyJump:
                MonkeyJumpButton = button;
                break;
            case RemapAction.PigJump:
                PigJumpButton = button;
                break;
            case RemapAction.SmartJump:
                SmartJumpButton = button;
                break;
            case RemapAction.Pause:
                PauseButton = button;
                break;
            case RemapAction.Store:
                StoreButton = button;
                break;
            case RemapAction.Settings:
                SettingsButton = button;
                break;
        }
    }

    public bool TryGetActionForButton(JoyButton button, out RemapAction action)
    {
        action = RemapAction.MonkeyJump;
        if (button == JoyButton.Invalid)
        {
            return false;
        }

        for (int i = 0; i < RemappableActions.Length; i++)
        {
            RemapAction candidate = RemappableActions[i];
            if (GetButtonForAction(candidate) == button)
            {
                action = candidate;
                return true;
            }
        }

        return false;
    }

    public bool IsGamepadButtonDown(RemapAction action)
    {
        JoyButton button = GetButtonForAction(action);
        if (button == JoyButton.Invalid)
        {
            return false;
        }

        for (int device = 0; device < MaxGamepadProbe; device++)
        {
            if (Input.IsJoyButtonPressed(device, button))
            {
                return true;
            }
        }

        return false;
    }

    public void CycleGamepadProfile(int delta)
    {
        GamepadProfile = GamepadProfiles.CycleFamily(GamepadProfile, delta);
    }

    public void AdjustGamepadDeadzone(int delta)
    {
        float value = GamepadDeadzone + delta * GamepadDeadzoneStep;
        GamepadDeadzone = Math.Clamp(value, MinGamepadDeadzone, MaxGamepadDeadzone);
    }

    public string GetGamepadProfileLabel()
    {
        return GamepadProfile == GamepadFamily.Auto
            ? "AUTO"
            : GamepadProfiles.GetFamilyLabel(GamepadProfile);
    }

    public string GetGamepadDeadzoneLabel()
    {
        return $"{Math.Round(GamepadDeadzone * 100.0f)}%";
    }

    public bool IsStartKey(Key key)
    {
        if (key == Key.None || key == Key.Escape || key == Key.Backspace || key == Key.Tab)
        {
            return false;
        }

        if (key == StartKey)
        {
            return true;
        }

        return StartKey == Key.Enter && key == Key.KpEnter;
    }

    public string GetStartKeyName()
    {
        return FormatKeyName(StartKey);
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
        return key == PauseKey && !IsStartKey(key);
    }

    public bool IsBackKey(Key key)
    {
        return key == Key.Escape;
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
        ResetKeyboardToDefaults();
        ResetGamepadToDefaults();
    }

    public void ResetKeyboardToDefaults()
    {
        PrimaryJumpKey = Key.Space;
        MonkeyJumpKey = Key.A;
        PigJumpKey = Key.D;
        PauseKey = Key.P;
        StoreKey = Key.S;
        SettingsKey = Key.O;
        StartKey = Key.Enter;

        AlternateJumpKeys.Clear();
        AlternateJumpKeys.Add(Key.Up);
        AlternateJumpKeys.Add(Key.W);
    }

    public void ResetGamepadToDefaults()
    {
        SmartJumpButton = JoyButton.A;
        MonkeyJumpButton = JoyButton.X;
        PigJumpButton = JoyButton.B;
        PauseButton = JoyButton.Start;
        StoreButton = JoyButton.LeftShoulder;
        SettingsButton = JoyButton.Y;
        GamepadProfile = GamepadFamily.Auto;
        GamepadDeadzone = DefaultGamepadDeadzone;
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

            if (root.TryGetProperty("start_key", out JsonElement startElement))
            {
                if (Enum.TryParse(startElement.GetString(), true, out Key parsedStart))
                {
                    StartKey = parsedStart;
                }
            }

            if (TryReadJoyButton(root, "smart_jump_button", out JoyButton parsedSmartButton))
            {
                SmartJumpButton = parsedSmartButton;
            }

            if (TryReadJoyButton(root, "monkey_jump_button", out JoyButton parsedMonkeyButton))
            {
                MonkeyJumpButton = parsedMonkeyButton;
            }

            if (TryReadJoyButton(root, "pig_jump_button", out JoyButton parsedPigButton))
            {
                PigJumpButton = parsedPigButton;
            }

            if (TryReadJoyButton(root, "pause_button", out JoyButton parsedPauseButton))
            {
                PauseButton = parsedPauseButton;
            }

            if (TryReadJoyButton(root, "store_button", out JoyButton parsedStoreButton))
            {
                StoreButton = parsedStoreButton;
            }

            if (TryReadJoyButton(root, "settings_button", out JoyButton parsedSettingsButton))
            {
                SettingsButton = parsedSettingsButton;
            }

            if (root.TryGetProperty("gamepad_profile", out JsonElement profileElement) &&
                profileElement.ValueKind == JsonValueKind.String &&
                Enum.TryParse(profileElement.GetString(), true, out GamepadFamily parsedProfile))
            {
                GamepadProfile = parsedProfile;
            }

            if (root.TryGetProperty("gamepad_deadzone", out JsonElement deadzoneElement) &&
                deadzoneElement.ValueKind == JsonValueKind.Number)
            {
                float deadzone = (float)deadzoneElement.GetDouble();
                if (deadzone >= MinGamepadDeadzone && deadzone <= MaxGamepadDeadzone)
                {
                    GamepadDeadzone = deadzone;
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

    private static bool TryReadJoyButton(JsonElement root, string property, out JoyButton button)
    {
        button = JoyButton.Invalid;
        if (!root.TryGetProperty(property, out JsonElement element) || element.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        return Enum.TryParse(element.GetString(), true, out button) && button != JoyButton.Invalid;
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
                start_key = StartKey.ToString(),
                smart_jump_button = SmartJumpButton.ToString(),
                monkey_jump_button = MonkeyJumpButton.ToString(),
                pig_jump_button = PigJumpButton.ToString(),
                pause_button = PauseButton.ToString(),
                store_button = StoreButton.ToString(),
                settings_button = SettingsButton.ToString(),
                gamepad_profile = GamepadProfile.ToString(),
                gamepad_deadzone = Math.Round(GamepadDeadzone, 2),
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
