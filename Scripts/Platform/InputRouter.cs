using System.Collections.Generic;
using Godot;

namespace BabyMonkey;

public sealed class InputRouter
{
    private const int MaxTouchSlots = 8;
    private const float StickDeadzone = 0.5f;

    private readonly int[] _touchIds = new int[MaxTouchSlots];
    private readonly bool[] _touchIsMonkey = new bool[MaxTouchSlots];
    private readonly bool[] _touchActive = new bool[MaxTouchSlots];
    private readonly List<int> _joypadIds = new List<int>(4);

    private bool _wasJumpDown;
    private bool _wasMonkeyJumpDown;
    private bool _wasPigJumpDown;

    private bool _latchedSmartPress;
    private bool _latchedSmartRelease;
    private bool _latchedMonkeyPress;
    private bool _latchedMonkeyRelease;
    private bool _latchedPigPress;
    private bool _latchedPigRelease;

    private bool _mouseLeftDown;
    private bool _mouseRightDown;
    private bool _deferSmartRelease;
    private bool _deferMonkeyRelease;
    private bool _deferPigRelease;

    public bool JumpJustPressed { get; private set; }
    public bool JumpJustReleased { get; private set; }
    public bool IsJumpDown { get; private set; }

    public bool MonkeyJumpJustPressed { get; private set; }
    public bool MonkeyJumpJustReleased { get; private set; }
    public bool IsMonkeyJumpDown { get; private set; }

    public bool PigJumpJustPressed { get; private set; }
    public bool PigJumpJustReleased { get; private set; }
    public bool IsPigJumpDown { get; private set; }

    public InputRouter()
    {
        for (int i = 0; i < MaxTouchSlots; i++)
        {
            _touchIds[i] = -1;
        }
        RefreshJoypads();
    }

    public void RefreshJoypads()
    {
        _joypadIds.Clear();
        Godot.Collections.Array<int> connected = Input.GetConnectedJoypads();
        for (int i = 0; i < connected.Count; i++)
        {
            _joypadIds.Add(connected[i]);
        }
        if (_joypadIds.Count == 0)
        {
            _joypadIds.Add(0);
        }
    }

    public void Reset()
    {
        _wasJumpDown = false;
        _wasMonkeyJumpDown = false;
        _wasPigJumpDown = false;

        _latchedSmartPress = false;
        _latchedSmartRelease = false;
        _latchedMonkeyPress = false;
        _latchedMonkeyRelease = false;
        _latchedPigPress = false;
        _latchedPigRelease = false;

        _mouseLeftDown = false;
        _mouseRightDown = false;
        _deferSmartRelease = false;
        _deferMonkeyRelease = false;
        _deferPigRelease = false;

        for (int i = 0; i < MaxTouchSlots; i++)
        {
            _touchIds[i] = -1;
            _touchActive[i] = false;
            _touchIsMonkey[i] = false;
        }

        JumpJustPressed = false;
        JumpJustReleased = false;
        IsJumpDown = false;

        MonkeyJumpJustPressed = false;
        MonkeyJumpJustReleased = false;
        IsMonkeyJumpDown = false;

        PigJumpJustPressed = false;
        PigJumpJustReleased = false;
        IsPigJumpDown = false;
    }

    public void NotifyKey(Key keycode, bool pressed, InputBindingConfig config)
    {
        bool isSmart = config != null ? config.IsJumpKey(keycode) : (keycode == Key.Space || keycode == Key.Up || keycode == Key.W);
        bool isMonkey = config != null ? config.IsMonkeyJumpKey(keycode) : (keycode == Key.A || keycode == Key.Left);
        bool isPig = config != null ? config.IsPigJumpKey(keycode) : (keycode == Key.D || keycode == Key.Right || keycode == Key.Down);

        if (isSmart)
        {
            if (pressed)
            {
                _latchedSmartPress = true;
            }
            else
            {
                _latchedSmartRelease = true;
            }
        }

        if (isMonkey)
        {
            if (pressed)
            {
                _latchedMonkeyPress = true;
            }
            else
            {
                _latchedMonkeyRelease = true;
            }
        }

        if (isPig)
        {
            if (pressed)
            {
                _latchedPigPress = true;
            }
            else
            {
                _latchedPigRelease = true;
            }
        }
    }

