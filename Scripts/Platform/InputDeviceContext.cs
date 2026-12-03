using System;
using Godot;

namespace BabyMonkey;

public enum InputDeviceType
{
    KeyboardMouse,
    Gamepad,
    Touch
}

public sealed class InputDeviceTracker
{
    private const int MaxGamepadProbe = 4;
    private const float GamepadAxisDeadZone = 0.55f;

    private InputDeviceType _currentDevice = InputDeviceType.KeyboardMouse;
    private string _currentDeviceName = "Keyboard / Mouse";
    private int _profileVersion = 1;
    private bool _hasTouchscreen;
    private bool _touchProfiled;
    private int _activeGamepad = -1;

    public InputDeviceType CurrentDevice => _currentDevice;
    public string CurrentDeviceName => _currentDeviceName;
    public int ProfileVersion => _profileVersion;
    public int ActiveGamepad => _activeGamepad;
    public bool HasTouchscreen => EnsureTouchProfiled();

    private bool EnsureTouchProfiled()
    {
        if (!_touchProfiled)
        {
            _hasTouchscreen = OS.HasFeature("touchscreen") || OS.HasFeature("mobile");
            _touchProfiled = true;
        }
        return _hasTouchscreen;
    }

    public bool SetDevice(InputDeviceType device)
    {
        string name = device switch
        {
            InputDeviceType.KeyboardMouse => "Keyboard / Mouse",
            InputDeviceType.Gamepad => "Gamepad",
            InputDeviceType.Touch => "Touchscreen",
            _ => "Keyboard / Mouse"
        };

        if (_currentDevice == device && _currentDeviceName == name)
        {
            return false;
        }

        _currentDevice = device;
        _currentDeviceName = name;
        _profileVersion++;

        return true;
    }

    public bool SetGamepad(int deviceIndex)
    {
        _activeGamepad = deviceIndex;
        return SetDevice(InputDeviceType.Gamepad);
    }

    public void EvaluateHardwareEvent(InputEvent @event)
    {
        if (@event is InputEventKey keyEvent && keyEvent.Pressed && !keyEvent.Echo)
        {
            SetDevice(InputDeviceType.KeyboardMouse);
            return;
        }

        if (@event is InputEventMouseButton mouseButton && mouseButton.Pressed)
        {
            SetDevice(InputDeviceType.KeyboardMouse);
            return;
        }

        if (@event is InputEventMouseMotion mouseMotion && mouseMotion.Relative.LengthSquared() > 4.0f)
        {
            SetDevice(InputDeviceType.KeyboardMouse);
            return;
        }

        if (@event is InputEventJoypadButton joypadButton && joypadButton.Pressed)
        {
            SetGamepad(joypadButton.Device);
            return;
        }

        if (@event is InputEventJoypadMotion joypadMotion && Mathf.Abs(joypadMotion.AxisValue) > GamepadAxisDeadZone)
        {
            SetGamepad(joypadMotion.Device);
            return;
        }

        if (@event is InputEventScreenTouch touch && touch.Pressed)
        {
            SetDevice(InputDeviceType.Touch);
        }
    }

    public void PollActiveDevices()
    {
        if (Input.IsMouseButtonPressed(MouseButton.Left) ||
            Input.IsMouseButtonPressed(MouseButton.Right) ||
            Input.IsMouseButtonPressed(MouseButton.Middle))
        {
            SetDevice(InputDeviceType.KeyboardMouse);
            return;
        }

        if (Input.IsAnythingPressed())
        {
            int gamepad = FindActiveGamepad();
            if (gamepad >= 0)
            {
                SetGamepad(gamepad);
                return;
            }

            SetDevice(InputDeviceType.KeyboardMouse);
        }
    }

    public static int FindActiveGamepad()
    {
        for (int device = 0; device < MaxGamepadProbe; device++)
        {
            if (Input.IsJoyButtonPressed(device, JoyButton.A) ||
                Input.IsJoyButtonPressed(device, JoyButton.B) ||
                Input.IsJoyButtonPressed(device, JoyButton.X) ||
                Input.IsJoyButtonPressed(device, JoyButton.Y) ||
                Input.IsJoyButtonPressed(device, JoyButton.Start) ||
                Input.IsJoyButtonPressed(device, JoyButton.Back) ||
                Input.IsJoyButtonPressed(device, JoyButton.DpadUp) ||
                Input.IsJoyButtonPressed(device, JoyButton.DpadDown) ||
                Input.IsJoyButtonPressed(device, JoyButton.DpadLeft) ||
                Input.IsJoyButtonPressed(device, JoyButton.DpadRight))
            {
                return device;
            }

            if (Mathf.Abs(Input.GetJoyAxis(device, JoyAxis.LeftX)) > GamepadAxisDeadZone ||
                Mathf.Abs(Input.GetJoyAxis(device, JoyAxis.LeftY)) > GamepadAxisDeadZone)
            {
                return device;
            }
        }

        return -1;
    }

    public void HandleConnectionChange(long device, bool connected)
    {
        if (!connected)
        {
            if (_currentDevice == InputDeviceType.Gamepad && _activeGamepad == (int)device)
            {
                _activeGamepad = -1;
                SetDevice(InputDeviceType.KeyboardMouse);
            }
            return;
        }

        _activeGamepad = (int)device;
    }
}