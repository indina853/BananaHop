using System;
using System.Collections.Generic;
using Godot;

namespace BabyMonkey;

public sealed class VirtualInputManager
{
    private const int MaxTouchSlots = 8;
    private const float StickDeadzone = 0.5f;

    private readonly int[] _touchIds = new int[MaxTouchSlots];
    private readonly bool[] _touchActive = new bool[MaxTouchSlots];
    private readonly bool[] _touchIsMonkey = new bool[MaxTouchSlots];
    private readonly Vector2[] _touchPositions = new Vector2[MaxTouchSlots];
    private readonly List<int> _joypadIds = new List<int>(4);

    private readonly bool[] _actionDown = new bool[32];
    private readonly bool[] _actionJustPressed = new bool[32];
    private readonly bool[] _actionJustReleased = new bool[32];
    private readonly bool[] _actionLatchedPress = new bool[32];
    private readonly bool[] _actionLatchedRelease = new bool[32];
    private readonly bool[] _actionPrevDown = new bool[32];

    private Vector2 _pointerPosition;
    private bool _pointerDown;
    private bool _pointerJustPressed;
    private bool _pointerJustReleased;
    private bool _pointerRightDown;
    private bool _pointerRightJustPressed;
    private bool _pointerRightJustReleased;

    public VirtualPointer Pointer => new VirtualPointer(
        _pointerPosition,
        _pointerDown,
        _pointerJustPressed,
        _pointerJustReleased,
        _pointerRightDown,
        _pointerRightJustPressed,
        _pointerRightJustReleased,
        0);

    public VirtualInputManager()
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

    public void SetPointerPosition(Vector2 localPosition)
    {
        _pointerPosition = localPosition;
    }

    public void Reset()
    {
        Array.Clear(_actionDown, 0, _actionDown.Length);
        Array.Clear(_actionJustPressed, 0, _actionJustPressed.Length);
        Array.Clear(_actionJustReleased, 0, _actionJustReleased.Length);
        Array.Clear(_actionLatchedPress, 0, _actionLatchedPress.Length);
        Array.Clear(_actionLatchedRelease, 0, _actionLatchedRelease.Length);
        Array.Clear(_actionPrevDown, 0, _actionPrevDown.Length);

        _pointerDown = false;
        _pointerJustPressed = false;
        _pointerJustReleased = false;
        _pointerRightDown = false;
        _pointerRightJustPressed = false;
        _pointerRightJustReleased = false;

        for (int i = 0; i < MaxTouchSlots; i++)
        {
            _touchIds[i] = -1;
            _touchActive[i] = false;
            _touchIsMonkey[i] = false;
            _touchPositions[i] = Vector2.Zero;
        }
    }

    public void ClearFrameDeltas()
    {
        _pointerJustPressed = false;
        _pointerJustReleased = false;
        _pointerRightJustPressed = false;
        _pointerRightJustReleased = false;

        for (int i = 0; i < _actionJustPressed.Length; i++)
        {
            _actionJustPressed[i] = false;
            _actionJustReleased[i] = false;
        }
    }

    public bool IsDown(VirtualAction action)
    {
        int idx = (int)action;
        return idx >= 0 && idx < _actionDown.Length && _actionDown[idx];
    }

    public bool JustPressed(VirtualAction action)
    {
        int idx = (int)action;
        return idx >= 0 && idx < _actionJustPressed.Length && _actionJustPressed[idx];
    }

    public bool JustReleased(VirtualAction action)
    {
        int idx = (int)action;
        return idx >= 0 && idx < _actionJustReleased.Length && _actionJustReleased[idx];
    }

