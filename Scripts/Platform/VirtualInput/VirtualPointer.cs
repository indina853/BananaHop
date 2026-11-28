using Godot;

namespace BabyMonkey;

public readonly struct VirtualPointer
{
    public readonly Vector2 Position;
    public readonly bool IsDown;
    public readonly bool JustPressed;
    public readonly bool JustReleased;
    public readonly bool IsRightDown;
    public readonly bool RightJustPressed;
    public readonly bool RightJustReleased;
    public readonly int PointerId;

    public VirtualPointer(
        Vector2 position,
        bool isDown,
        bool justPressed,
        bool justReleased,
        bool isRightDown,
        bool rightJustPressed,
        bool rightJustReleased,
        int pointerId = 0)
    {
        Position = position;
        IsDown = isDown;
        JustPressed = justPressed;
        JustReleased = justReleased;
        IsRightDown = isRightDown;
        RightJustPressed = rightJustPressed;
        RightJustReleased = rightJustReleased;
        PointerId = pointerId;
    }

    public static VirtualPointer None => new VirtualPointer(Vector2.Zero, false, false, false, false, false, false, -1);
}
