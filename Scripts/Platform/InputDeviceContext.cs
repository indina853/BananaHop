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
    private string _gamepadName = "";
    private GamepadFamily _detectedGamepadFamily = GamepadFamily.Generic;

    public InputDeviceType CurrentDevice => _currentDevice;
    public string CurrentDeviceName => _currentDeviceName;
    public int ProfileVersion => _profileVersion;
    public int ActiveGamepad => _activeGamepad;
    public bool HasTouchscreen => EnsureTouchProfiled();

    public string GamepadName => _gamepadName;

    public GamepadFamily DetectedGamepadFamily => _detectedGamepadFamily;

    public GamepadFamily ResolveGamepadFamily(InputBindingConfig config = null)
    {
        if (config != null && config.GamepadProfile != GamepadFamily.Auto)
        {
            return config.GamepadProfile;
        }

        return _detectedGamepadFamily == GamepadFamily.Auto ? GamepadFamily.Generic : _detectedGamepadFamily;
    }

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

        if (deviceIndex >= 0)
        {
            string name = Input.GetJoyName(deviceIndex);
            if (!string.IsNullOrWhiteSpace(name))
            {
                _gamepadName = name;
                _detectedGamepadFamily = GamepadProfiles.Detect(name);
            }
        }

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

        int gamepad = FindActiveGamepad();
        if (gamepad >= 0)
        {
            SetGamepad(gamepad);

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
                Input.IsJoyButtonPressed(device, JoyButton.LeftShoulder) ||
                Input.IsJoyButtonPressed(device, JoyButton.RightShoulder) ||
                Input.IsJoyButtonPressed(device, JoyButton.DpadUp) ||
                Input.IsJoyButtonPressed(device, JoyButton.DpadDown) ||
                Input.IsJoyButtonPressed(device, JoyButton.DpadLeft) ||
                Input.IsJoyButtonPressed(device, JoyButton.DpadRight))
            {
                return device;
            }

            if (Mathf.Abs(Input.GetJoyAxis(device, JoyAxis.LeftX)) > GamepadAxisDeadZone ||
                Mathf.Abs(Input.GetJoyAxis(device, JoyAxis.LeftY)) > GamepadAxisDeadZone ||
                Mathf.Abs(Input.GetJoyAxis(device, JoyAxis.RightX)) > GamepadAxisDeadZone ||
                Mathf.Abs(Input.GetJoyAxis(device, JoyAxis.RightY)) > GamepadAxisDeadZone ||
                Input.GetJoyAxis(device, JoyAxis.TriggerLeft) > GamepadAxisDeadZone ||
                Input.GetJoyAxis(device, JoyAxis.TriggerRight) > GamepadAxisDeadZone)
            {
                return device;
            }
        }

        return -1;
    }

    public void RefreshConnectedGamepad()
    {
        int device = -1;
        for (int i = 0; i < MaxGamepadProbe; i++)
        {
            string candidateName = Input.GetJoyName(i);
            if (!string.IsNullOrWhiteSpace(candidateName))
            {
                device = i;
                break;
            }
        }

        if (device < 0)
        {
            _gamepadName = "";
            _detectedGamepadFamily = GamepadFamily.Generic;
            return;
        }

        string name = Input.GetJoyName(device);
        _gamepadName = name;
        _detectedGamepadFamily = GamepadProfiles.Detect(name);

        if (_activeGamepad < 0)
        {
            _activeGamepad = device;
        }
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