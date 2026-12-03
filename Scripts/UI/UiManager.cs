using Godot;

namespace BabyMonkey;

public sealed class UiManager
{
    private readonly MainMenuScreen _mainMenu = new MainMenuScreen();
    private readonly StoreScreen _store = new StoreScreen();
    private readonly SettingsScreen _settings = new SettingsScreen();
    private readonly HelpCreditsScreen _helpCredits = new HelpCreditsScreen();
    private readonly PauseGameOverScreen _pauseGameOver = new PauseGameOverScreen();
    private readonly HudOverlay _hud = new HudOverlay();

    private readonly UiContext _context = new UiContext();
    private IUiScreen _currentScreen;

    public UiContext Context => _context;

    public UiManager(
        AssetManager assets,
        InputBindingConfig config,
        GameSession session,
        Hero hero,
        InputDeviceTracker tracker = null)
    {
        _context.Assets = assets;
        _context.Config = config;
        _context.Session = session;
        _context.Hero = hero;
        _context.DeviceTracker = tracker;
        if (tracker != null)
        {
            _context.ActiveDevice = tracker.CurrentDevice;
        }
    }

    public void SetState(GameState state)
    {
        _context.CurrentState = state;
        IUiScreen nextScreen;

        switch (state)
        {
            case GameState.Menu:
                nextScreen = _mainMenu;
                break;
            case GameState.Store:
                nextScreen = _store;
                break;
            case GameState.Settings:
                _settings.SetView(SettingsView.Original);
                nextScreen = _settings;
                break;
            case GameState.GraphicsSettings:
                _settings.SetView(SettingsView.Graphics);
                nextScreen = _settings;
                break;
            case GameState.Help:
                _helpCredits.SetMode(HelpCreditsMode.Help);
                nextScreen = _helpCredits;
                break;
            case GameState.Credits:
                _helpCredits.SetMode(HelpCreditsMode.Credits);
                nextScreen = _helpCredits;
                break;
            case GameState.Paused:
                _pauseGameOver.SetMode(PauseGameOverMode.Paused);
                nextScreen = _pauseGameOver;
                break;
            case GameState.GameOver:
                _pauseGameOver.SetMode(PauseGameOverMode.GameOver);
                nextScreen = _pauseGameOver;
                break;
            default:
                nextScreen = null;
                break;
        }

        if (_currentScreen != nextScreen)
        {
            _currentScreen?.Exit(_context);
            _currentScreen = nextScreen;
            _currentScreen?.Enter(_context);
        }
    }

    public void Update(float delta, Vector2 viewportSize, Rect2 safeRect, Vector2 pointerPosition)
    {
        if (_context.DeviceTracker != null)
        {
            _context.DeviceTracker.PollActiveDevices();
            _context.ActiveDevice = _context.DeviceTracker.CurrentDevice;
        }

        _context.DeltaTime = delta;
        _context.ViewportSize = viewportSize;
        _context.SafeRect = safeRect;
        _context.UiScale = UiMetrics.Scale(viewportSize.X, viewportSize.Y);
        _context.PointerPosition = pointerPosition;

        _currentScreen?.Update(delta, _context);
        if (_context.CurrentState == GameState.Playing || _context.CurrentState == GameState.Paused)
        {
            _hud.Update(delta, _context);
        }
    }

    public void HandleInput(VirtualInputManager input)
    {
        if (_context.DeviceTracker != null)
        {
            _context.ActiveDevice = _context.DeviceTracker.CurrentDevice;
        }

        if (_context.CurrentState == GameState.Playing)
        {
            _hud.HandleInput(input, _context);
        }
        else
        {
            _currentScreen?.HandleInput(input, _context);
        }
    }

    public void DrawSprites(CanvasItem canvas)
    {
        if (_context.DeviceTracker != null)
        {
            _context.DeviceTracker.PollActiveDevices();
            _context.ActiveDevice = _context.DeviceTracker.CurrentDevice;
        }

        if (_context.CurrentState == GameState.Playing || _context.CurrentState == GameState.Paused)
        {
            _hud.DrawSprites(canvas, _context);
        }
        _currentScreen?.DrawSprites(canvas, _context);
    }

    public void DrawText(CanvasItem canvas)
    {
        if (_context.DeviceTracker != null)
        {
            _context.DeviceTracker.PollActiveDevices();
            _context.ActiveDevice = _context.DeviceTracker.CurrentDevice;
        }

        if (_context.CurrentState == GameState.Playing || _context.CurrentState == GameState.Paused)
        {
            _hud.DrawText(canvas, _context);
        }
        _currentScreen?.DrawText(canvas, _context);
    }
}
