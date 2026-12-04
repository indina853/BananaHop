using System;
using System.Collections.Generic;
using Godot;

namespace BabyMonkey;

public static class GlyphDictionary
{
    private static readonly Dictionary<string, Texture2D> _glyphTextures = new Dictionary<string, Texture2D>(128);
    private static readonly Dictionary<int, string> _cachedPrompts = new Dictionary<int, string>(128);
    private static readonly Dictionary<int, string> _cachedInstructions = new Dictionary<int, string>(128);

    public static GamepadFamily ActiveGamepadFamily { get; set; } = GamepadFamily.Generic;

    private static JoyButton SmartJumpButton(InputBindingConfig config) =>
        config?.SmartJumpButton ?? JoyButton.A;

    private static JoyButton MonkeyJumpButton(InputBindingConfig config) =>
        config?.MonkeyJumpButton ?? JoyButton.X;

    private static JoyButton PigJumpButton(InputBindingConfig config) =>
        config?.PigJumpButton ?? JoyButton.B;

    private static JoyButton PauseButton(InputBindingConfig config) =>
        config?.PauseButton ?? JoyButton.Start;

    private static JoyButton StoreButton(InputBindingConfig config) =>
        config?.StoreButton ?? JoyButton.LeftShoulder;

    private static JoyButton SettingsButton(InputBindingConfig config) =>
        config?.SettingsButton ?? JoyButton.Y;

    public static string GetGlyphLabel(string actionToken, InputDeviceType device, InputBindingConfig config = null)
    {
        if (device == InputDeviceType.Touch)
        {
            return actionToken switch
            {
                "CONFIRM" or "REPLAY" or "JUMP" or "TUTORIAL" or "FILTER" or "REBIND" or "SELECT" => "[TAP]",
                "CANCEL" or "PAUSE" or "MENU" => "[PAUSE]",
                "START" or "SETTINGS" => "[SETTINGS]",
                "MONKEY" => "[LEFT TAP]",
                "PIG" => "[RIGHT TAP]",
                "STORE" => "[STORE]",
                "EXIT" => "[BACK]",
                "NAV" or "NAV_LR" or "NAV_UD" or "PAGE" or "SCROLL" => "[SWIPE]",
                "SWITCH_FIELD" => "[TAP FIELD]",
                "RESET" => "[HOLD]",
                "TELEMETRY" => "[--]",
                "EDIT_NAME" or "SYNC_SAVE" or "COPY_CODE" or "LOGOUT" or "EMAIL" or "GOOGLE" or "APPLE" or "RESTORE" => "[TAP]",
                _ => "[TOUCH]"
            };
        }

        if (device == InputDeviceType.Gamepad)
        {
            GamepadFamily family = ActiveGamepadFamily;
            return actionToken switch
            {
                "CONFIRM" or "REPLAY" or "TUTORIAL" or "REBIND" or "SELECT" => GamepadProfiles.FormatButton(JoyButton.A, family),
                "CANCEL" => GamepadProfiles.FormatButton(JoyButton.B, family),
                "EXIT" => GamepadProfiles.FormatButton(JoyButton.Back, family),
                "JUMP" => GamepadProfiles.FormatButton(SmartJumpButton(config), family),
                "MONKEY" => GamepadProfiles.FormatButton(MonkeyJumpButton(config), family),
                "PIG" => GamepadProfiles.FormatButton(PigJumpButton(config), family),
                "PAUSE" => GamepadProfiles.FormatButton(PauseButton(config), family),
                "START" => GamepadProfiles.FormatButton(JoyButton.Start, family),
                "MENU" => GamepadProfiles.FormatButton(JoyButton.Back, family),
                "STORE" => GamepadProfiles.FormatButton(StoreButton(config), family),
                "SETTINGS" => GamepadProfiles.FormatButton(SettingsButton(config), family),
                "HELP" or "SOUND" or "CREDITS" or "CONTROLS" or "RESET" => GamepadProfiles.FormatButton(JoyButton.A, family),
                "GRAPHICS" or "TAB" or "FILTER" => GamepadProfiles.FormatButton(JoyButton.RightShoulder, family),
                "WINGS" => "[RT]",
                "NAV" or "NAV_LR" or "NAV_UD" or "PAGE" or "SCROLL" or "SWITCH_FIELD" => "[DPAD]",
                "TELEMETRY" => "[--]",
                "EDIT_NAME" or "SYNC_SAVE" or "COPY_CODE" or "LOGOUT" or "EMAIL" or "GOOGLE" or "APPLE" or "RESTORE" => "[--]",
                _ => "[PAD]"
            };
        }

        return actionToken switch
        {
            "CONFIRM" => "[ENTER]",
            "REPLAY" => "[R]",
            "SELECT" => "[SPACE]",
            "CANCEL" or "MENU" or "EXIT" => "[ESC]",
            "PAUSE" => config != null ? $"[{InputBindingConfig.FormatKeyName(config.PauseKey)}]" : "[P]",
            "START" => config != null ? $"[{config.GetStartKeyName()}]" : "[ENTER]",
            "JUMP" => config != null ? $"[{config.GetPrimaryJumpKeyName()}]" : "[SPACE]",
            "MONKEY" => config != null ? $"[{InputBindingConfig.FormatKeyName(config.MonkeyJumpKey)}]" : "[A]",
            "PIG" => config != null ? $"[{InputBindingConfig.FormatKeyName(config.PigJumpKey)}]" : "[D]",
            "STORE" => config != null ? $"[{InputBindingConfig.FormatKeyName(config.StoreKey)}]" : "[S]",
            "SETTINGS" => config != null ? $"[{InputBindingConfig.FormatKeyName(config.SettingsKey)}]" : "[O]",
            "WINGS" => "[E]",
            "HELP" => "[H]",
            "SOUND" => "[M]",
            "CREDITS" => "[C]",
            "CONTROLS" => "[K]",
            "GRAPHICS" => "[G]",
            "NAV" => "[ARROWS / WASD]",
            "NAV_LR" => "[LEFT/RIGHT]",
            "NAV_UD" => "[UP/DOWN]",
            "PAGE" => "[LEFT/RIGHT]",
            "SCROLL" => "[UP/DOWN/WHEEL]",
            "SWITCH_FIELD" => "[TAB]",
            "TAB" => "[TAB]",
            "REBIND" => "[CLICK]",
            "RESET" => "[R]",
            "FILTER" => "[TAB]",
            "TUTORIAL" => "[T]",
            "TELEMETRY" => "[F3]",
            "EDIT_NAME" => "[1]",
            "SYNC_SAVE" => "[2]",
            "COPY_CODE" => "[3]",
            "LOGOUT" => "[4]",
            "EMAIL" => "[2]",
            "GOOGLE" => "[3]",
            "APPLE" => "[4]",
            "RESTORE" => "[5]",
            _ => $"[{actionToken}]"
        };
    }

