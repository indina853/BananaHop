using System;
using Godot;

namespace BabyMonkey;

public sealed class UiContext
{
    public AssetManager Assets { get; set; }
    public InputBindingConfig Config { get; set; }
    public GameSession Session { get; set; }
    public Hero Hero { get; set; }
    public Vector2 ViewportSize { get; set; }
    public Rect2 SafeRect { get; set; }
    public float UiScale { get; set; }
    public float DeltaTime { get; set; }
    public GameState CurrentState { get; set; }
    public Vector2 PointerPosition { get; set; }

    public InputDeviceType ActiveDevice { get; set; } = InputDeviceType.KeyboardMouse;
    public InputDeviceTracker DeviceTracker { get; set; }

    public bool HybridTouchOverlay =>
        ActiveDevice == InputDeviceType.Touch ||
        (DeviceTracker != null && DeviceTracker.HasTouchscreen);

    public Action StartGame { get; set; }
    public Action OpenMenu { get; set; }
    public Action OpenStore { get; set; }
    public Action OpenSettings { get; set; }
    public Action OpenHelp { get; set; }
    public Action OpenCredits { get; set; }
    public Action<GameState> OpenGraphicsSettings { get; set; }
    public Action ResumeGame { get; set; }
    public Action PauseGame { get; set; }
    public Action HandleWingsAction { get; set; }
    public Action ToggleSoundMuted { get; set; }
    public Action ToggleTutorial { get; set; }
    public Action StartKeyCapture { get; set; }
    public Action SaveGameData { get; set; }
}
