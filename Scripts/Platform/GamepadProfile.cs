using System;
using Godot;

namespace BabyMonkey;

public enum GamepadFamily
{
    Auto,
    Xbox,
    PlayStation,
    Nintendo,
    Generic
}

public static class GamepadProfiles
{
    public static readonly GamepadFamily[] SelectableFamilies =
    {
        GamepadFamily.Auto,
        GamepadFamily.Xbox,
        GamepadFamily.PlayStation,
        GamepadFamily.Nintendo,
        GamepadFamily.Generic
    };

    public static readonly JoyButton[] BindableButtons =
    {
        JoyButton.A,
        JoyButton.B,
        JoyButton.X,
        JoyButton.Y,
        JoyButton.LeftShoulder,
        JoyButton.RightShoulder,
        JoyButton.LeftStick,
        JoyButton.RightStick,
        JoyButton.Start,
        JoyButton.Back,
        JoyButton.DpadUp,
        JoyButton.DpadDown,
        JoyButton.DpadLeft,
        JoyButton.DpadRight,
        JoyButton.Guide,
        JoyButton.Touchpad
    };

    public static string GetFamilyLabel(GamepadFamily family)
    {
        return family switch
        {
            GamepadFamily.Xbox => "XBOX",
            GamepadFamily.PlayStation => "PLAYSTATION",
            GamepadFamily.Nintendo => "NINTENDO",
            GamepadFamily.Generic => "GENERIC",
            _ => "AUTO"
        };
    }

    public static GamepadFamily CycleFamily(GamepadFamily current, int delta)
    {
        int count = SelectableFamilies.Length;
        int index = Array.IndexOf(SelectableFamilies, current);
        if (index < 0)
        {
            index = 0;
        }

        int next = ((index + delta) % count + count) % count;
        return SelectableFamilies[next];
    }

    public static GamepadFamily Detect(string joyName)
    {
        if (string.IsNullOrWhiteSpace(joyName))
        {
            return GamepadFamily.Generic;
        }

        string name = joyName.ToLowerInvariant();

        if (name.Contains("xbox") || name.Contains("xinput") || name.Contains("x-box"))
        {
            return GamepadFamily.Xbox;
        }

        if (name.Contains("dualsense") || name.Contains("dualshock") || name.Contains("playstation") ||
            name.Contains("sony") || name.Contains("ps3") || name.Contains("ps4") || name.Contains("ps5") ||
            name.Contains("wireless controller"))
        {
            return GamepadFamily.PlayStation;
        }

        if (name.Contains("nintendo") || name.Contains("switch") || name.Contains("joy-con") ||
            name.Contains("joycon") || name.Contains("pro controller"))
        {
            return GamepadFamily.Nintendo;
        }

        return GamepadFamily.Generic;
    }

    public static string GetButtonLabel(JoyButton button, GamepadFamily family)
    {
        if (family == GamepadFamily.Auto)
        {
            family = GamepadFamily.Generic;
        }

        return family switch
        {
            GamepadFamily.PlayStation => button switch
            {
                JoyButton.A => "CROSS",
                JoyButton.B => "CIRCLE",
                JoyButton.X => "SQUARE",
                JoyButton.Y => "TRIANGLE",
                JoyButton.LeftShoulder => "L1",
                JoyButton.RightShoulder => "R1",
                JoyButton.LeftStick => "L3",
                JoyButton.RightStick => "R3",
                JoyButton.Start => "OPTIONS",
                JoyButton.Back => "SHARE",
                JoyButton.Guide => "PS",
                JoyButton.Touchpad => "TOUCHPAD",
                JoyButton.DpadUp => "DPAD UP",
                JoyButton.DpadDown => "DPAD DOWN",
                JoyButton.DpadLeft => "DPAD LEFT",
                JoyButton.DpadRight => "DPAD RIGHT",
                _ => GetGenericButtonLabel(button)
            },
            GamepadFamily.Nintendo => button switch
            {
                JoyButton.A => "B",
                JoyButton.B => "A",
                JoyButton.X => "Y",
                JoyButton.Y => "X",
                JoyButton.LeftShoulder => "L",
                JoyButton.RightShoulder => "R",
                JoyButton.LeftStick => "L3",
                JoyButton.RightStick => "R3",
                JoyButton.Start => "PLUS",
                JoyButton.Back => "MINUS",
                JoyButton.Guide => "HOME",
                JoyButton.Touchpad => "CAPTURE",
                JoyButton.DpadUp => "DPAD UP",
                JoyButton.DpadDown => "DPAD DOWN",
                JoyButton.DpadLeft => "DPAD LEFT",
                JoyButton.DpadRight => "DPAD RIGHT",
                _ => GetGenericButtonLabel(button)
            },
            _ => GetGenericButtonLabel(button)
        };
    }

    public static string FormatButton(JoyButton button, GamepadFamily family)
    {
        return $"[{GetButtonLabel(button, family)}]";
    }

    private static string GetGenericButtonLabel(JoyButton button)
    {
        return button switch
        {
            JoyButton.A => "A",
            JoyButton.B => "B",
            JoyButton.X => "X",
            JoyButton.Y => "Y",
            JoyButton.LeftShoulder => "LB",
            JoyButton.RightShoulder => "RB",
            JoyButton.LeftStick => "LS",
            JoyButton.RightStick => "RS",
            JoyButton.Start => "START",
            JoyButton.Back => "BACK",
            JoyButton.Guide => "GUIDE",
            JoyButton.Touchpad => "TOUCHPAD",
            JoyButton.DpadUp => "DPAD UP",
            JoyButton.DpadDown => "DPAD DOWN",
            JoyButton.DpadLeft => "DPAD LEFT",
            JoyButton.DpadRight => "DPAD RIGHT",
            JoyButton.Invalid => "UNBOUND",
            _ => button.ToString().ToUpperInvariant()
        };
    }
}