    public void ProcessHardwareEvent(InputEvent @event, Vector2 localPosition, Vector2 viewportSize, InputBindingConfig config)
    {
        _pointerPosition = localPosition;

        if (@event is InputEventMouseButton mb)
        {
            if (mb.ButtonIndex == MouseButton.Left)
            {
                if (mb.Pressed)
                {
                    _pointerDown = true;
                    _pointerJustPressed = true;
                    _pointerJustReleased = false;
                    LatchPress(VirtualAction.Jump);
                }
                else
                {
                    _pointerDown = false;
                    _pointerJustPressed = false;
                    _pointerJustReleased = true;
                    LatchRelease(VirtualAction.Jump);
                }
            }
            else if (mb.ButtonIndex == MouseButton.Right)
            {
                if (mb.Pressed)
                {
                    _pointerRightDown = true;
                    _pointerRightJustPressed = true;
                    _pointerRightJustReleased = false;
                    LatchPress(VirtualAction.PigJump);
                }
                else
                {
                    _pointerRightDown = false;
                    _pointerRightJustPressed = false;
                    _pointerRightJustReleased = true;
                    LatchRelease(VirtualAction.PigJump);
                }
            }
        }
        else if (@event is InputEventScreenTouch touch)
        {
            bool isLeftHalf = localPosition.X < viewportSize.X * 0.5f;
            if (touch.Pressed)
            {
                int freeSlot = -1;
                for (int i = 0; i < MaxTouchSlots; i++)
                {
                    if (_touchActive[i] && _touchIds[i] == touch.Index)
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
                    _touchIds[freeSlot] = touch.Index;
                    _touchActive[freeSlot] = true;
                    _touchIsMonkey[freeSlot] = isLeftHalf;
                    _touchPositions[freeSlot] = localPosition;
                }

                _pointerDown = true;
                _pointerJustPressed = true;
                _pointerJustReleased = false;

                if (isLeftHalf)
                {
                    LatchPress(VirtualAction.MonkeyJump);
                }
                else
                {
                    LatchPress(VirtualAction.PigJump);
                }
            }
            else
            {
                bool wasMonkey = false;
                for (int i = 0; i < MaxTouchSlots; i++)
                {
                    if (_touchActive[i] && _touchIds[i] == touch.Index)
                    {
                        wasMonkey = _touchIsMonkey[i];
                        _touchActive[i] = false;
                        _touchIds[i] = -1;
                        break;
                    }
                }

                _pointerDown = false;
                _pointerJustPressed = false;
                _pointerJustReleased = true;

                if (wasMonkey)
                {
                    LatchRelease(VirtualAction.MonkeyJump);
                }
                else
                {
                    LatchRelease(VirtualAction.PigJump);
                }
            }
        }
        else if (@event is InputEventScreenDrag drag)
        {
            for (int i = 0; i < MaxTouchSlots; i++)
            {
                if (_touchActive[i] && _touchIds[i] == drag.Index)
                {
                    _touchPositions[i] = localPosition;
                    break;
                }
            }
        }
        else if (@event is InputEventKey keyEvent)
        {
            HandleKeyEvent(keyEvent.Keycode, keyEvent.Pressed, config);
        }
    }

