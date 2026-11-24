using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;

namespace BabyMonkey;

public enum GameState
{
    Loading,
    Menu,
    Playing,
    Paused,
    GameOver
}

public enum KeyCaptureState
{
    Idle,
    AwaitingKey,
    Confirmed,
    Cancelled
}

public partial class Main : Node2D
{
    private const float LogicalBaseWidth = 480.0f;
    private const float LogicalBaseHeight = 320.0f;
    private const float BaseGroundOffsetFromBottom = 80.0f;
    private const float BaseGroundY = 240.0f;
    private const float MouseHideDelay = 1.8f;

    private readonly DeterministicClock _clock = new DeterministicClock();
    private readonly Telemetry _telemetry = new Telemetry();
    private readonly MemoryAuditor _auditor = new MemoryAuditor();
    private readonly QualityProfile _quality = new QualityProfile();
    private readonly StateRollbackManager _rollback = new StateRollbackManager();
    private readonly DebugOverlay _debugOverlay = new DebugOverlay();
    private readonly SpatialGrid _spatialGrid = new SpatialGrid();
    private readonly List<LevelItem> _queryResults = new List<LevelItem>(32);
    private readonly InputBindingConfig _inputConfig = new InputBindingConfig();
    private readonly InputRouter _inputRouter = new InputRouter();
    private readonly GameSession _session = new GameSession();

    private CanvasDrawProxy _worldCanvas;
    private CanvasDrawProxy _uiSpriteCanvas;
    private CanvasDrawProxy _hudTextCanvas;

    private KeyCaptureState _captureState = KeyCaptureState.Idle;
    private float _captureFeedbackTimer = 0.0f;
    private Rect2 _keybindBtnRect;

    private IPlatformServices _platform;
    private SeasonType _season;

    private AssetManager _assetMgr;
    private LevelManager _levelMgr;
    private Hero _hero;

    private GameState _state = GameState.Loading;
    private float _loadingTimer = 0.0f;

    private float _bgXMountains = 0.0f;
    private float _bgXHills = 0.0f;
    private float _bgXTrees = 0.0f;
    private float _bgXGrass = 0.0f;

    private float _prevBgXMountains = 0.0f;
    private float _prevBgXHills = 0.0f;
    private float _prevBgXTrees = 0.0f;
    private float _prevBgXGrass = 0.0f;

    private float _menuAnimTimer = 0.0f;
    private int _menuAnimFrame = 0;

    private float _baseSpeed = 250.0f;
    private float _currentSpeed = 250.0f;

    private bool _smartControlledPig;
    private bool _smartControlledMonkey;

    private Rect2 _playBtnRect;
    private Rect2 _replayBtnRect;
    private Rect2 _mainMenuBtnRect;
    private Rect2 _pauseBtnRect;
    private Rect2 _resumeBtnRect;
    private Rect2 _restartPauseBtnRect;
    private Rect2 _quitPauseBtnRect;
    private Rect2 _buyWingsBtnRect;

    private float _mouseInactiveTimer = 0.0f;
    private Vector2 _mousePos = new Vector2(-1000.0f, -1000.0f);
    private bool _isMouseDown;
    private int _pauseMenuIndex;
    private bool _prevJoyUp;
    private bool _prevJoyDown;
    private bool _prevJoyConfirm;
    private bool _prevJoyCancel;
    private bool _prevJoyStart;

    private float _lastFrameDt = 0.016f;

    private int _cachedScore = -1;
    private int _cachedScoreFontSz = -1;
    private string _cachedScoreStr = "SCORE: 0";
    private Vector2 _cachedScoreSz;
    private int _cachedCoins = -1;
    private string _cachedCoinsStr = "0";
    private int _cachedStreak = -1;
    private int _cachedStreakFontSz = -1;
    private string _cachedStreakStr = "";
    private Vector2 _cachedStreakSz;
    private int _cachedHighScore = -1;
    private int _cachedHighScoreFontSz = -1;
    private string _cachedHighScoreStr = "";
    private Vector2 _cachedHighScoreSz;

    private int _cachedGoScore = -1;
    private string _cachedGoScoreStr = "0";
    private int _cachedGoCoins = -1;
    private string _cachedGoCoinsStr = "0";
    private int _cachedGoStreak = -1;
    private string _cachedGoStreakStr = "x0";
    private int _cachedGoWings = -1;
    private string _cachedGoWingsStr = "0";
    private int _cachedGoBest = -1;
    private int _cachedGoBestFontSz = -1;
    private string _cachedGoBestStr = "";
    private Vector2 _cachedGoBestSz;

    private string _cachedBindText = "";
    private KeyCaptureState _cachedBindState = (KeyCaptureState)(-1);
    private Key _cachedBindKey = Key.None;
    private string _cachedHintText = "";
    private Key _cachedHintKey = Key.None;

    private float _currentWorldScale = 3.375f;
    private float _currentLogicalW = 568.89f;
    private float _currentLogicalH = 320.0f;
    private float _currentGroundY = BaseGroundY;
    private float _currentVpW = 1920.0f;
    private float _currentVpH = 1080.0f;
    private Rect2 _currentSafeRect = new Rect2(24.0f, 20.0f, 1872.0f, 1040.0f);

    private readonly string _saveFilePath = "user://save_data.json";

    public override void _Ready()
    {
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Enabled);
        Engine.MaxFps = 0;
        Engine.PhysicsTicksPerSecond = 60;
        Engine.MaxPhysicsStepsPerFrame = 8;

        if (OS.IsDebugBuild())
        {
            ParserAuditor.RunAudit("res://assets", "docs/audit/parsers_report.txt");
        }

        _platform = new LocalPlatform();
        _platform.Authenticate(null);

        _season = SeasonalResolver.GetCurrentSeason();
        _inputConfig.Load();

        _assetMgr = new AssetManager(this);
        _levelMgr = new LevelManager(_assetMgr);
        _hero = new Hero(_assetMgr)
        {
            Season = _season
        };

        ShaderMaterial worldUpscaleMat = SpriteUpscaleMaterial.Create(0.55f);
        ShaderMaterial uiUpscaleMat = SpriteUpscaleMaterial.Create(0.45f);

        _worldCanvas = new CanvasDrawProxy
        {
            Name = "WorldCanvas",
            Material = worldUpscaleMat,
            TextureFilter = TextureFilterEnum.LinearWithMipmapsAnisotropic
        };
        _worldCanvas.SetDrawCallback(DrawWorldLayer);
        AddChild(_worldCanvas);

        _uiSpriteCanvas = new CanvasDrawProxy
        {
            Name = "UiSpriteCanvas",
            Material = uiUpscaleMat,
            TextureFilter = TextureFilterEnum.LinearWithMipmapsAnisotropic
        };
        _uiSpriteCanvas.SetDrawCallback(DrawUiSpriteLayer);
        AddChild(_uiSpriteCanvas);

        _hudTextCanvas = new CanvasDrawProxy
        {
            Name = "HudTextCanvas",
            TextureFilter = TextureFilterEnum.LinearWithMipmaps
        };
        _hudTextCanvas.SetDrawCallback(DrawHudTextLayer);
        AddChild(_hudTextCanvas);

        LoadSaveData();
        _state = GameState.Loading;
        _loadingTimer = 0.0f;