    public void NotifyMouseButton(MouseButton button, bool pressed)
    {
        if (button == MouseButton.Left)
        {
            if (pressed)
            {
                _mouseLeftDown = true;
                _latchedSmartPress = true;
            }
            else if (_mouseLeftDown)
            {
                _mouseLeftDown = false;
                _latchedSmartRelease = true;
            }
        }
        else if (button == MouseButton.Right)
        {
            if (pressed)
            {
                _mouseRightDown = true;
                _latchedPigPress = true;
            }
            else if (_mouseRightDown)
            {
                _mouseRightDown = false;
                _latchedPigRelease = true;
            }
        }
    }

    public void NotifyTouch(int index, bool pressed, bool isLeftHalf)
    {
        if (pressed)
        {
            int freeSlot = -1;
            for (int i = 0; i < MaxTouchSlots; i++)
            {
                if (_touchActive[i] && _touchIds[i] == index)
                {
                    freeSlot = i;
                    break;
                }
                if (!_touchActive[i] && freeSlot < 0)
                {
                    freeSlot = i;
                }
            }

            if (freeSlot >= 0)
            {
                _touchIds[freeSlot] = index;
                _touchActive[freeSlot] = true;
                _touchIsMonkey[freeSlot] = isLeftHalf;
            }

            if (isLeftHalf)
            {
                _latchedMonkeyPress = true;
            }
            else
            {
                _latchedPigPress = true;
            }
        }
        else
        {
            bool wasMonkey = false;
            bool found = false;
            for (int i = 0; i < MaxTouchSlots; i++)
            {
                if (_touchActive[i] && _touchIds[i] == index)
                {
                    wasMonkey = _touchIsMonkey[i];
                    _touchActive[i] = false;
                    _touchIds[i] = -1;
                    found = true;
                    break;
                }
            }

            if (found)
            {
                if (wasMonkey)
                {
                    _latchedMonkeyRelease = true;
                }
                else
                {
                    _latchedPigRelease = true;
                }
            }
        }
    }

    public void Poll(InputBindingConfig config)
    {
        bool currentJumpDown = _mouseLeftDown;
        bool currentMonkeyDown = false;
        bool currentPigDown = _mouseRightDown;

        for (int i = 0; i < MaxTouchSlots; i++)
        {
            if (_touchActive[i])
            {
                if (_touchIsMonkey[i])
                {
                    currentMonkeyDown = true;
                }
                else
                {
                    currentPigDown = true;
                }
            }
        }

        if (config != null)
        {
            if (!currentJumpDown)
            {
                if (Input.IsKeyPressed(config.PrimaryJumpKey))
                {
                    currentJumpDown = true;
                }
                else
                {
                    for (int i = 0; i < config.AlternateJumpKeys.Count; i++)
                    {
                        if (Input.IsKeyPressed(config.AlternateJumpKeys[i]))
                        {
                            currentJumpDown = true;
                            break;
                        }
                    }
                }
            }

            if (!currentMonkeyDown)
            {
                if (Input.IsKeyPressed(config.MonkeyJumpKey) || Input.IsKeyPressed(Key.Left))
                {
                    currentMonkeyDown = true;
                }
            }

            if (!currentPigDown)
            {
                if (Input.IsKeyPressed(config.PigJumpKey) || Input.IsKeyPressed(Key.Right) || Input.IsKeyPressed(Key.Down))
                {
                    currentPigDown = true;
                }
            }

            for (int j = 0; j < _joypadIds.Count; j++)
            {
                int joyId = _joypadIds[j];
                if (!currentJumpDown &&
                    (Input.IsJoyButtonPressed(joyId, config.JumpJoyButton) ||
                     Input.IsJoyButtonPressed(joyId, JoyButton.DpadUp) ||
                     Input.GetJoyAxis(joyId, JoyAxis.TriggerRight) > StickDeadzone ||
                     Input.GetJoyAxis(joyId, JoyAxis.LeftY) < -StickDeadzone))
                {
                    currentJumpDown = true;
                }

                if (!currentMonkeyDown &&
                    (Input.IsJoyButtonPressed(joyId, config.MonkeyJoyButton) ||
                     Input.IsJoyButtonPressed(joyId, JoyButton.LeftShoulder) ||
                     Input.IsJoyButtonPressed(joyId, JoyButton.DpadLeft) ||
                     Input.GetJoyAxis(joyId, JoyAxis.TriggerLeft) > StickDeadzone ||
                     Input.GetJoyAxis(joyId, JoyAxis.LeftX) < -StickDeadzone))
                {
                    currentMonkeyDown = true;
                }

                if (!currentPigDown &&
                    (Input.IsJoyButtonPressed(joyId, config.PigJoyButton) ||
                     Input.IsJoyButtonPressed(joyId, JoyButton.RightShoulder) ||
                     Input.IsJoyButtonPressed(joyId, JoyButton.DpadRight) ||
                     Input.IsJoyButtonPressed(joyId, JoyButton.DpadDown) ||
                     Input.GetJoyAxis(joyId, JoyAxis.LeftX) > StickDeadzone))
                {
                    currentPigDown = true;
                }
            }
        }
        else
        {
            currentJumpDown = currentJumpDown || Input.IsKeyPressed(Key.Space) || Input.IsKeyPressed(Key.Up) || Input.IsKeyPressed(Key.W);
            currentMonkeyDown = currentMonkeyDown || Input.IsKeyPressed(Key.A) || Input.IsKeyPressed(Key.Left);
            currentPigDown = currentPigDown || Input.IsKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right) || Input.IsKeyPressed(Key.Down);

            for (int j = 0; j < _joypadIds.Count; j++)
            {
                int joyId = _joypadIds[j];
                currentJumpDown = currentJumpDown || Input.IsJoyButtonPressed(joyId, JoyButton.A) || Input.IsJoyButtonPressed(joyId, JoyButton.DpadUp) || Input.GetJoyAxis(joyId, JoyAxis.TriggerRight) > StickDeadzone;
                currentMonkeyDown = currentMonkeyDown || Input.IsJoyButtonPressed(joyId, JoyButton.X) || Input.IsJoyButtonPressed(joyId, JoyButton.LeftShoulder) || Input.IsJoyButtonPressed(joyId, JoyButton.DpadLeft) || Input.GetJoyAxis(joyId, JoyAxis.TriggerLeft) > StickDeadzone;
                currentPigDown = currentPigDown || Input.IsJoyButtonPressed(joyId, JoyButton.B) || Input.IsJoyButtonPressed(joyId, JoyButton.RightShoulder) || Input.IsJoyButtonPressed(joyId, JoyButton.DpadRight);
            }
        }