    private void HandleKeyEvent(Key key, bool pressed, InputBindingConfig config)
    {
        if (key == Key.Escape)
        {
            if (pressed) LatchPress(VirtualAction.Pause);
            else LatchRelease(VirtualAction.Pause);

            if (pressed) LatchPress(VirtualAction.Cancel);
            else LatchRelease(VirtualAction.Cancel);
        }

        if (key == Key.Enter || key == Key.KpEnter || key == Key.Space)
        {
            if (pressed) LatchPress(VirtualAction.Confirm);
            else LatchRelease(VirtualAction.Confirm);
        }

        if (key == Key.Up || key == Key.W)
        {
            if (pressed) LatchPress(VirtualAction.NavigateUp);
            else LatchRelease(VirtualAction.NavigateUp);
        }

        if (key == Key.Down || key == Key.S)
        {
            if (pressed) LatchPress(VirtualAction.NavigateDown);
            else LatchRelease(VirtualAction.NavigateDown);
        }

        if (key == Key.Left || key == Key.A)
        {
            if (pressed) LatchPress(VirtualAction.NavigateLeft);
            else LatchRelease(VirtualAction.NavigateLeft);
        }

        if (key == Key.Right || key == Key.D)
        {
            if (pressed) LatchPress(VirtualAction.NavigateRight);
            else LatchRelease(VirtualAction.NavigateRight);
        }

        if (key == Key.Q)
        {
            if (pressed) LatchPress(VirtualAction.TabPrevious);
            else LatchRelease(VirtualAction.TabPrevious);
        }

        if (key == Key.E || key == Key.Tab)
        {
            if (pressed) LatchPress(VirtualAction.TabNext);
            else LatchRelease(VirtualAction.TabNext);
        }

        if (key == Key.T || key == Key.R)
        {
            if (pressed) LatchPress(VirtualAction.ActionAuxiliary);
            else LatchRelease(VirtualAction.ActionAuxiliary);
        }

        bool isSmart = config != null ? config.IsJumpKey(key) : (key == Key.Space || key == Key.Up || key == Key.W);
        bool isMonkey = config != null ? config.IsMonkeyJumpKey(key) : (key == Key.A || key == Key.Left);
        bool isPig = config != null ? config.IsPigJumpKey(key) : (key == Key.D || key == Key.Right || key == Key.Down);

        if (isSmart)
        {
            if (pressed) LatchPress(VirtualAction.Jump);
            else LatchRelease(VirtualAction.Jump);
        }

        if (isMonkey)
        {
            if (pressed) LatchPress(VirtualAction.MonkeyJump);
            else LatchRelease(VirtualAction.MonkeyJump);
        }

        if (isPig)
        {
            if (pressed) LatchPress(VirtualAction.PigJump);
            else LatchRelease(VirtualAction.PigJump);
        }
    }

    private void LatchPress(VirtualAction action)
    {
        int idx = (int)action;
        if (idx >= 0 && idx < _actionLatchedPress.Length)
        {
            _actionLatchedPress[idx] = true;
            _actionDown[idx] = true;
            _actionJustPressed[idx] = true;
        }
    }

    private void LatchRelease(VirtualAction action)
    {
        int idx = (int)action;
        if (idx >= 0 && idx < _actionLatchedRelease.Length)
        {
            _actionLatchedRelease[idx] = true;
            _actionDown[idx] = false;
            _actionJustReleased[idx] = true;
        }
    }