        GameLog.Info("Main", $"Initialized with Season: {_season}, Quality: {_quality.CurrentTier}");
    }

    private void LoadSaveData()
    {
        string globalSave = ProjectSettings.GlobalizePath(_saveFilePath);
        if (!File.Exists(globalSave))
        {
            return;
        }

        try
        {
            string json = File.ReadAllText(globalSave);
            using JsonDocument doc = JsonDocument.Parse(json);
            JsonElement root = doc.RootElement;
            int hs = 0;
            int tc = 0;
            int wings = 0;
            int streak = 0;

            if (root.TryGetProperty("high_score", out JsonElement hsEl) && hsEl.ValueKind == JsonValueKind.Number)
            {
                hs = hsEl.GetInt32();
            }
            if (root.TryGetProperty("total_coins", out JsonElement tcEl) && tcEl.ValueKind == JsonValueKind.Number)
            {
                tc = tcEl.GetInt32();
            }
            if (root.TryGetProperty("wings_count", out JsonElement wingsEl) && wingsEl.ValueKind == JsonValueKind.Number)
            {
                wings = wingsEl.GetInt32();
            }
            if (root.TryGetProperty("record_streak", out JsonElement streakEl) && streakEl.ValueKind == JsonValueKind.Number)
            {
                streak = streakEl.GetInt32();
            }

            _session.SetSavedStats(hs, tc, wings, streak);
        }
        catch (Exception ex)
        {
            GameLog.Warn("Main", $"LoadSaveData parse warning: {ex.Message}");
            string corruptBackup = globalSave + ".corrupt";
            try
            {
                File.Copy(globalSave, corruptBackup, true);
            }
            catch
            {
            }
        }
    }

    private void SaveGameData()
    {
        string globalSave = ProjectSettings.GlobalizePath(_saveFilePath);
        string tempPath = globalSave + ".tmp";
        try
        {
            var data = new
            {
                version = 2,
                high_score = _session.HighScore,
                total_coins = _session.TotalCoins,
                wings_count = _session.WingsCount,
                record_streak = _session.RecordStreak
            };
            string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
            string dir = Path.GetDirectoryName(globalSave);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, globalSave, true);
        }
        catch (Exception ex)
        {
            GameLog.Error("Main", $"SaveGameData error: {ex.Message}");
            if (File.Exists(tempPath))
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch
                {
                }
            }
        }
    }

    private void StartMenu()
    {
        _state = GameState.Menu;
        _captureState = KeyCaptureState.Idle;
        _captureFeedbackTimer = 0.0f;
        _smartControlledPig = false;
        _smartControlledMonkey = false;
        _inputRouter.Reset();
        _mouseInactiveTimer = 0.0f;
        if (Input.MouseMode != Input.MouseModeEnum.Visible)
        {
            Input.MouseMode = Input.MouseModeEnum.Visible;
        }
        _assetMgr.PlayMusic("BabyMonkeySynth.mp3", true);
    }

    private void StartGame()
    {
        _state = GameState.Playing;
        _captureState = KeyCaptureState.Idle;
        _captureFeedbackTimer = 0.0f;
        _smartControlledPig = false;
        _smartControlledMonkey = false;
        _inputRouter.Reset();
        _session.ResetRun();
        _currentSpeed = _baseSpeed;
        _mouseInactiveTimer = 0.0f;
        _clock.Reset();
        _rollback.Clear();
        _hero.GroundY = _currentGroundY;
        _levelMgr.GroundY = _currentGroundY;
        _hero.Reset();
        _levelMgr.Reset();
        _prevBgXMountains = _bgXMountains;
        _prevBgXHills = _bgXHills;
        _prevBgXTrees = _bgXTrees;
        _prevBgXGrass = _bgXGrass;
        _assetMgr.PlayMusic("BabyMonkeyLoopable.mp3", true);
    }

    private void TriggerGameOver()
    {
        _state = GameState.GameOver;
        _smartControlledPig = false;
        _smartControlledMonkey = false;
        _inputRouter.Reset();
        _mouseInactiveTimer = 0.0f;
        if (Input.MouseMode != Input.MouseModeEnum.Visible)
        {
            Input.MouseMode = Input.MouseModeEnum.Visible;
        }
        _session.EndRun();
        SaveGameData();
        _platform.SubmitScore("leaderboard_high_score", _session.HighScore, null);
        _assetMgr.StopMusic();
        _assetMgr.PlaySound("Baby Monkey Outro (v2).wav");
    }

    private static void SetWindowResolutionPreset(int width, int height)
    {
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        int screen = DisplayServer.WindowGetCurrentScreen();
        Rect2I usable = DisplayServer.ScreenGetUsableRect(screen);
        int targetW = width;
        int targetH = height;
        if (usable.Size.X > 0 && usable.Size.Y > 0)
        {
            if (targetW > usable.Size.X || targetH > usable.Size.Y)
            {
                float fit = Mathf.Min((float)usable.Size.X / targetW, (float)usable.Size.Y / targetH);
                targetW = Mathf.Max(640, Mathf.RoundToInt(targetW * fit));
                targetH = Mathf.Max(360, Mathf.RoundToInt(targetH * fit));
            }
            Vector2I pos = new Vector2I(
                usable.Position.X + (usable.Size.X - targetW) / 2,
                usable.Position.Y + (usable.Size.Y - targetH) / 2
            );
            DisplayServer.WindowSetSize(new Vector2I(targetW, targetH));
            DisplayServer.WindowSetPosition(pos);
        }
        else
        {
            DisplayServer.WindowSetSize(new Vector2I(targetW, targetH));
        }
    }

    private static void ToggleFullscreen()
    {
        DisplayServer.WindowMode mode = DisplayServer.WindowGetMode();
        if (mode == DisplayServer.WindowMode.Fullscreen || mode == DisplayServer.WindowMode.ExclusiveFullscreen)
        {
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        }
        else
        {
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
        }
    }

    public override void _Input(InputEvent @event)
    {
        Vector2 viewSize = GetViewportRect().Size;
        float viewW = viewSize.X;
        float viewH = viewSize.Y;

        if (@event is InputEventMouseMotion mouseMotion)
        {
            _mousePos = GetLocalMousePosition();
            if (mouseMotion.Relative.LengthSquared() > 2.0f)
            {
                _mouseInactiveTimer = 0.0f;
                if (Input.MouseMode != Input.MouseModeEnum.Visible)
                {
                    Input.MouseMode = Input.MouseModeEnum.Visible;
                }
            }
        }
        else if (@event is InputEventMouseButton mouseBtn)
        {
            _mousePos = GetLocalMousePosition();
            _isMouseDown = mouseBtn.Pressed;
            _mouseInactiveTimer = 0.0f;
            if (Input.MouseMode != Input.MouseModeEnum.Visible)
            {
                Input.MouseMode = Input.MouseModeEnum.Visible;
            }
        }

        if (@event is InputEventKey keyEvent && keyEvent.Pressed && !keyEvent.Echo)
        {
            if (_state == GameState.Playing)
            {
                _mouseInactiveTimer += 0.8f;
            }

            if (_state == GameState.Menu && _captureState == KeyCaptureState.AwaitingKey)
            {
                if (keyEvent.Keycode == Key.Escape)
                {
                    _captureState = KeyCaptureState.Cancelled;
                    _captureFeedbackTimer = 1.5f;
                }
                else if (keyEvent.Keycode != Key.F1 && keyEvent.Keycode != Key.F2 && keyEvent.Keycode != Key.F11 && keyEvent.Keycode != Key.None)
                {
                    _inputConfig.SetPrimaryJumpKey(keyEvent.Keycode);
                    _inputConfig.Save();
                    _captureState = KeyCaptureState.Confirmed;
                    _captureFeedbackTimer = 1.8f;
                }
                return;
            }

            if (keyEvent.Keycode == Key.F1)
            {
                _debugOverlay.Toggle();
            }
            else if (keyEvent.Keycode == Key.F2)
            {
                _season = (SeasonType)(((int)_season + 1) % 4);
                SeasonalResolver.OverrideSeason = _season;
                SeasonalResolver.UseOverride = true;
                _hero.Season = _season;
                GameLog.Info("Main", $"Switched season to {_season}");
            }
            else if (keyEvent.Keycode == Key.F11 || (keyEvent.Keycode == Key.Enter && keyEvent.AltPressed))
            {
                ToggleFullscreen();
            }
            else if (keyEvent.Keycode == Key.Key1)
            {
                SetWindowResolutionPreset(1280, 720);
            }
            else if (keyEvent.Keycode == Key.Key2)
            {
                SetWindowResolutionPreset(1920, 1080);
            }
            else if (keyEvent.Keycode == Key.Key3)
            {
                SetWindowResolutionPreset(2560, 1440);
            }
            else if (keyEvent.Keycode == Key.Key4)
            {
                SetWindowResolutionPreset(3840, 2160);
            }
            else if (_inputConfig.IsPauseKey(keyEvent.Keycode))
            {
                if (_state == GameState.Playing)
                {
                    _state = GameState.Paused;
                    _pauseMenuIndex = 0;
                    _inputRouter.Reset();
                    _assetMgr.StopMusic();
                }
                else if (_state == GameState.Paused)
                {
                    _state = GameState.Playing;
                    _inputRouter.Reset();
                    _assetMgr.PlayMusic("BabyMonkeyLoopable.mp3", true);
                }
                else if (_state == GameState.GameOver && keyEvent.Keycode == Key.Escape)
                {
                    StartMenu();
                }
            }
            else if (_state == GameState.Paused)
            {
                if (keyEvent.Keycode == Key.Up || keyEvent.Keycode == Key.W)
                {
                    _pauseMenuIndex = (_pauseMenuIndex + 2) % 3;
                }
                else if (keyEvent.Keycode == Key.Down || keyEvent.Keycode == Key.S)
                {
                    _pauseMenuIndex = (_pauseMenuIndex + 1) % 3;
                }
                else if (keyEvent.Keycode == Key.Space || keyEvent.Keycode == Key.Enter)
                {
                    ExecutePauseSelection();
                }
            }
            else if (_state == GameState.Menu)
            {
                if (keyEvent.Keycode == Key.K)
                {
                    _captureState = KeyCaptureState.AwaitingKey;
                    _captureFeedbackTimer = 0.0f;
                }
                else if (keyEvent.Keycode == Key.R)
                {
                    _inputConfig.ResetToDefaults();
                    _inputConfig.Save();
                    _captureState = KeyCaptureState.Confirmed;
                    _captureFeedbackTimer = 1.8f;
                }
                else if (keyEvent.Keycode == Key.Space || keyEvent.Keycode == Key.Enter)
                {
                    StartGame();
                }
            }
            else if (_state == GameState.Playing)
            {
                _inputRouter.NotifyKey(keyEvent.Keycode, true, _inputConfig);
            }
            else if (_state == GameState.GameOver)
            {
                if (keyEvent.Keycode == Key.Space || keyEvent.Keycode == Key.Enter || keyEvent.Keycode == Key.R)
                {
                    StartGame();
                }
                else if (keyEvent.Keycode == Key.M)
                {
                    StartMenu();
                }
            }
        }
        else if (@event is InputEventKey keyUpEvent && !keyUpEvent.Pressed)
        {
            if (_state == GameState.Playing)
            {
                _inputRouter.NotifyKey(keyUpEvent.Keycode, false, _inputConfig);
            }
        }
        else if (@event is InputEventMouseButton mouseEvent && mouseEvent.Pressed)
        {
            Vector2 m = GetLocalMousePosition();
            if (m.X >= 0 && m.X < viewW && m.Y >= 0 && m.Y < viewH)
            {
                if (mouseEvent.ButtonIndex == MouseButton.Left)
                {
                    if (_state == GameState.Menu)
                    {
                        if (_playBtnRect.HasPoint(m))
                        {
                            StartGame();
                        }
                        else if (_keybindBtnRect.HasPoint(m))
                        {
                            _captureState = KeyCaptureState.AwaitingKey;
                            _captureFeedbackTimer = 0.0f;
                        }
                    }
                    else if (_state == GameState.Playing)
                    {
                        if (_pauseBtnRect.HasPoint(m))
                        {
                            _state = GameState.Paused;
                            _pauseMenuIndex = 0;
                            _inputRouter.Reset();
                            _assetMgr.StopMusic();
                        }
                        else
                        {
                            _inputRouter.NotifyMouseButton(MouseButton.Left, true);
                        }
                    }
                    else if (_state == GameState.Paused)
                    {
                        if (_resumeBtnRect.HasPoint(m))
                        {
                            _state = GameState.Playing;
                            _inputRouter.Reset();
                            _assetMgr.PlayMusic("BabyMonkeyLoopable.mp3", true);
                        }
                        else if (_restartPauseBtnRect.HasPoint(m))
                        {
                            StartGame();
                        }
                        else if (_quitPauseBtnRect.HasPoint(m))
                        {
                            StartMenu();
                        }
                    }
                    else if (_state == GameState.GameOver)
                    {
                        if (_replayBtnRect.HasPoint(m))
                        {
                            StartGame();
                        }
                        else if (_mainMenuBtnRect.HasPoint(m))
                        {
                            StartMenu();
                        }
                        else if (_buyWingsBtnRect.HasPoint(m))
                        {
                            if (_session.TryBuyWings(50))
                            {
                                _assetMgr.PlaySound("coin.wav");
                                SaveGameData();
                            }
                        }
                    }
                }
                else if (mouseEvent.ButtonIndex == MouseButton.Right)
                {
                    if (_state == GameState.Playing)
                    {
                        _inputRouter.NotifyMouseButton(MouseButton.Right, true);
                    }
                }
            }
        }
        else if (@event is InputEventMouseButton mouseUpEvent && !mouseUpEvent.Pressed)
        {
            if (_state == GameState.Playing)
            {
                if (mouseUpEvent.ButtonIndex == MouseButton.Left || mouseUpEvent.ButtonIndex == MouseButton.Right)
                {
                    _inputRouter.NotifyMouseButton(mouseUpEvent.ButtonIndex, false);
                }
            }
        }
        else if (@event is InputEventScreenTouch touchEvent)
        {
            Vector2 tPos = GetCanvasTransform().AffineInverse() * touchEvent.Position;
            if (_state == GameState.Playing)
            {
                if (touchEvent.Pressed && _pauseBtnRect.HasPoint(tPos))
                {
                    _state = GameState.Paused;
                    _pauseMenuIndex = 0;
                    _inputRouter.Reset();
                    _assetMgr.StopMusic();
                }
                else
                {
                    _inputRouter.NotifyTouch(touchEvent.Index, touchEvent.Pressed, tPos.X < viewW * 0.5f);
                }
            }
            else if (touchEvent.Pressed)
            {
                if (_state == GameState.Menu && _playBtnRect.HasPoint(tPos))
                {
                    StartGame();
                }
                else if (_state == GameState.Paused)
                {
                    if (_resumeBtnRect.HasPoint(tPos))
                    {
                        _state = GameState.Playing;
                        _inputRouter.Reset();
                        _assetMgr.PlayMusic("BabyMonkeyLoopable.mp3", true);
                    }
                    else if (_restartPauseBtnRect.HasPoint(tPos))
                    {
                        StartGame();
                    }
                    else if (_quitPauseBtnRect.HasPoint(tPos))
                    {
                        StartMenu();
                    }
                }
                else if (_state == GameState.GameOver)
                {
                    if (_replayBtnRect.HasPoint(tPos))
                    {
                        StartGame();
                    }
                    else if (_mainMenuBtnRect.HasPoint(tPos))
                    {
                        StartMenu();
                    }
                    else if (_buyWingsBtnRect.HasPoint(tPos) && _session.TryBuyWings(50))
                    {
                        _assetMgr.PlaySound("coin.wav");
                        SaveGameData();
                    }
                }
            }
        }
    }

    private void ExecutePauseSelection()
    {
        if (_pauseMenuIndex == 0)
        {
            _state = GameState.Playing;
            _inputRouter.Reset();
            _assetMgr.PlayMusic("BabyMonkeyLoopable.mp3", true);
        }
        else if (_pauseMenuIndex == 1)
        {
            StartGame();
        }
        else if (_pauseMenuIndex == 2)
        {
            StartMenu();
        }
    }

    private void PollGamepadMenuNavigation()
    {
        bool joyUp = Input.IsJoyButtonPressed(0, JoyButton.DpadUp);
        bool joyDown = Input.IsJoyButtonPressed(0, JoyButton.DpadDown);
        bool joyConfirm = Input.IsJoyButtonPressed(0, _inputConfig.JumpJoyButton);
        bool joyCancel = Input.IsJoyButtonPressed(0, _inputConfig.PigJoyButton);
        bool joyStart = Input.IsJoyButtonPressed(0, _inputConfig.PauseJoyButton);

        bool upJust = joyUp && !_prevJoyUp;
        bool downJust = joyDown && !_prevJoyDown;
        bool confirmJust = joyConfirm && !_prevJoyConfirm;
        bool cancelJust = joyCancel && !_prevJoyCancel;
        bool startJust = joyStart && !_prevJoyStart;

        _prevJoyUp = joyUp;
        _prevJoyDown = joyDown;
        _prevJoyConfirm = joyConfirm;
        _prevJoyCancel = joyCancel;
        _prevJoyStart = joyStart;

        if (_state == GameState.Menu)
        {
            if (confirmJust || startJust)
            {
                StartGame();
            }
        }
        else if (_state == GameState.Playing)
        {
            if (startJust)
            {
                _state = GameState.Paused;
                _pauseMenuIndex = 0;
                _inputRouter.Reset();
                _assetMgr.StopMusic();
            }
        }
        else if (_state == GameState.Paused)
        {
            if (startJust || cancelJust)
            {
                _state = GameState.Playing;
                _inputRouter.Reset();
                _assetMgr.PlayMusic("BabyMonkeyLoopable.mp3", true);
            }
            else if (upJust)
            {
                _pauseMenuIndex = (_pauseMenuIndex + 2) % 3;
            }
            else if (downJust)
            {
                _pauseMenuIndex = (_pauseMenuIndex + 1) % 3;
            }
            else if (confirmJust)
            {
                ExecutePauseSelection();
            }
        }
        else if (_state == GameState.GameOver)
        {
            if (confirmJust || startJust)
            {
                StartGame();
            }
            else if (cancelJust)
            {
                StartMenu();
            }
        }
    }

    private void UpdateViewportMetrics()
    {
        Vector2 viewSize = GetViewportRect().Size;
        _currentVpW = Mathf.Max(1.0f, viewSize.X);
        _currentVpH = Mathf.Max(1.0f, viewSize.Y);

        _currentWorldScale = Mathf.Min(_currentVpW / LogicalBaseWidth, _currentVpH / LogicalBaseHeight);
        _currentLogicalW = _currentVpW / _currentWorldScale;
        _currentLogicalH = _currentVpH / _currentWorldScale;
        _currentGroundY = _currentLogicalH - BaseGroundOffsetFromBottom;

        _worldCanvas.Scale = new Vector2(_currentWorldScale, _currentWorldScale);
        _worldCanvas.Position = Vector2.Zero;

        float uiScale = Mathf.Min(_currentVpW / 1920.0f, _currentVpH / 1080.0f);
        float padX = 28.0f * uiScale;
        float padY = 22.0f * uiScale;

        float left = padX;
        float top = padY;
        float right = _currentVpW - padX;
        float bottom = _currentVpH - padY;

        Rect2I screenSafe = DisplayServer.GetDisplaySafeArea();
        Vector2I winPos = DisplayServer.WindowGetPosition();
        Vector2I winSize = DisplayServer.WindowGetSize();
        if (winSize.X > 0 && winSize.Y > 0 && screenSafe.Size.X > 0 && screenSafe.Size.Y > 0)
        {
            float sx = _currentVpW / winSize.X;
            float sy = _currentVpH / winSize.Y;
            float insetL = Mathf.Max(0, screenSafe.Position.X - winPos.X) * sx;
            float insetT = Mathf.Max(0, screenSafe.Position.Y - winPos.Y) * sy;
            float insetR = Mathf.Max(0, (winPos.X + winSize.X) - (screenSafe.Position.X + screenSafe.Size.X)) * sx;
            float insetB = Mathf.Max(0, (winPos.Y + winSize.Y) - (screenSafe.Position.Y + screenSafe.Size.Y)) * sy;

            if (insetL < _currentVpW * 0.2f) left = Mathf.Max(left, insetL + 12.0f * uiScale);
            if (insetT < _currentVpH * 0.2f) top = Mathf.Max(top, insetT + 12.0f * uiScale);
            if (insetR < _currentVpW * 0.2f) right = Mathf.Min(right, _currentVpW - insetR - 12.0f * uiScale);
            if (insetB < _currentVpH * 0.2f) bottom = Mathf.Min(bottom, _currentVpH - insetB - 12.0f * uiScale);
        }

        _currentSafeRect = new Rect2(left, top, Mathf.Max(200.0f, right - left), Mathf.Max(150.0f, bottom - top));
    }

    public override void _Process(double delta)
    {
        float dt = Mathf.Min(0.05f, (float)delta);
        _lastFrameDt = dt;
        _telemetry.RecordFrame(dt);
        _auditor.Update(dt);

        UpdateViewportMetrics();
        PollGamepadMenuNavigation();

        if (_captureFeedbackTimer > 0.0f)
        {
            _captureFeedbackTimer -= dt;
            if (_captureFeedbackTimer <= 0.0f)
            {
                _captureState = KeyCaptureState.Idle;
            }
        }

        if (_state == GameState.Playing)
        {
            _quality.AutoEvaluate(_telemetry.CurrentFps, dt);
            _mouseInactiveTimer += dt;
            if (_mouseInactiveTimer >= MouseHideDelay && Input.MouseMode != Input.MouseModeEnum.Hidden)
            {
                Input.MouseMode = Input.MouseModeEnum.Hidden;
            }
        }
        else
        {
            _mouseInactiveTimer = 0.0f;
            if (Input.MouseMode != Input.MouseModeEnum.Visible)
            {
                Input.MouseMode = Input.MouseModeEnum.Visible;
            }
        }

        _hero.GroundY = _currentGroundY;
        _levelMgr.GroundY = _currentGroundY;

        if (_state == GameState.Loading)
        {
            _loadingTimer += dt;
            if (_loadingTimer >= 0.8f)
            {
                StartMenu();
            }
        }
        else if (_state == GameState.Menu)
        {
            _prevBgXMountains = _bgXMountains;
            _prevBgXHills = _bgXHills;
            _prevBgXTrees = _bgXTrees;
            _prevBgXGrass = _bgXGrass;
            UpdateParallax(dt, 150.0f);
            _menuAnimTimer += dt;
            if (_menuAnimTimer >= 0.08f)
            {
                _menuAnimTimer = 0.0f;
                _menuAnimFrame = (_menuAnimFrame + 1) % 7;
            }
        }
        else if (_state == GameState.Playing)
        {
            _clock.Step(dt, FixedTick);
        }

        _worldCanvas.QueueRedraw();
        _uiSpriteCanvas.QueueRedraw();
        _hudTextCanvas.QueueRedraw();
    }

    private void ProcessGameplayInput()
    {
        _inputRouter.Poll(_inputConfig);

        if (_inputRouter.MonkeyJumpJustPressed)
        {
            _hero.PressMonkeyJump();
        }
        if (_inputRouter.MonkeyJumpJustReleased)
        {
            _hero.ReleaseMonkeyJump();
        }

        if (_inputRouter.PigJumpJustPressed)
        {
            _hero.PressPigJump();
        }
        if (_inputRouter.PigJumpJustReleased)
        {
            _hero.ReleasePigJump();
        }

        if (_inputRouter.JumpJustPressed)
        {
            if (_hero.PigGrounded)
            {
                _smartControlledPig = true;
                _hero.PressPigJump();
            }
            else if (_hero.MonkeyGrounded)
            {
                _smartControlledMonkey = true;
                _hero.PressMonkeyJump();
            }
            else
            {
                _smartControlledPig = true;
                _hero.PressPigJump();
            }
        }

        if (_inputRouter.JumpJustReleased)
        {
            if (_smartControlledPig)
            {
                _hero.ReleasePigJump();
                _smartControlledPig = false;
            }
            if (_smartControlledMonkey)
            {
                _hero.ReleaseMonkeyJump();
                _smartControlledMonkey = false;
            }
        }
    }

    private void FixedTick(float dt)
    {
        if (_state != GameState.Playing)
        {
            return;
        }

        _prevBgXMountains = _bgXMountains;
        _prevBgXHills = _bgXHills;
        _prevBgXTrees = _bgXTrees;
        _prevBgXGrass = _bgXGrass;
        _hero.CapturePreviousState();
        _levelMgr.CapturePreviousState();

        ProcessGameplayInput();

        float speedMult = 1.0f + (_levelMgr.DifficultyLevel * 0.03f);
        if (_hero.IsInvincible)
        {
            speedMult *= 1.25f;
        }
        _currentSpeed = _baseSpeed * speedMult;
        UpdateParallax(dt, _currentSpeed);
        _hero.Update(dt);

        if (!_hero.IsCrashing)
        {
            _session.AddDistance(_currentSpeed * dt);
            _session.UpdateComboTimer(dt);
            _levelMgr.Update(dt, _currentSpeed);

            _rollback.Push(new GameStateSnapshot(
                _clock.Ticks,
                _session.Score,
                _session.Coins,
                _session.Streak,
                _currentSpeed,
                _hero.PigAltitude,
                _hero.PigVy,
                _hero.PigGrounded,
                _hero.MonkeyAltitude,
                _hero.MonkeyVy,
                _hero.MonkeyGrounded,
                _hero.IsInvincible,
                _hero.InvincibleTimer
            ));

            Rect2 pigBox = _hero.GetPigRect();
            Rect2 monkeyBox = _hero.GetMonkeyRect();

            _spatialGrid.Clear();
            for (int i = 0; i < _levelMgr.ActiveEntities.Count; i++)
            {
                LevelItem ent = _levelMgr.ActiveEntities[i];
                if (ent.Collected || ent.Exploded)
                {
                    continue;
                }

                Rect2 bounds = ent.IsObstacle
                    ? _levelMgr.GetObstacleCollider(ent)
                    : _levelMgr.GetPickupCollider(ent);
                _spatialGrid.Insert(ent, bounds);
            }

            _queryResults.Clear();
            Rect2 playerArea = pigBox.Merge(monkeyBox);
            _spatialGrid.Query(playerArea, _queryResults);

            for (int i = 0; i < _queryResults.Count; i++)
            {
                LevelItem ent = _queryResults[i];
                if (ent.Collected || ent.Exploded)
                {
                    continue;
                }

                if (ent.IsObstacle)
                {
                    Rect2 obsBox = _levelMgr.GetObstacleCollider(ent);
                    bool collidesPig = pigBox.Intersects(obsBox);
                    bool collidesMonkey = monkeyBox.Intersects(obsBox);

                    if (collidesPig || collidesMonkey)
                    {
                        if (_hero.IsInvincible)
                        {
                            _levelMgr.ExplodeObstacle(ent);
                            _session.AddPickupBonus(100);
                        }
                        else
                        {
                            _hero.Crash();
                            _levelMgr.ExplodeObstacle(ent);
                            break;
                        }
                    }
                }
                else if (ent.IsPickup)
                {
                    Rect2 itemBox = _levelMgr.GetPickupCollider(ent);
                    if (pigBox.Intersects(itemBox) || monkeyBox.Intersects(itemBox))
                    {
                        ent.Collected = true;
                        switch (ent.PickupType)
                        {
                            case PickupKind.RipeBanana:
                                _session.AddStreak();
                                _session.AddPickupBonus(100);
                                _assetMgr.PlaySound("score_ring_ripe.wav");
                                break;
                            case PickupKind.Banana:
                                _session.AddStreak();
                                _session.AddPickupBonus(50);
                                _assetMgr.PlaySound("score_ring.wav");
                                break;
                            case PickupKind.Coin:
                                _session.AddCoin(1);
                                _session.AddPickupBonus(25);
                                _assetMgr.PlaySound("coin.wav");
                                break;
                            case PickupKind.Pepper:
                                _hero.MakeInvincible(8.0f);
                                _session.AddPickupBonus(200);
                                _assetMgr.PlaySound("score_ring_pepper.wav");
                                break;
                        }
                    }
                }
            }
        }
        else
        {
            if (_hero.CrashTimer >= 1.8f)
            {
                TriggerGameOver();
            }
        }

        _telemetry.ActiveEntities = _levelMgr.ActiveEntities.Count;
        _telemetry.ActiveParticles = _hero.DustParticles.Count + _hero.FlameParticles.Count;
    }

    private void UpdateParallax(float dt, float speed)
    {
        _bgXMountains = (_bgXMountains + 10.0f * dt) % 480.0f;
        _bgXHills = (_bgXHills + 30.0f * dt) % 480.0f;
        _bgXTrees = (_bgXTrees + 50.0f * dt) % 480.0f;
        _bgXGrass = (_bgXGrass + speed * dt) % 480.0f;
    }

    private static float LerpWrapped(float prev, float curr, float alpha, float period)
    {
        float diff = curr - prev;
        if (diff < -period * 0.5f)
        {
            diff += period;
        }
        float val = prev + diff * alpha;
        if (val >= period)
        {
            val -= period;
        }
        return val;
    }

    private void DrawParallax(CanvasItem canvas, float viewW, float viewH, float alpha)
    {
        float groundY = _currentGroundY;
        float skyTopY = groundY - BaseGroundY;

        canvas.DrawRect(new Rect2(0.0f, 0.0f, viewW, groundY + 4.0f), new Color(119.0f / 255.0f, 166.0f / 255.0f, 184.0f / 255.0f));
        canvas.DrawRect(new Rect2(0.0f, groundY, viewW, Mathf.Max(0.0f, viewH - groundY)), new Color(85.0f / 255.0f, 110.0f / 255.0f, 59.0f / 255.0f));

        Texture2D sky = _assetMgr.GetTexture("sky.png", "map_images.kss");
        if (sky != null)
        {
            float sx = 0.0f;
            float sw = sky.GetWidth();
            while (sx < viewW)
            {
                canvas.DrawTexture(sky, new Vector2(sx, skyTopY));
                sx += sw;
            }
        }

        if (_quality.EnableFullParallax)
        {
            float bgM = LerpWrapped(_prevBgXMountains, _bgXMountains, alpha, 480.0f);
            Texture2D mountains = _assetMgr.GetTexture("mountains.png", "map_images.kss");
            if (mountains != null)
            {
                float mx = -bgM;
                float my = groundY - 180.0f;
                float mw = mountains.GetWidth();
                while (mx < viewW)
                {
                    canvas.DrawTexture(mountains, new Vector2(mx, my));
                    mx += mw;
                }
            }

            float bgH = LerpWrapped(_prevBgXHills, _bgXHills, alpha, 480.0f);
            Texture2D hills = _assetMgr.GetTexture("hills.png", "map_images.kss");
            if (hills != null)
            {
                float hx = -bgH;
                float hy = groundY - 140.0f;
                float hw = hills.GetWidth();
                while (hx < viewW)
                {
                    canvas.DrawTexture(hills, new Vector2(hx, hy));
                    hx += hw;
                }
            }

            float bgT = LerpWrapped(_prevBgXTrees, _bgXTrees, alpha, 480.0f);
            Texture2D trees = _assetMgr.GetTexture("trees.png", "map_images.kss");
            if (trees != null)
            {
                float tx = -bgT;
                float ty = groundY - 140.0f;
                float tw = trees.GetWidth();
                while (tx < viewW)
                {
                    canvas.DrawTexture(trees, new Vector2(tx, ty));
                    tx += tw;
                }
            }
        }

        float bgG = LerpWrapped(_prevBgXGrass, _bgXGrass, alpha, 480.0f);
        Texture2D terrain = _assetMgr.GetTexture("grass_terrain.png", "map_images.kss");
        if (terrain != null)
        {
            float gx = -bgG;
            float gy = groundY - 3.0f;
            float gw = terrain.GetWidth();
            while (gx < viewW)
            {
                canvas.DrawTexture(terrain, new Vector2(gx, gy));
                gx += gw;
            }
        }
    }

    private void DrawForegroundGrass(CanvasItem canvas, float viewW, float alpha)
    {
        float groundY = _currentGroundY;
        float bgG = LerpWrapped(_prevBgXGrass, _bgXGrass, alpha, 480.0f);
        Texture2D fgGrass = _assetMgr.GetTexture("grass_texture.png", "map_images.kss");
        if (fgGrass != null)
        {
            float gx = -bgG;
            float gy = groundY - 2.0f;
            float gw = fgGrass.GetWidth();
            while (gx < viewW)
            {
                canvas.DrawTexture(fgGrass, new Vector2(gx, gy));
                gx += gw;
            }
        }
    }

    private void DrawWorldLayer(CanvasItem canvas)
    {
        if (_state == GameState.Loading)
        {
            return;
        }

        float alpha = _state == GameState.Playing ? _clock.SubFrameInterpolation : 1.0f;
        DrawParallax(canvas, _currentLogicalW, _currentLogicalH, alpha);

        if (_state == GameState.Menu)
        {
            float cx = _currentLogicalW * 0.5f;
            float groundY = _currentGroundY;
            float pigMenuX = cx;
            float monkeyMenuX = pigMenuX - 23.0f;

            Texture2D pigSh = _assetMgr.GetTexture("shadow_pig.png", "pig_frames.kss");
            if (pigSh != null)
            {
                Vector2 shSz = pigSh.GetSize();
                canvas.DrawTexture(pigSh, new Vector2(pigMenuX - shSz.X * 0.5f, groundY - shSz.Y * 0.5f));
            }

            Texture2D pigSpr = _assetMgr.GetTexture(Hero.PigRunFrames[_menuAnimFrame % 7], "pig_frames.kss");
            if (pigSpr != null)
            {
                Vector2 pos = new Vector2(pigMenuX - pigSpr.GetWidth() * 0.5f, groundY - pigSpr.GetHeight());
                canvas.DrawTexture(pigSpr, pos);
            }

            string preferredHeroSheet = SeasonalResolver.GetSeasonalHeroSheet(_season);
            string mFrame = Hero.MonkeyRideFrames[_menuAnimFrame % 7];
            Texture2D monkeySpr = _assetMgr.GetTexture(mFrame, preferredHeroSheet) ?? _assetMgr.GetTexture(mFrame, "monkey_frames_iphone.kss");
            if (monkeySpr != null)
            {
                Vector2 pos = new Vector2(monkeyMenuX - monkeySpr.GetWidth() * 0.5f, (groundY - 42.0f) - monkeySpr.GetHeight());
                canvas.DrawTexture(monkeySpr, pos);
            }

            DrawForegroundGrass(canvas, _currentLogicalW, 1.0f);
            return;
        }

        _levelMgr.Draw(canvas, alpha, _currentLogicalW);
        _hero.Draw(canvas, alpha);
        DrawForegroundGrass(canvas, _currentLogicalW, alpha);
    }

    private void DrawUiSpriteLayer(CanvasItem canvas)
    {
        float vpW = _currentVpW;
        float vpH = _currentVpH;
        float uiScale = Mathf.Min(vpW / 1920.0f, vpH / 1080.0f);
        Rect2 safe = _currentSafeRect;

        if (_state == GameState.Menu)
        {
            float cx = vpW * 0.5f;
            float playW = 360.0f * uiScale;
            float playH = 200.0f * uiScale;
            float playY = safe.Position.Y + 196.0f * uiScale;
            _playBtnRect = new Rect2(cx - playW * 0.5f, playY, playW, playH);

            bool playHov = _playBtnRect.HasPoint(_mousePos);
            Rect2 drawPlayRect = playHov
                ? new Rect2(_playBtnRect.Position - new Vector2(8.0f, 4.0f) * uiScale, _playBtnRect.Size + new Vector2(16.0f, 8.0f) * uiScale)
                : _playBtnRect;

            Texture2D playSpr = _assetMgr.GetTexture("play_btn.png", "menus/ui_sprite_sheet.kss");
            if (playSpr != null)
            {
                canvas.DrawTextureRect(playSpr, drawPlayRect, false, playHov ? new Color(1.08f, 1.08f, 1.08f) : Colors.White);
            }
        }
        else if (_state == GameState.Playing || _state == GameState.Paused)
        {
            float pauseSz = 84.0f * uiScale;
            _pauseBtnRect = new Rect2(safe.Position.X, safe.Position.Y, pauseSz, pauseSz);
            Texture2D pauseSpr = _assetMgr.GetTexture("pause_btn.png", "menus/ui_sprite_sheet.kss");
            if (pauseSpr != null)
            {
                canvas.DrawTextureRect(pauseSpr, _pauseBtnRect, false);
            }

            Texture2D coinSpr = _assetMgr.GetTexture("coins_collected_icon.png", "menus/ui_sprite_sheet.kss") ?? _assetMgr.GetTexture("coin.png", "map_images.kss");
            if (coinSpr != null)
            {
                float coinSz = 72.0f * uiScale;
                float coinX = _pauseBtnRect.Position.X + pauseSz + 24.0f * uiScale;
                float coinY = safe.Position.Y + (pauseSz - coinSz) * 0.5f;
                canvas.DrawTextureRect(coinSpr, new Rect2(coinX, coinY, coinSz, coinSz), false);
            }

            if (_session.Streak > 1)
            {
                Texture2D bananaIcon = _assetMgr.GetTexture("banana_streak_icon.png", "menus/ui_sprite_sheet.kss");
                if (bananaIcon != null)
                {
                    Font comboFont = _assetMgr.GetFont("hvd_44") ?? _assetMgr.GetFont("hvd_20_wht");
                    int streakFontSize = Mathf.Max(16, Mathf.RoundToInt(40.0f * uiScale));
                    if (_session.Streak != _cachedStreak || streakFontSize != _cachedStreakFontSz)
                    {
                        _cachedStreak = _session.Streak;
                        _cachedStreakFontSz = streakFontSize;
                        _cachedStreakStr = $"x{_cachedStreak}";
                        _cachedStreakSz = comboFont.GetStringSize(_cachedStreakStr, HorizontalAlignment.Left, -1.0f, streakFontSize);
                    }
                    float iconW = 44.0f * uiScale;
                    float iconH = 62.0f * uiScale;
                    float iconX = safe.End.X - _cachedStreakSz.X - iconW - 14.0f * uiScale;
                    float iconY = safe.Position.Y + 58.0f * uiScale;
                    canvas.DrawTextureRect(bananaIcon, new Rect2(iconX, iconY, iconW, iconH), false);
                }
            }

            if (_state == GameState.Paused)
            {
                canvas.DrawRect(new Rect2(0.0f, 0.0f, vpW, vpH), new Color(0.0f, 0.0f, 0.0f, 0.65f));
            }
        }
        else if (_state == GameState.GameOver)
        {
            canvas.DrawRect(new Rect2(0.0f, 0.0f, vpW, vpH), new Color(0.0f, 0.0f, 0.0f, 0.50f));

            float boardScale = Mathf.Min(vpW / 1920.0f, vpH / 1080.0f) * 2.85f;
            float boardW = 480.0f * boardScale;
            float boardH = 216.0f * boardScale;
            float boardX = (vpW - boardW) * 0.5f;
            float boardY = Mathf.Max(safe.Position.Y + 16.0f * uiScale, (vpH - (boardH + 110.0f * boardScale)) * 0.5f);

            Texture2D bgPopup = _assetMgr.GetTexture("game_over_background.png", "menus/ui_sprite_sheet.kss");
            if (bgPopup != null)
            {
                canvas.DrawTextureRect(bgPopup, new Rect2(boardX, boardY, boardW, boardH), false);
            }

            Texture2D reasonSpr = _assetMgr.GetTexture("monkey_crashed_game_over_text.png", "menus/ui_sprite_sheet.kss");
            if (reasonSpr != null)
            {
                Vector2 rSz = reasonSpr.GetSize() * boardScale;
                Vector2 rPos = new Vector2(boardX + 350.0f * boardScale - rSz.X * 0.5f, boardY + 68.0f * boardScale);
                canvas.DrawTextureRect(reasonSpr, new Rect2(rPos, rSz), false);
            }

            Texture2D contSpr = _assetMgr.GetTexture("continue_your_game_text.png", "menus/ui_sprite_sheet.kss");
            if (contSpr != null)
            {
                Vector2 cSz = contSpr.GetSize() * boardScale;
                Vector2 cPos = new Vector2(boardX + 350.0f * boardScale - cSz.X * 0.5f, boardY + 110.0f * boardScale);
                canvas.DrawTextureRect(contSpr, new Rect2(cPos, cSz), false);
            }

            Texture2D buyWingsSpr = _assetMgr.GetTexture("game_over_buy_wings_btn.png", "menus/ui_sprite_sheet.kss");
            if (buyWingsSpr != null)
            {
                float bwW = 110.0f * boardScale;
                float bwH = 50.0f * boardScale;
                _buyWingsBtnRect = new Rect2(boardX + 348.0f * boardScale, boardY + 138.0f * boardScale, bwW, bwH);
                bool bwHov = _buyWingsBtnRect.HasPoint(_mousePos);
                canvas.DrawTextureRect(buyWingsSpr, _buyWingsBtnRect, false, bwHov ? new Color(1.1f, 1.1f, 1.1f) : Colors.White);
            }

            float btnW = 146.0f * boardScale;
            float btnH = 62.0f * boardScale;
            float btnY = boardY + 232.0f * boardScale;

            _mainMenuBtnRect = new Rect2(boardX + 140.0f * boardScale - btnW * 0.5f, btnY, btnW, btnH);
            Texture2D menuSpr = _assetMgr.GetTexture("main_menu_btn.png", "menus/ui_sprite_sheet.kss");
            if (menuSpr != null)
            {
                bool mHov = _mainMenuBtnRect.HasPoint(_mousePos);
                canvas.DrawTextureRect(menuSpr, _mainMenuBtnRect, false, mHov ? new Color(1.1f, 1.1f, 1.1f) : Colors.White);
            }

            _replayBtnRect = new Rect2(boardX + 340.0f * boardScale - btnW * 0.5f, btnY, btnW, btnH);
            Texture2D repSpr = _assetMgr.GetTexture("replay_btn.png", "menus/ui_sprite_sheet.kss");
            if (repSpr != null)
            {
                bool rHov = _replayBtnRect.HasPoint(_mousePos);
                canvas.DrawTextureRect(repSpr, _replayBtnRect, false, rHov ? new Color(1.1f, 1.1f, 1.1f) : Colors.White);
            }
        }
    }

    private void DrawHudTextLayer(CanvasItem canvas)
    {
        float vpW = _currentVpW;
        float vpH = _currentVpH;
        float uiScale = Mathf.Min(vpW / 1920.0f, vpH / 1080.0f);
        Rect2 safe = _currentSafeRect;

        Font hvdBig = _assetMgr.GetFont("hvd_44");
        Font hvdMed = _assetMgr.GetFont("hvd_44") ?? _assetMgr.GetFont("hvd_22");
        Font crispUiFont = ThemeDB.FallbackFont;

        if (_state == GameState.Loading)
        {
            canvas.DrawRect(new Rect2(0.0f, 0.0f, vpW, vpH), new Color(0.12f, 0.08f, 0.05f));

            float cx = vpW * 0.5f;
            float cy = vpH * 0.5f;
            int titleSz = Mathf.Max(24, Mathf.RoundToInt(88.0f * uiScale));
            string title = "BABY MONKEY";
            Vector2 tSz = hvdBig.GetStringSize(title, HorizontalAlignment.Left, -1.0f, titleSz);
            canvas.DrawString(hvdBig, new Vector2(cx - tSz.X * 0.5f, cy - 70.0f * uiScale), title, HorizontalAlignment.Left, -1.0f, titleSz, Colors.Gold);

            int subSz = Mathf.Max(16, Mathf.RoundToInt(40.0f * uiScale));
            string sub = "Loading Game...";
            Vector2 sSz = hvdMed.GetStringSize(sub, HorizontalAlignment.Left, -1.0f, subSz);
            canvas.DrawString(hvdMed, new Vector2(cx - sSz.X * 0.5f, cy + 10.0f * uiScale), sub, HorizontalAlignment.Left, -1.0f, subSz, Colors.White);

            float barProg = Mathf.Clamp(_loadingTimer / 0.8f, 0.0f, 1.0f);
            float barW = 520.0f * uiScale;
            float barH = 24.0f * uiScale;
            float barX = cx - barW * 0.5f;
            float barY = cy + 56.0f * uiScale;
            canvas.DrawRect(new Rect2(barX, barY, barW * barProg, barH), Colors.Orange);
            canvas.DrawRect(new Rect2(barX, barY, barW, barH), Colors.White, false, 3.0f * uiScale);
        }
        else if (_state == GameState.Menu)
        {
            float cx = vpW * 0.5f;
            int titleSz = Mathf.Max(24, Mathf.RoundToInt(88.0f * uiScale));
            string title = "BABY MONKEY";
            Vector2 t1Sz = hvdBig.GetStringSize(title, HorizontalAlignment.Left, -1.0f, titleSz);
            float titleY = safe.Position.Y + 84.0f * uiScale;
            canvas.DrawString(hvdBig, new Vector2(cx - t1Sz.X * 0.5f + 3.0f * uiScale, titleY + 3.0f * uiScale), title, HorizontalAlignment.Left, -1.0f, titleSz, new Color(0.0f, 0.0f, 0.0f, 0.55f));
            canvas.DrawString(hvdBig, new Vector2(cx - t1Sz.X * 0.5f, titleY), title, HorizontalAlignment.Left, -1.0f, titleSz, Colors.Gold);

            int subSz = Mathf.Max(16, Mathf.RoundToInt(40.0f * uiScale));
            string sub = "Riding Backwards On A Pig";
            Vector2 t2Sz = hvdMed.GetStringSize(sub, HorizontalAlignment.Left, -1.0f, subSz);
            float subY = titleY + 62.0f * uiScale;
            canvas.DrawString(hvdMed, new Vector2(cx - t2Sz.X * 0.5f + 2.0f * uiScale, subY + 2.0f * uiScale), sub, HorizontalAlignment.Left, -1.0f, subSz, new Color(0.0f, 0.0f, 0.0f, 0.55f));
            canvas.DrawString(hvdMed, new Vector2(cx - t2Sz.X * 0.5f, subY), sub, HorizontalAlignment.Left, -1.0f, subSz, Colors.White);

            if (_session.HighScore > 0)
            {
                int hsFontSz = Mathf.Max(14, Mathf.RoundToInt(30.0f * uiScale));
                if (_session.HighScore != _cachedHighScore || hsFontSz != _cachedHighScoreFontSz)
                {
                    _cachedHighScore = _session.HighScore;
                    _cachedHighScoreFontSz = hsFontSz;
                    _cachedHighScoreStr = $"BEST SCORE: {_cachedHighScore}";
                    _cachedHighScoreSz = hvdMed.GetStringSize(_cachedHighScoreStr, HorizontalAlignment.Left, -1.0f, hsFontSz);
                }
                canvas.DrawString(hvdMed, new Vector2(safe.End.X - _cachedHighScoreSz.X, safe.Position.Y + 36.0f * uiScale), _cachedHighScoreStr, HorizontalAlignment.Left, -1.0f, hsFontSz, Colors.Yellow);
            }

            float btnW = 420.0f * uiScale;
            float btnH = 56.0f * uiScale;
            float hintY = safe.End.Y - 14.0f * uiScale;
            float btnY = hintY - 44.0f * uiScale - btnH;
            _keybindBtnRect = new Rect2(cx - btnW * 0.5f, btnY, btnW, btnH);

            Color btnBg;
            Color btnBorder;
            Color textCol;
            switch (_captureState)
            {
                case KeyCaptureState.AwaitingKey:
                    btnBg = new Color(0.35f, 0.22f, 0.05f, 0.92f);
                    btnBorder = Colors.Yellow;
                    textCol = Colors.Yellow;
                    break;
                case KeyCaptureState.Confirmed:
                    btnBg = new Color(0.08f, 0.28f, 0.10f, 0.92f);
                    btnBorder = Colors.LimeGreen;
                    textCol = Colors.LimeGreen;
                    break;
                case KeyCaptureState.Cancelled:
                    btnBg = new Color(0.32f, 0.10f, 0.10f, 0.92f);
                    btnBorder = Colors.IndianRed;
                    textCol = Colors.LightPink;
                    break;
                default:
                    btnBg = new Color(0.18f, 0.12f, 0.08f, 0.90f);
                    btnBorder = Colors.Gold;
                    textCol = Colors.White;
                    break;
            }

            Key primaryKey = _inputConfig.PrimaryJumpKey;
            if (_captureState != _cachedBindState || primaryKey != _cachedBindKey)
            {
                _cachedBindState = _captureState;
                _cachedBindKey = primaryKey;
                _cachedBindText = _captureState switch
                {
                    KeyCaptureState.AwaitingKey => "PRESS ANY KEY...",
                    KeyCaptureState.Confirmed => $"SAVED: [{_inputConfig.GetPrimaryJumpKeyName()}]",
                    KeyCaptureState.Cancelled => "CANCELLED",
                    _ => $"JUMP KEY: [{_inputConfig.GetPrimaryJumpKeyName()}]"
                };
            }

            canvas.DrawRect(_keybindBtnRect, btnBg, true);
            canvas.DrawRect(_keybindBtnRect, btnBorder, false, 3.0f * uiScale);

            int bindFontSz = Mathf.Max(14, Mathf.RoundToInt(24.0f * uiScale));
            Vector2 bSz = crispUiFont.GetStringSize(_cachedBindText, HorizontalAlignment.Left, -1.0f, bindFontSz);
            canvas.DrawString(crispUiFont, new Vector2(_keybindBtnRect.Position.X + (_keybindBtnRect.Size.X - bSz.X) * 0.5f, _keybindBtnRect.Position.Y + (_keybindBtnRect.Size.Y + bSz.Y * 0.65f) * 0.5f), _cachedBindText, HorizontalAlignment.Left, -1.0f, bindFontSz, textCol);

            if (primaryKey != _cachedHintKey || string.IsNullOrEmpty(_cachedHintText))
            {
                _cachedHintKey = primaryKey;
                _cachedHintText = $"[A]/[Left]: Monkey   |   [D]/[Right]: Pig   |   [{_inputConfig.GetPrimaryJumpKeyName()}]/Click: Smart Jump   |   [K] Remap   |   [R] Reset   |   [F11] Fullscreen";
            }

            int hintFontSz = Mathf.Max(12, Mathf.RoundToInt(22.0f * uiScale));
            Vector2 hSz = crispUiFont.GetStringSize(_cachedHintText, HorizontalAlignment.Left, -1.0f, hintFontSz);
            canvas.DrawString(crispUiFont, new Vector2(cx - hSz.X * 0.5f + 1.5f * uiScale, hintY + 1.5f * uiScale), _cachedHintText, HorizontalAlignment.Left, -1.0f, hintFontSz, new Color(0.0f, 0.0f, 0.0f, 0.75f));
            canvas.DrawString(crispUiFont, new Vector2(cx - hSz.X * 0.5f, hintY), _cachedHintText, HorizontalAlignment.Left, -1.0f, hintFontSz, Colors.White);
        }
        else if (_state == GameState.Playing || _state == GameState.Paused)
        {
            DrawHudText(canvas, safe, uiScale, hvdBig, crispUiFont);
            if (_state == GameState.Paused)
            {
                DrawPausedText(canvas, vpW, vpH, uiScale, hvdBig, hvdMed);
            }
        }
        else if (_state == GameState.GameOver)
        {
            DrawGameOverText(canvas, vpW, vpH, uiScale, safe, hvdMed, crispUiFont);
        }

        _debugOverlay.Draw(canvas, _telemetry, _auditor, _quality, _season, _platform, crispUiFont, _lastFrameDt, safe.Position.X, safe.End.Y - 210.0f * uiScale, uiScale);
    }

    private void DrawHudText(CanvasItem canvas, Rect2 safe, float uiScale, Font hvdBig, Font crispUiFont)
    {
        float pauseSz = 84.0f * uiScale;
        float coinSz = 72.0f * uiScale;
        float coinTextX = safe.Position.X + pauseSz + 24.0f * uiScale + coinSz + 14.0f * uiScale;
        int coinFontSz = Mathf.Max(16, Mathf.RoundToInt(38.0f * uiScale));

        if (_session.Coins != _cachedCoins)
        {
            _cachedCoins = _session.Coins;
            _cachedCoinsStr = _cachedCoins.ToString();
        }
        canvas.DrawString(hvdBig, new Vector2(coinTextX, safe.Position.Y + 54.0f * uiScale), _cachedCoinsStr, HorizontalAlignment.Left, -1.0f, coinFontSz, Colors.White);

        int scoreFontSz = Mathf.Max(18, Mathf.RoundToInt(44.0f * uiScale));
        if (_session.Score != _cachedScore || scoreFontSz != _cachedScoreFontSz)
        {
            _cachedScore = _session.Score;
            _cachedScoreFontSz = scoreFontSz;
            _cachedScoreStr = $"SCORE: {_cachedScore}";
            _cachedScoreSz = hvdBig.GetStringSize(_cachedScoreStr, HorizontalAlignment.Left, -1.0f, scoreFontSz);
        }
        canvas.DrawString(hvdBig, new Vector2(safe.End.X - _cachedScoreSz.X, safe.Position.Y + 46.0f * uiScale), _cachedScoreStr, HorizontalAlignment.Left, -1.0f, scoreFontSz, Colors.White);

        if (_session.Streak > 1)
        {
            int streakFontSz = Mathf.Max(16, Mathf.RoundToInt(40.0f * uiScale));
            if (_session.Streak != _cachedStreak || streakFontSz != _cachedStreakFontSz)
            {
                _cachedStreak = _session.Streak;
                _cachedStreakFontSz = streakFontSz;
                _cachedStreakStr = $"x{_cachedStreak}";
                _cachedStreakSz = hvdBig.GetStringSize(_cachedStreakStr, HorizontalAlignment.Left, -1.0f, streakFontSz);
            }
            canvas.DrawString(hvdBig, new Vector2(safe.End.X - _cachedStreakSz.X, safe.Position.Y + 104.0f * uiScale), _cachedStreakStr, HorizontalAlignment.Left, -1.0f, streakFontSz, Colors.White);
        }

        if (_hero.IsInvincible)
        {
            float barMaxW = 280.0f * uiScale;
            float barH = 20.0f * uiScale;
            float barW = barMaxW * (_hero.InvincibleTimer / 8.0f);
            float barX = safe.Position.X + (safe.Size.X - barMaxW) * 0.5f;
            float barY = safe.Position.Y + 10.0f * uiScale;
            canvas.DrawRect(new Rect2(barX, barY, barW, barH), new Color(1.0f, 0.2f, 0.0f));
            canvas.DrawRect(new Rect2(barX, barY, barMaxW, barH), Colors.White, false, 2.5f * uiScale);

            int boostFontSz = Mathf.Max(14, Mathf.RoundToInt(26.0f * uiScale));
            Vector2 bSz = crispUiFont.GetStringSize("BOOST!", HorizontalAlignment.Left, -1.0f, boostFontSz);
            canvas.DrawString(crispUiFont, new Vector2(safe.Position.X + (safe.Size.X - bSz.X) * 0.5f, barY + barH + 28.0f * uiScale), "BOOST!", HorizontalAlignment.Left, -1.0f, boostFontSz, Colors.Yellow);
        }
    }

    private void DrawPausedText(CanvasItem canvas, float vpW, float vpH, float uiScale, Font hvdBig, Font hvdMed)
    {
        float cx = vpW * 0.5f;
        float cy = vpH * 0.5f;

        int titleSz = Mathf.Max(24, Mathf.RoundToInt(88.0f * uiScale));
        string pTitle = "PAUSED";
        Vector2 pSz = hvdBig.GetStringSize(pTitle, HorizontalAlignment.Left, -1.0f, titleSz);
        canvas.DrawString(hvdBig, new Vector2(cx - pSz.X * 0.5f, cy - 170.0f * uiScale), pTitle, HorizontalAlignment.Left, -1.0f, titleSz, Colors.Gold);

        float btnW = 380.0f * uiScale;
        float btnH = 84.0f * uiScale;
        float gap = 28.0f * uiScale;
        float startY = cy - 90.0f * uiScale;

        _resumeBtnRect = new Rect2(cx - btnW * 0.5f, startY, btnW, btnH);
        _restartPauseBtnRect = new Rect2(cx - btnW * 0.5f, startY + btnH + gap, btnW, btnH);
        _quitPauseBtnRect = new Rect2(cx - btnW * 0.5f, startY + (btnH + gap) * 2.0f, btnW, btnH);

        bool resumeHov = _resumeBtnRect.HasPoint(_mousePos) || _pauseMenuIndex == 0;
        bool restartHov = _restartPauseBtnRect.HasPoint(_mousePos) || _pauseMenuIndex == 1;
        bool quitHov = _quitPauseBtnRect.HasPoint(_mousePos) || _pauseMenuIndex == 2;

        int btnFontSz = Mathf.Max(18, Mathf.RoundToInt(42.0f * uiScale));
        DrawPauseButton(canvas, _resumeBtnRect, "RESUME", resumeHov, hvdMed, btnFontSz, uiScale);
        DrawPauseButton(canvas, _restartPauseBtnRect, "RESTART", restartHov, hvdMed, btnFontSz, uiScale);
        DrawPauseButton(canvas, _quitPauseBtnRect, "MAIN MENU", quitHov, hvdMed, btnFontSz, uiScale);
    }

    private static void DrawPauseButton(CanvasItem canvas, Rect2 rect, string label, bool highlighted, Font font, int fontSize, float uiScale)
    {
        canvas.DrawRect(rect, highlighted ? new Color(0.38f, 0.25f, 0.12f) : new Color(0.24f, 0.16f, 0.08f), true);
        canvas.DrawRect(rect, highlighted ? Colors.Yellow : Colors.Gold, false, (highlighted ? 4.5f : 3.0f) * uiScale);
        Vector2 sz = font.GetStringSize(label, HorizontalAlignment.Left, -1.0f, fontSize);
        canvas.DrawString(font, new Vector2(rect.Position.X + (rect.Size.X - sz.X) * 0.5f, rect.Position.Y + (rect.Size.Y + sz.Y * 0.55f) * 0.5f), label, HorizontalAlignment.Left, -1.0f, fontSize, highlighted ? Colors.Yellow : Colors.White);
    }

    private void DrawGameOverText(CanvasItem canvas, float vpW, float vpH, float uiScale, Rect2 safe, Font hvdMed, Font crispUiFont)
    {
        float cx = vpW * 0.5f;
        float boardScale = Mathf.Min(vpW / 1920.0f, vpH / 1080.0f) * 2.85f;
        float boardW = 480.0f * boardScale;
        float boardH = 216.0f * boardScale;
        float boardX = (vpW - boardW) * 0.5f;
        float boardY = Mathf.Max(safe.Position.Y + 16.0f * uiScale, (vpH - (boardH + 110.0f * boardScale)) * 0.5f);

        if (_session.Score != _cachedGoScore)
        {
            _cachedGoScore = _session.Score;
            _cachedGoScoreStr = _cachedGoScore.ToString();
        }
        if (_session.Coins != _cachedGoCoins)
        {
            _cachedGoCoins = _session.Coins;
            _cachedGoCoinsStr = _cachedGoCoins.ToString();
        }
        if (_session.LongestStreak != _cachedGoStreak)
        {
            _cachedGoStreak = _session.LongestStreak;
            _cachedGoStreakStr = $"x{_cachedGoStreak}";
        }
        if (_session.WingsCount != _cachedGoWings)
        {
            _cachedGoWings = _session.WingsCount;
            _cachedGoWingsStr = _cachedGoWings.ToString();
        }

        int scoreFontSz = Mathf.Max(16, Mathf.RoundToInt(22.0f * boardScale));
        int statFontSz = Mathf.Max(14, Mathf.RoundToInt(20.0f * boardScale));

        canvas.DrawString(hvdMed, new Vector2(boardX + 214.0f * boardScale, boardY + 53.0f * boardScale), _cachedGoScoreStr, HorizontalAlignment.Left, -1.0f, scoreFontSz, Colors.White);
        canvas.DrawString(hvdMed, new Vector2(boardX + 135.0f * boardScale, boardY + 91.0f * boardScale), _session.RankText, HorizontalAlignment.Left, -1.0f, statFontSz, Colors.White);
        canvas.DrawString(hvdMed, new Vector2(boardX + 135.0f * boardScale, boardY + 133.0f * boardScale), _cachedGoCoinsStr, HorizontalAlignment.Left, -1.0f, statFontSz, Colors.White);
        canvas.DrawString(hvdMed, new Vector2(boardX + 135.0f * boardScale, boardY + 175.0f * boardScale), _cachedGoStreakStr, HorizontalAlignment.Left, -1.0f, statFontSz, Colors.White);
        canvas.DrawString(hvdMed, new Vector2(boardX + 312.0f * boardScale, boardY + 168.0f * boardScale), _cachedGoWingsStr, HorizontalAlignment.Left, -1.0f, statFontSz, Colors.White);

        int footerFontSz = Mathf.Max(14, Mathf.RoundToInt(24.0f * uiScale));
        float footerY = Mathf.Min(safe.End.Y - 10.0f * uiScale, boardY + 322.0f * boardScale);
        string kReplay = "[SPACE] Replay   |   [M] Main Menu";
        Vector2 krSz = crispUiFont.GetStringSize(kReplay, HorizontalAlignment.Left, -1.0f, footerFontSz);

        if (_session.HighScore > 0)
        {
            if (_session.HighScore != _cachedGoBest || footerFontSz != _cachedGoBestFontSz)
            {
                _cachedGoBest = _session.HighScore;
                _cachedGoBestFontSz = footerFontSz;
                _cachedGoBestStr = $"   |   BEST: {_cachedGoBest}";
                _cachedGoBestSz = crispUiFont.GetStringSize(_cachedGoBestStr, HorizontalAlignment.Left, -1.0f, footerFontSz);
            }
            float totalW = krSz.X + _cachedGoBestSz.X;
            float startX = cx - totalW * 0.5f;
            canvas.DrawString(crispUiFont, new Vector2(startX, footerY), kReplay, HorizontalAlignment.Left, -1.0f, footerFontSz, Colors.White);
            canvas.DrawString(crispUiFont, new Vector2(startX + krSz.X, footerY), _cachedGoBestStr, HorizontalAlignment.Left, -1.0f, footerFontSz, Colors.Gold);
        }
        else
        {
            canvas.DrawString(crispUiFont, new Vector2(cx - krSz.X * 0.5f, footerY), kReplay, HorizontalAlignment.Left, -1.0f, footerFontSz, Colors.White);
        }
    }
}