        bool smartPressedThisTick = _latchedSmartPress || (currentJumpDown && !_wasJumpDown);
        bool smartReleasedThisTick = !smartPressedThisTick && (_deferSmartRelease || _latchedSmartRelease || (!currentJumpDown && _wasJumpDown));
        _deferSmartRelease = smartPressedThisTick && (_latchedSmartRelease || !currentJumpDown);

        JumpJustPressed = smartPressedThisTick;
        JumpJustReleased = smartReleasedThisTick;
        IsJumpDown = currentJumpDown || smartPressedThisTick;
        _wasJumpDown = currentJumpDown;
        _latchedSmartPress = false;
        _latchedSmartRelease = false;

        bool monkeyPressedThisTick = _latchedMonkeyPress || (currentMonkeyDown && !_wasMonkeyJumpDown);
        bool monkeyReleasedThisTick = !monkeyPressedThisTick && (_deferMonkeyRelease || _latchedMonkeyRelease || (!currentMonkeyDown && _wasMonkeyJumpDown));
        _deferMonkeyRelease = monkeyPressedThisTick && (_latchedMonkeyRelease || !currentMonkeyDown);

        MonkeyJumpJustPressed = monkeyPressedThisTick;
        MonkeyJumpJustReleased = monkeyReleasedThisTick;
        IsMonkeyJumpDown = currentMonkeyDown || monkeyPressedThisTick;
        _wasMonkeyJumpDown = currentMonkeyDown;
        _latchedMonkeyPress = false;
        _latchedMonkeyRelease = false;

        bool pigPressedThisTick = _latchedPigPress || (currentPigDown && !_wasPigJumpDown);
        bool pigReleasedThisTick = !pigPressedThisTick && (_deferPigRelease || _latchedPigRelease || (!currentPigDown && _wasPigJumpDown));
        _deferPigRelease = pigPressedThisTick && (_latchedPigRelease || !currentPigDown);

        PigJumpJustPressed = pigPressedThisTick;
        PigJumpJustReleased = pigReleasedThisTick;
        IsPigJumpDown = currentPigDown || pigPressedThisTick;
        _wasPigJumpDown = currentPigDown;
        _latchedPigPress = false;
        _latchedPigRelease = false;
    }
}