    public void Poll(InputBindingConfig config)
    {
        bool anyTouchLeft = false;
        bool anyTouchRight = false;
        bool anyTouch = false;

        for (int i = 0; i < MaxTouchSlots; i++)
        {
            if (_touchActive[i])
            {
                anyTouch = true;
                if (_touchIsMonkey[i])
                {
                    anyTouchLeft = true;
                }
                else
                {
                    anyTouchRight = true;
                }
            }
        }

        bool rawJump = anyTouch || _pointerDown;
        bool rawMonkey = anyTouchLeft;
        bool rawPig = anyTouchRight || _pointerRightDown;

        if (config != null)
        {
            if (!rawJump && (Input.IsKeyPressed(config.PrimaryJumpKey) || CheckAlternateJumpKeys(config)))
            {
                rawJump = true;
            }

            if (!rawMonkey && (Input.IsKeyPressed(config.MonkeyJumpKey) || Input.IsKeyPressed(Key.Left)))
            {
                rawMonkey = true;
            }

            if (!rawPig && (Input.IsKeyPressed(config.PigJumpKey) || Input.IsKeyPressed(Key.Right) || Input.IsKeyPressed(Key.Down)))
            {
                rawPig = true;
            }

            for (int j = 0; j < _joypadIds.Count; j++)
            {
                int joyId = _joypadIds[j];
                if (!rawJump && (Input.IsJoyButtonPressed(joyId, config.JumpJoyButton) ||
                                 Input.IsJoyButtonPressed(joyId, JoyButton.DpadUp) ||
                                 Input.GetJoyAxis(joyId, JoyAxis.TriggerRight) > StickDeadzone ||
                                 Input.GetJoyAxis(joyId, JoyAxis.LeftY) < -StickDeadzone))
                {
                    rawJump = true;
                }

                if (!rawMonkey && (Input.IsJoyButtonPressed(joyId, config.MonkeyJoyButton) ||
                                   Input.IsJoyButtonPressed(joyId, JoyButton.LeftShoulder) ||
                                   Input.IsJoyButtonPressed(joyId, JoyButton.DpadLeft) ||
                                   Input.GetJoyAxis(joyId, JoyAxis.TriggerLeft) > StickDeadzone ||
                                   Input.GetJoyAxis(joyId, JoyAxis.LeftX) < -StickDeadzone))
                {
                    rawMonkey = true;
                }

                if (!rawPig && (Input.IsJoyButtonPressed(joyId, config.PigJoyButton) ||
                                Input.IsJoyButtonPressed(joyId, JoyButton.RightShoulder) ||
                                Input.IsJoyButtonPressed(joyId, JoyButton.DpadRight) ||
                                Input.IsJoyButtonPressed(joyId, JoyButton.DpadDown) ||
                                Input.GetJoyAxis(joyId, JoyAxis.LeftX) > StickDeadzone))
                {
                    rawPig = true;
                }

                if (Input.IsJoyButtonPressed(joyId, JoyButton.DpadUp))
                {
                    LatchPress(VirtualAction.NavigateUp);
                }
                if (Input.IsJoyButtonPressed(joyId, JoyButton.DpadDown))
                {
                    LatchPress(VirtualAction.NavigateDown);
                }
                if (Input.IsJoyButtonPressed(joyId, JoyButton.DpadLeft))
                {
                    LatchPress(VirtualAction.NavigateLeft);
                }
                if (Input.IsJoyButtonPressed(joyId, JoyButton.DpadRight))
                {
                    LatchPress(VirtualAction.NavigateRight);
                }
                if (Input.IsJoyButtonPressed(joyId, config.JumpJoyButton))
                {
                    LatchPress(VirtualAction.Confirm);
                }
                if (Input.IsJoyButtonPressed(joyId, JoyButton.B) || Input.IsJoyButtonPressed(joyId, JoyButton.Back))
                {
                    LatchPress(VirtualAction.Cancel);
                }
            }
        }
        else
        {
            rawJump = rawJump || Input.IsKeyPressed(Key.Space) || Input.IsKeyPressed(Key.Up) || Input.IsKeyPressed(Key.W);
            rawMonkey = rawMonkey || Input.IsKeyPressed(Key.A) || Input.IsKeyPressed(Key.Left);
            rawPig = rawPig || Input.IsKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right) || Input.IsKeyPressed(Key.Down);
        }

        SetActionRaw(VirtualAction.Jump, rawJump);
        SetActionRaw(VirtualAction.MonkeyJump, rawMonkey);
        SetActionRaw(VirtualAction.PigJump, rawPig);

        for (int i = 0; i < _actionDown.Length; i++)
        {
            bool wasDown = _actionPrevDown[i];
            bool isDown = _actionDown[i];
            bool latchedP = _actionLatchedPress[i];
            bool latchedR = _actionLatchedRelease[i];

            bool pressed = latchedP || (isDown && !wasDown);
            bool released = !pressed && (latchedR || (!isDown && wasDown));

            if (pressed)
            {
                _actionJustPressed[i] = true;
            }
            if (released)
            {
                _actionJustReleased[i] = true;
            }
            _actionDown[i] = isDown || pressed;
            _actionPrevDown[i] = _actionDown[i];

            _actionLatchedPress[i] = false;
            _actionLatchedRelease[i] = false;
        }
    }

    private void SetActionRaw(VirtualAction action, bool down)
    {
        int idx = (int)action;
        if (idx >= 0 && idx < _actionDown.Length)
        {
            _actionDown[idx] = down;
        }
    }

    private static bool CheckAlternateJumpKeys(InputBindingConfig config)
    {
        for (int i = 0; i < config.AlternateJumpKeys.Count; i++)
        {
            if (Input.IsKeyPressed(config.AlternateJumpKeys[i]))
            {
                return true;
            }
        }
        return false;
    }
}