    public static string GetCanonicalGlyphKey(string actionToken, InputDeviceType device)
    {
        if (device == InputDeviceType.Touch)
        {
            return actionToken switch
            {
                "CONFIRM" or "REPLAY" or "JUMP" => "TAP",
                "CANCEL" or "MENU" or "PAUSE" => "PAUSE",
                "MONKEY" => "LEFT_TAP",
                "PIG" => "RIGHT_TAP",
                "STORE" => "STORE",
                "SETTINGS" => "SETTINGS",
                _ => "TOUCH"
            };
        }

        if (device == InputDeviceType.Gamepad)
        {
            return actionToken switch
            {
                "CONFIRM" or "REPLAY" or "JUMP" or "REBIND" or "TUTORIAL" => "A",
                "CANCEL" or "PIG" or "EXIT" => "B",
                "MONKEY" or "CONTROLS" => "X",
                "SETTINGS" or "HELP" or "SOUND" or "RESET" => "Y",
                "PAUSE" or "START" => "START",
                "MENU" => "BACK",
                "STORE" => "LB",
                "CREDITS" => "LT",
                "GRAPHICS" or "TAB" or "FILTER" => "RB",
                "WINGS" => "RT",
                "NAV" or "NAV_LR" or "NAV_UD" or "PAGE" or "SCROLL" or "SWITCH_FIELD" => "DPAD",
                _ => "PAD"
            };
        }

        return actionToken switch
        {
            "CONFIRM" or "REPLAY" => "ENTER",
            "JUMP" => "SPACE",
            "CANCEL" or "PAUSE" => "ESC",
            "MENU" => "M",
            "MONKEY" => "A",
            "PIG" => "D",
            "STORE" => "S",
            "SETTINGS" => "O",
            "WINGS" => "E",
            "HELP" => "H",
            "SOUND" => "M",
            "CREDITS" => "C",
            "CONTROLS" => "K",
            "GRAPHICS" => "G",
            "NAV_UD" => "ARROWS_UD",
            "NAV_LR" => "ARROWS_LR",
            "TAB" => "TAB",
            "RESET" => "R",
            _ => actionToken
        };
    }

