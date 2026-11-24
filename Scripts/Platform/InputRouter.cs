using Godot;

namespace BabyMonkey;

public sealed class InputRouter
{
    private bool _wasJumpDown;
    private bool _wasMonkeyJumpDown;
    private bool _wasPigJumpDown;

    public bool JumpJustPressed { get; private set; }
    public bool JumpJustReleased { get; private set; }
    public bool IsJumpDown { get; private set; }

    public bool MonkeyJumpJustPressed { get; private set; }
    public bool MonkeyJumpJustReleased { get; private set; }

    public bool PigJumpJustPressed { get; private set; }
    public bool PigJumpJustReleased { get; private set; }

    public void Reset()
    {
        _wasJumpDown = false;
        _wasMonkeyJumpDown = false;
        _wasPigJumpDown = false;
        JumpJustPressed = false;
        JumpJustReleased = false;
        IsJumpDown = false;
        MonkeyJumpJustPressed = false;
        MonkeyJumpJustReleased = false;
        PigJumpJustPressed = false;
        PigJumpJustReleased = false;
    }

    public void Poll(InputBindingConfig config)
    {
        bool currentJumpDown = false;
        if (config != null)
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

        JumpJustPressed = currentJumpDown && !_wasJumpDown;
        JumpJustReleased = !currentJumpDown && _wasJumpDown;
        IsJumpDown = currentJumpDown;
        _wasJumpDown = currentJumpDown;

        bool currentMonkeyDown = Input.IsKeyPressed(Key.A) || Input.IsKeyPressed(Key.Left);
        MonkeyJumpJustPressed = currentMonkeyDown && !_wasMonkeyJumpDown;
        MonkeyJumpJustReleased = !currentMonkeyDown && _wasMonkeyJumpDown;
        _wasMonkeyJumpDown = currentMonkeyDown;

        bool currentPigDown = Input.IsKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right);
        PigJumpJustPressed = currentPigDown && !_wasPigJumpDown;
        PigJumpJustReleased = !currentPigDown && _wasPigJumpDown;
        _wasPigJumpDown = currentPigDown;
    }
}