    public static string GetActionInstruction(string actionKey, InputDeviceType device, InputBindingConfig config = null)
    {
        int cacheKey = HashCode.Combine(actionKey, device, config?.BindingSignature ?? 0);
        if (_cachedInstructions.TryGetValue(cacheKey, out string cached))
        {
            return cached;
        }

        string result = actionKey switch
        {
            "RESUME" => $"{GetGlyphLabel("PAUSE", device, config)} RESUME",
            "RESTART" => $"{GetGlyphLabel("CONFIRM", device, config)} RESTART",
            "MAIN_MENU" => $"{GetGlyphLabel("CANCEL", device, config)} MAIN MENU",
            "REPLAY" => $"{GetGlyphLabel("REPLAY", device, config)} REPLAY",
            "USE_WINGS" => $"{GetGlyphLabel("WINGS", device, config)} USE WINGS",
            "BUY_WINGS" => $"{GetGlyphLabel("WINGS", device, config)} BUY WINGS (50)",
            "PLAY" => $"{GetGlyphLabel("CONFIRM", device, config)} PLAY",
            "STORE" => $"{GetGlyphLabel("STORE", device, config)} STORE",
            "SETTINGS" => $"{GetGlyphLabel("SETTINGS", device, config)} SETTINGS",
            "BACK" => $"{GetGlyphLabel("CANCEL", device, config)} BACK",
            "JUMP_BIND" => $"JUMP KEY: {GetGlyphLabel("JUMP", device, config)}",
            _ => $"{GetGlyphLabel(actionKey, device, config)} {actionKey}"
        };

        _cachedInstructions[cacheKey] = result;
        return result;
    }

    public static string GetTitle(string stateKey)
    {
        return stateKey switch
        {
            "PAUSED" => "PAUSED",
            "GAME_OVER" => "GAME OVER",
            "CRASH_REASON" => "MONKEY CRASHED!",
            "CONTINUE" => "CONTINUE YOUR GAME?",
            "MAIN_TITLE" => "BABY MONKEY",
            "MAIN_SUBTITLE" => "Riding Backwards On A Pig",
            "STORE" => "STORE",
            "SETTINGS" => "SETTINGS",
            "GRAPHICS" => "GRAPHICS SETTINGS",
            "CONTROLS" => "CONTROLS",
            "HELP" => "HOW TO PLAY",
            "CREDITS" => "CREDITS",
            "LEADERBOARD" => "GLOBAL LEADERBOARD",
            "ACCOUNT" => "RIDER PROFILE",
            "BOOST" => "BOOST!",
            "LOADING" => "LOADING",
            _ => stateKey
        };
    }

    public static string GetStatLabel(string statKey)
    {
        return statKey switch
        {
            "SCORE" => "Score : ",
            "SCORE_UPPER" => "SCORE: ",
            "BEST" => "BEST SCORE: ",
            "RANK" => "Rank: ",
            "COINS" => "MONKEY BUCKS: ",
            "WINGS" => "ANGEL WINGS: ",
            "STREAK" => "STREAK: ",
            _ => statKey
        };
    }

    public static Texture2D GetGlyphTexture(string glyphKey, InputDeviceType device)
    {
        string canonical = GetCanonicalGlyphKey(glyphKey, device);
        string id = $"{device}_{canonical}";
        if (_glyphTextures.TryGetValue(id, out Texture2D existing))
        {
            return existing;
        }

        Texture2D generated = GenerateGlyphTexture(canonical, device);
        _glyphTextures[id] = generated;
        return generated;
    }

    public static Texture2D GetActionTexture(string actionToken, InputDeviceType device)
    {
        return GetGlyphTexture(actionToken, device);
    }

    private static Texture2D GenerateGlyphTexture(string glyphKey, InputDeviceType device)
    {
        const int size = 32;
        Image img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);

        DrawKeycapTexture(img, glyphKey, size);

        return ImageTexture.CreateFromImage(img);
    }

    private static void DrawKeycapTexture(Image img, string glyphKey, int size)
    {
        Color outerBorder = new Color(0.12f, 0.13f, 0.16f, 1.0f);
        Color keycapBody = new Color(0.22f, 0.24f, 0.28f, 0.98f);
        Color topHighlight = new Color(0.50f, 0.53f, 0.60f, 0.90f);
        Color symbolColor = new Color(0.95f, 0.96f, 0.98f, 1.0f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool isOuterBorder = x == 1 || x == size - 2 || y == 1 || y == size - 2;
                bool isTopBevel = (y == 2 && x >= 2 && x <= size - 3) || (x == 2 && y >= 2 && y <= size - 3);
                bool isInside = x > 2 && x < size - 2 && y > 2 && y < size - 2;

                if (isOuterBorder)
                {
                    img.SetPixel(x, y, outerBorder);
                }
                else if (isTopBevel)
                {
                    img.SetPixel(x, y, topHighlight);
                }
                else if (isInside)
                {
                    img.SetPixel(x, y, keycapBody);
                }
                else
                {
                    img.SetPixel(x, y, Colors.Transparent);
                }
            }
        }

        DrawGlyphSymbol(img, glyphKey, symbolColor, size);
    }

    private static void DrawGlyphSymbol(Image img, string glyphKey, Color color, int size)
    {
        int cx = size / 2;
        int cy = size / 2;

        switch (glyphKey)
        {
            case "X":
                for (int i = -4; i <= 4; i++)
                {
                    SafeSetPixel(img, cx + i, cy + i, color);
                    SafeSetPixel(img, cx + i, cy - i, color);
                }
                break;

            case "PLUS":
                for (int i = -4; i <= 4; i++)
                {
                    SafeSetPixel(img, cx + i, cy, color);
                    SafeSetPixel(img, cx, cy + i, color);
                }
                break;

            case "SPACE":
                for (int x = -6; x <= 6; x++)
                {
                    SafeSetPixel(img, cx + x, cy + 3, color);
                }
                SafeSetPixel(img, cx - 6, cy + 2, color);
                SafeSetPixel(img, cx + 6, cy + 2, color);
                break;

            case "ESC":
                DrawLetterE(img, cx - 4, cy, color);
                DrawLetterS(img, cx, cy, color);
                DrawLetterC(img, cx + 4, cy, color);
                break;

            case "DPAD_UD":
            case "ARROWS_UD":
                SafeSetPixel(img, cx, cy - 5, color);
                SafeSetPixel(img, cx - 1, cy - 4, color);
                SafeSetPixel(img, cx + 1, cy - 4, color);
                SafeSetPixel(img, cx, cy + 5, color);
                SafeSetPixel(img, cx - 1, cy + 4, color);
                SafeSetPixel(img, cx + 1, cy + 4, color);
                for (int y = -3; y <= 3; y++)
                {
                    SafeSetPixel(img, cx, cy + y, color);
                }
                break;

            case "DPAD_LR":
            case "ARROWS_LR":
                SafeSetPixel(img, cx - 5, cy, color);
                SafeSetPixel(img, cx - 4, cy - 1, color);
                SafeSetPixel(img, cx - 4, cy + 1, color);
                SafeSetPixel(img, cx + 5, cy, color);
                SafeSetPixel(img, cx + 4, cy - 1, color);
                SafeSetPixel(img, cx + 4, cy + 1, color);
                for (int x = -3; x <= 3; x++)
                {
                    SafeSetPixel(img, cx + x, cy, color);
                }
                break;

            default:
                if (glyphKey.Length == 1)
                {
                    char c = glyphKey[0];
                    if (c == 'A') DrawLetterA(img, cx, cy, color);
                    else if (c == 'B') DrawLetterB(img, cx, cy, color);
                    else if (c == 'X') DrawGlyphSymbol(img, "X", color, size);
                    else if (c == 'Y') DrawLetterY(img, cx, cy, color);
                    else if (c == 'E') DrawLetterE(img, cx, cy, color);
                    else if (c == 'S') DrawLetterS(img, cx, cy, color);
                    else if (c == 'C') DrawLetterC(img, cx, cy, color);
                    else DrawDefaultDot(img, cx, cy, color);
                }
                else
                {
                    DrawDefaultDot(img, cx, cy, color);
                }
                break;
        }
    }

    private static void DrawLetterA(Image img, int cx, int cy, Color color)
    {
        for (int y = -4; y <= 4; y++)
        {
            int span = (y + 4) / 2;
            SafeSetPixel(img, cx - span, cy + y, color);
            SafeSetPixel(img, cx + span, cy + y, color);
        }
        for (int x = -2; x <= 2; x++)
        {
            SafeSetPixel(img, cx + x, cy + 1, color);
        }
    }

    private static void DrawLetterB(Image img, int cx, int cy, Color color)
    {
        for (int y = -4; y <= 4; y++)
        {
            SafeSetPixel(img, cx - 3, cy + y, color);
        }
        for (int x = -2; x <= 2; x++)
        {
            SafeSetPixel(img, cx + x, cy - 4, color);
            SafeSetPixel(img, cx + x, cy, color);
            SafeSetPixel(img, cx + x, cy + 4, color);
        }
        SafeSetPixel(img, cx + 3, cy - 3, color);
        SafeSetPixel(img, cx + 3, cy - 1, color);
        SafeSetPixel(img, cx + 3, cy + 1, color);
        SafeSetPixel(img, cx + 3, cy + 3, color);
    }

    private static void DrawLetterY(Image img, int cx, int cy, Color color)
    {
        for (int i = 0; i <= 4; i++)
        {
            SafeSetPixel(img, cx - i, cy - i, color);
            SafeSetPixel(img, cx + i, cy - i, color);
        }
        for (int y = 0; y <= 4; y++)
        {
            SafeSetPixel(img, cx, cy + y, color);
        }
    }

    private static void DrawLetterE(Image img, int cx, int cy, Color color)
    {
        for (int y = -3; y <= 3; y++)
        {
            SafeSetPixel(img, cx - 2, cy + y, color);
        }
        for (int x = -1; x <= 2; x++)
        {
            SafeSetPixel(img, cx + x, cy - 3, color);
            SafeSetPixel(img, cx + x, cy, color);
            SafeSetPixel(img, cx + x, cy + 3, color);
        }
    }

    private static void DrawLetterS(Image img, int cx, int cy, Color color)
    {
        for (int x = -1; x <= 2; x++)
        {
            SafeSetPixel(img, cx + x, cy - 3, color);
            SafeSetPixel(img, cx + x, cy, color);
            SafeSetPixel(img, cx + x, cy + 3, color);
        }
        SafeSetPixel(img, cx - 2, cy - 2, color);
        SafeSetPixel(img, cx - 2, cy - 1, color);
        SafeSetPixel(img, cx + 2, cy + 1, color);
        SafeSetPixel(img, cx + 2, cy + 2, color);
    }

    private static void DrawLetterC(Image img, int cx, int cy, Color color)
    {
        for (int y = -2; y <= 2; y++)
        {
            SafeSetPixel(img, cx - 2, cy + y, color);
        }
        for (int x = -1; x <= 2; x++)
        {
            SafeSetPixel(img, cx + x, cy - 3, color);
            SafeSetPixel(img, cx + x, cy + 3, color);
        }
    }

    private static void DrawDefaultDot(Image img, int cx, int cy, Color color)
    {
        for (int y = -1; y <= 1; y++)
        {
            for (int x = -1; x <= 1; x++)
            {
                SafeSetPixel(img, cx + x, cy + y, color);
            }
        }
    }

    private static void SafeSetPixel(Image img, int x, int y, Color color)
    {
        if (x >= 0 && x < img.GetWidth() && y >= 0 && y < img.GetHeight())
        {
            img.SetPixel(x, y, color);
        }
    }

    public static string GetMenuPrompt(InputDeviceType device, InputBindingConfig config)
    {
        int key = HashCode.Combine(GameState.Menu, device, config?.BindingSignature ?? 0);
        if (_cachedPrompts.TryGetValue(key, out string cached))
        {
            return cached;
        }

        string playGlyph = GetGlyphLabel("CONFIRM", device, config);
        string storeGlyph = GetGlyphLabel("STORE", device, config);
        string settingsGlyph = GetGlyphLabel("SETTINGS", device, config);
        string exitGlyph = GetGlyphLabel("EXIT", device, config);

        string prompt = $"{playGlyph} Play   |   {storeGlyph} Store   |   {settingsGlyph} Settings   |   {exitGlyph} Exit";
        _cachedPrompts[key] = prompt;
        return prompt;
    }

    public static string GetIntroPrompt(InputDeviceType device, InputBindingConfig config)
    {
        int key = HashCode.Combine(2001, device, config?.BindingSignature ?? 0);
        if (_cachedPrompts.TryGetValue(key, out string cached))
        {
            return cached;
        }

        string skipGlyph = GetGlyphLabel("CONFIRM", device, config);
        string prompt = $"{skipGlyph} Skip Intro";
        _cachedPrompts[key] = prompt;
        return prompt;
    }

    public static string GetBindingLabel(RemapAction action, InputDeviceType device, InputBindingConfig config, bool isRebinding)
    {
        if (device == InputDeviceType.Gamepad || device == InputDeviceType.Touch)
        {
            return GetGamepadBindingLabel(action, config, isRebinding);
        }

        return GetKeyboardBindingLabel(action, config, isRebinding);
    }

    public static string GetKeyboardBindingLabel(RemapAction action, InputBindingConfig config, bool isRebinding)
    {
        if (isRebinding)
        {
            return "[PRESS KEY]";
        }

        return config != null ? $"[{config.GetKeyName(action)}]" : $"[{action}]";
    }

    public static string GetGamepadBindingLabel(RemapAction action, InputBindingConfig config, bool isRebinding)
    {
        if (isRebinding)
        {
            return "[PRESS BUTTON]";
        }

        JoyButton button = config != null ? config.GetButtonForAction(action) : JoyButton.Invalid;
        return GamepadProfiles.FormatButton(button, ActiveGamepadFamily);
    }

    public static string GetFieldPlaceholder(string fieldKey, InputDeviceType device)
    {
        string verb = device switch
        {
            InputDeviceType.Gamepad => "Press A to enter",
            InputDeviceType.Touch => "Tap to enter",
            _ => "Click to enter"
        };

        string target = fieldKey switch
        {
            "EMAIL" => "email",
            "PASSWORD" => "password",
            "RIDER_NAME" => "rider name",
            "SYNC_CODE" => "sync code",
            _ => "text"
        };

        return $"{verb} {target}...";
    }

    private static string GetRemapToken(RemapAction action)
    {
        return action switch
        {
            RemapAction.MonkeyJump => "MONKEY",
            RemapAction.PigJump => "PIG",
            RemapAction.SmartJump => "JUMP",
            RemapAction.Pause => "PAUSE",
            RemapAction.Store => "STORE",
            RemapAction.Settings => "SETTINGS",
            _ => "CONFIRM"
        };
    }

    public static string GetPausedPrompt(InputDeviceType device, InputBindingConfig config)
    {
        int key = HashCode.Combine(GameState.Paused, device, config?.BindingSignature ?? 0);
        if (_cachedPrompts.TryGetValue(key, out string cached))
        {
            return cached;
        }

        string navGlyph = GetGlyphLabel("NAV_UD", device, config);
        string selectGlyph = GetGlyphLabel("SELECT", device, config);
        string resumeGlyph = GetGlyphLabel("PAUSE", device, config);

        string prompt = $"{navGlyph} Navigate   |   {selectGlyph} Select   |   {resumeGlyph} Resume";
        _cachedPrompts[key] = prompt;
        return prompt;
    }

    public static string GetGameOverPrompt(InputDeviceType device, InputBindingConfig config, int wingsCount, int totalCoins, int highScore = 0)
    {
        int key = HashCode.Combine(GameState.GameOver, device, config?.BindingSignature ?? 0, wingsCount, totalCoins, highScore);
        if (_cachedPrompts.TryGetValue(key, out string cached))
        {
            return cached;
        }

        string replayGlyph = GetGlyphLabel("REPLAY", device, config);
        string menuGlyph = GetGlyphLabel("MENU", device, config);
        string wingsGlyph = GetGlyphLabel("WINGS", device, config);

        string wingsLabel = wingsCount > 0 ? $"{wingsGlyph} Use Wings" : $"{wingsGlyph} Buy Wings (50)";
        string basePrompt = $"{replayGlyph} Replay   |   {menuGlyph} Menu   |   {wingsLabel}";

        string prompt = highScore > 0 ? $"{basePrompt}   |   BEST: {highScore}" : basePrompt;
        _cachedPrompts[key] = prompt;
        return prompt;
    }

    public static string GetStorePrompt(InputDeviceType device, InputBindingConfig config)
    {
        int key = HashCode.Combine(GameState.Store, device, config?.BindingSignature ?? 0);
        if (_cachedPrompts.TryGetValue(key, out string cached))
        {
            return cached;
        }

        string browseGlyph = GetGlyphLabel("NAV_LR", device, config);
        string tabGlyph = GetGlyphLabel("NAV_UD", device, config);
        string buyGlyph = GetGlyphLabel("CONFIRM", device, config);
        string backGlyph = GetGlyphLabel("CANCEL", device, config);

        string prompt = $"{browseGlyph} Browse   |   {tabGlyph} Tab   |   {buyGlyph} Buy/Equip   |   {backGlyph} Back";
        _cachedPrompts[key] = prompt;
        return prompt;
    }

    public static string GetSettingsPrompt(InputDeviceType device, InputBindingConfig config)
    {
        int key = HashCode.Combine(GameState.Settings, device, config?.BindingSignature ?? 0);
        if (_cachedPrompts.TryGetValue(key, out string cached))
        {
            return cached;
        }

        string helpGlyph = GetGlyphLabel("HELP", device, config);
        string soundGlyph = GetGlyphLabel("SOUND", device, config);
        string creditsGlyph = GetGlyphLabel("CREDITS", device, config);
        string controlsGlyph = GetGlyphLabel("CONTROLS", device, config);
        string backGlyph = GetGlyphLabel("CANCEL", device, config);

        string kbPrompt = $"{helpGlyph} Help   |   {soundGlyph} Sound   |   {creditsGlyph} Credits   |   {controlsGlyph} Controls   |   {backGlyph} Back";
        _cachedPrompts[key] = kbPrompt;
        return kbPrompt;
    }

    public static string GetGraphicsPrompt(InputDeviceType device, InputBindingConfig config)
    {
        int key = HashCode.Combine(GameState.GraphicsSettings, device, config?.BindingSignature ?? 0);
        if (_cachedPrompts.TryGetValue(key, out string cached))
        {
            return cached;
        }

        string selGlyph = GetGlyphLabel("NAV_UD", device, config);
        string adjGlyph = GetGlyphLabel("NAV_LR", device, config);
        string telemetryGlyph = GetGlyphLabel("TELEMETRY", device, config);
        string backGlyph = GetGlyphLabel("CANCEL", device, config);

        string prompt = $"{selGlyph} Select   |   {adjGlyph} Change   |   {telemetryGlyph} Telemetry   |   {backGlyph} Save & Back";

        _cachedPrompts[key] = prompt;
        return prompt;
    }

    public static string GetControlsPrompt(InputDeviceType device, InputBindingConfig config, bool isRebinding, int tabIndex = 0)
    {
        int key = HashCode.Combine(GameState.Controls, device, config?.BindingSignature ?? 0, isRebinding, tabIndex);
        if (_cachedPrompts.TryGetValue(key, out string cached))
        {
            return cached;
        }

        if (isRebinding)
        {
            string cancelGlyph = GetGlyphLabel("CANCEL", device, config);
            string assignText = device switch
            {
                InputDeviceType.Gamepad => "PRESS A BUTTON TO ASSIGN",
                InputDeviceType.Touch => "TAP TO ASSIGN",
                _ => "PRESS A KEY TO ASSIGN"
            };
            string rebindingPrompt = $"{assignText}   |   {cancelGlyph} CANCEL";
            _cachedPrompts[key] = rebindingPrompt;
            return rebindingPrompt;
        }

        string prompt = device switch
        {
            InputDeviceType.Gamepad =>
                $"{GamepadProfiles.FormatButton(JoyButton.A, ActiveGamepadFamily)} Rebind   |   [DPAD] Navigate   |   " +
                $"{GamepadProfiles.FormatButton(JoyButton.RightShoulder, ActiveGamepadFamily)} Tab   |   " +
                $"{GamepadProfiles.FormatButton(JoyButton.B, ActiveGamepadFamily)} Back",
            InputDeviceType.Touch => "[TAP] Rebind   |   [SWIPE] Navigate   |   [BACK] Back",
            _ => "[ENTER] Rebind   |   [ARROWS] Navigate   |   [Q/E] Tab   |   [R] Reset   |   [ESC] Back"
        };

        _cachedPrompts[key] = prompt;
        return prompt;
    }

    public static string GetHelpPrompt(InputDeviceType device, InputBindingConfig config)
    {
        int key = HashCode.Combine(GameState.Help, device, config?.BindingSignature ?? 0);
        if (_cachedPrompts.TryGetValue(key, out string cached))
        {
            return cached;
        }

        string pageGlyph = GetGlyphLabel("PAGE", device, config);
        string tutorialGlyph = GetGlyphLabel("TUTORIAL", device, config);
        string backGlyph = GetGlyphLabel("CANCEL", device, config);

        string prompt = $"{pageGlyph} Page   |   {tutorialGlyph} Toggle Tutorial   |   {backGlyph} Back";

        _cachedPrompts[key] = prompt;
        return prompt;
    }

    public static string GetCreditsPrompt(InputDeviceType device, InputBindingConfig config)
    {
        int key = HashCode.Combine(GameState.Credits, device, config?.BindingSignature ?? 0);
        if (_cachedPrompts.TryGetValue(key, out string cached))
        {
            return cached;
        }

        string backGlyph = GetGlyphLabel("CANCEL", device, config);
        string prompt = $"{backGlyph} Back to Settings";

        _cachedPrompts[key] = prompt;
        return prompt;
    }

    public static string GetLeaderboardPrompt(InputDeviceType device, InputBindingConfig config, int fromNum, int toNum, int totalEntries)
    {
        int key = HashCode.Combine(GameState.Leaderboard, device, config?.BindingSignature ?? 0, fromNum, toNum, totalEntries);
        if (_cachedPrompts.TryGetValue(key, out string cached))
        {
            return cached;
        }

        string backGlyph = GetGlyphLabel("CANCEL", device, config);
        string filterGlyph = GetGlyphLabel("FILTER", device, config);
        string scrollGlyph = GetGlyphLabel("SCROLL", device, config);

        string prompt = $"{backGlyph} Back   |   {scrollGlyph} Scroll ({fromNum}-{toNum}/{totalEntries})   |   {filterGlyph} Filter";
        _cachedPrompts[key] = prompt;
        return prompt;
    }

    public static string GetAccountPrompt(InputDeviceType device, InputBindingConfig config, bool isLoggedIn)
    {
        int key = HashCode.Combine(GameState.Account, device, config?.BindingSignature ?? 0, isLoggedIn);
        if (_cachedPrompts.TryGetValue(key, out string cached))
        {
            return cached;
        }

        string backGlyph = GetGlyphLabel("CANCEL", device, config);
        string editGlyph = GetGlyphLabel("EDIT_NAME", device, config);
        string syncGlyph = GetGlyphLabel("SYNC_SAVE", device, config);
        string copyGlyph = GetGlyphLabel("COPY_CODE", device, config);
        string logoutGlyph = GetGlyphLabel("LOGOUT", device, config);
        string emailGlyph = GetGlyphLabel("EMAIL", device, config);
        string googleGlyph = GetGlyphLabel("GOOGLE", device, config);
        string appleGlyph = GetGlyphLabel("APPLE", device, config);
        string restoreGlyph = GetGlyphLabel("RESTORE", device, config);

        string kbPrompt = isLoggedIn
            ? $"{backGlyph} Back   |   {editGlyph} Edit Name   |   {syncGlyph} Sync Save   |   {copyGlyph} Copy Sync Code   |   {logoutGlyph} Logout"
            : $"{backGlyph} Back   |   {editGlyph} Edit Name   |   {emailGlyph} Email   |   {googleGlyph} Google   |   {appleGlyph} Apple   |   {restoreGlyph} Restore Save";

        _cachedPrompts[key] = kbPrompt;
        return kbPrompt;
    }

    public static string GetAccountModalPrompt(InputDeviceType device, InputBindingConfig config)
    {
        int key = HashCode.Combine(1001, device, config?.BindingSignature ?? 0);
        if (_cachedPrompts.TryGetValue(key, out string cached))
        {
            return cached;
        }

        string confirmGlyph = GetGlyphLabel("CONFIRM", device, config);
        string switchGlyph = GetGlyphLabel("SWITCH_FIELD", device, config);
        string cancelGlyph = GetGlyphLabel("CANCEL", device, config);

        string prompt = $"{confirmGlyph} Confirm   |   {switchGlyph} Switch Field   |   {cancelGlyph} Cancel";

        _cachedPrompts[key] = prompt;
        return prompt;
    }

    public static void ClearCache()
    {
        _cachedPrompts.Clear();
        _cachedInstructions.Clear();
        _glyphTextures.Clear();
    }
}