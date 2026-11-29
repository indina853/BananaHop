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
    Store,
    Settings,
    GraphicsSettings,
    Help,
    Credits,
    Controls,
    Playing,
    Paused,
    GameOver,
    Leaderboard,
    Account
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
    private readonly AccountManager _accountMgr = new AccountManager();
    private readonly LeaderboardManager _leaderboardMgr = new LeaderboardManager();

    private Rect2 _menuAccountBtnRect;
    private Rect2 _leaderboardBackBtnRect;
    private Rect2 _leaderboardUpBtnRect;
    private Rect2 _leaderboardDownBtnRect;
    private Rect2 _leaderboardFilterBtnRect;
    private bool _leaderboardFriendsOnly;
    private int _leaderboardScrollOffset;
    private Rect2 _accountBackBtnRect;
    private Rect2 _accountGoogleBtnRect;
    private Rect2 _accountAppleBtnRect;
    private Rect2 _accountEmailBtnRect;
    private Rect2 _accountLogoutBtnRect;
    private Rect2 _accountGuestBtnRect;
    private Rect2 _gameOverLeaderboardBtnRect;
    private Rect2 _gameOverAccountBtnRect;
    private string _accountFeedbackText = "";
    private Color _accountFeedbackColor = Colors.White;
    private float _accountFeedbackTimer = 0.0f;
    private GameState _leaderboardReturnState = GameState.Menu;
    private GameState _accountReturnState = GameState.Menu;
    private Rect2 _origSettingsLeaderboardRect;

    private enum ControlsTab { Keyboard, Gamepad }
    private ControlsTab _controlsTab = ControlsTab.Keyboard;
    private int _rebindingJoyActionIndex = -1;
    private Rect2 _controlsTabKeyboardRect;
    private Rect2 _controlsTabGamepadRect;
    private readonly Rect2[] _controlsJoyRowRects = new Rect2[5];
    private readonly Rect2[] _controlsJoyBtnRects = new Rect2[5];

    private CanvasDrawProxy _worldCanvas;
    private CanvasDrawProxy _uiSpriteCanvas;
    private CanvasDrawProxy _hudTextCanvas;
    private ShaderMaterial _worldUpscaleMat;
    private ShaderMaterial _uiUpscaleMat;

    private KeyCaptureState _captureState = KeyCaptureState.Idle;
    private float _captureFeedbackTimer = 0.0f;
    private Rect2 _keybindBtnRect;

    private IPlatformServices _platform;
    private SeasonType _season;

    private AssetManager _assetMgr;
    private LevelManager _levelMgr;
    private Hero _hero;
    private readonly CameraController _camera = new CameraController();
    private readonly ComboTracker _combo = new ComboTracker();
    private readonly MissionManager _missions = new MissionManager();
    private readonly ReplayRecorder _replayRecorder = new ReplayRecorder();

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
    private bool _isExiting;

    private Rect2 _playBtnRect;
    private Rect2 _replayBtnRect;
    private Rect2 _mainMenuBtnRect;
    private Rect2 _pauseBtnRect;
    private Rect2 _resumeBtnRect;
    private Rect2 _restartPauseBtnRect;
    private Rect2 _quitPauseBtnRect;
    private Rect2 _buyWingsBtnRect;
    private Rect2 _storeBtnRect;
    private Rect2 _storeExitBtnRect;
    private Rect2 _storeLeftBtnRect;
    private Rect2 _storeRightBtnRect;
    private Rect2 _storeActionBtnRect;
    private Rect2 _storePowerupsTabRect;
    private Rect2 _storeCostumesTabRect;
    private Rect2 _storeCoinsTabRect;
    private Rect2 _settingsBtnRect;
    private Rect2 _origSettingsHelpRect;
    private Rect2 _origSettingsSoundRect;
    private Rect2 _origSettingsCreditsRect;
    private Rect2 _origSettingsControlsRect;
    private Rect2 _origSettingsGraphicsRect;
    private Rect2 _origSettingsBackRect;
    private static readonly RemapAction[] ControlsActions =
    {
        RemapAction.MonkeyJump,
        RemapAction.PigJump,
        RemapAction.SmartJump,
        RemapAction.Pause,
        RemapAction.Store,
        RemapAction.Settings
    };

    private readonly Rect2[] _controlsRowRects = new Rect2[6];
    private readonly Rect2[] _controlsKeyBtnRects = new Rect2[6];
    private int _controlsSelectedIndex = 0;
    private int _rebindingActionIndex = -1;
    private Rect2 _controlsBackBtnRect;
    private Rect2 _controlsResetBtnRect;
    private int _origSettingsSelectedIndex = 0;
    private GameState _graphicsReturnState = GameState.Menu;

    private Rect2 _helpLeftBtnRect;
    private Rect2 _helpRightBtnRect;
    private Rect2 _helpTutorialBtnRect;
    private Rect2 _helpBackBtnRect;
    private int _helpPageIndex = 0;
    private Rect2 _creditsBackBtnRect;

    private Rect2 _settingsExitBtnRect;
    private readonly Rect2[] _settingsRowRects = new Rect2[9];
    private readonly Rect2[] _settingsLeftRects = new Rect2[9];
    private readonly Rect2[] _settingsRightRects = new Rect2[9];
    private int _settingsSelectedIndex = 0;

    private static readonly string[] HelpPageFrames =
    {
        "help_monkey_jump.png",
        "help_pig_jump.png",
        "help_super_jump.png"
    };

    private static readonly string[] SettingsRowLabels =
    {
        "DISPLAY MODE",
        "RESOLUTION",
        "FRAME RATE CAP",
        "VSYNC",
        "QUALITY PRESET",
        "PARTICLES",
        "PARALLAX LAYERS",
        "TEXTURE FILTER",
        "DIAGNOSTIC HUD"
    };

    private StoreTab _storeTab = StoreTab.Powerups;
    private int _storeItemIndex = 0;
    private string _storeFeedbackText = "";
    private Color _storeFeedbackColor = Colors.White;
    private float _storeFeedbackTimer = 0.0f;

    private float _mouseInactiveTimer = 0.0f;
    private Vector2 _mousePos = new Vector2(-1000.0f, -1000.0f);
    private bool _isMouseDown;
    private int _pauseMenuIndex;
    private readonly List<int> _connectedJoypads = new List<int>(4);
    private bool _prevJoyUp;
    private bool _prevJoyDown;
    private bool _prevJoyLeft;
    private bool _prevJoyRight;
    private bool _prevJoyLb;
    private bool _prevJoyRb;
    private bool _prevJoyStore;
    private bool _prevJoyConfirm;
    private bool _prevJoyCancel;
    private bool _prevJoyStart;

    private float _lastFrameDt = 0.016f;
    private string _activeInputDevice = "Keyboard / Mouse";
    private int _lastJoyDeviceId = -1;
    private string _cachedJoyDeviceName = "";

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
    private int _cachedGoWallet = -1;
    private string _cachedGoWalletStr = "0";
    private int _cachedGoFooterWings = -1;
    private int _cachedGoFooterCoins = -1;
    private string _cachedGoFooterHint = "";

    private int _cachedMenuCoins = -1;
    private string _cachedMenuCoinsStr = "0";
    private int _cachedMenuWings = -1;
    private string _cachedMenuWingsStr = "0";

    private int _cachedStoreCoins = -1;
    private string _cachedStoreCoinsStr = "0";
    private int _cachedStoreWings = -1;
    private string _cachedStoreWingsStr = "0";
    private int _cachedStorePrice = -1;
    private string _cachedStorePriceStr = "0";
    private StoreTab _cachedStoreIndexTab = (StoreTab)(-1);
    private int _cachedStoreIndexVal = -1;
    private string _cachedStoreIndexStr = "1 / 1";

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
        GetTree().AutoAcceptQuit = false;
        Engine.PhysicsTicksPerSecond = 60;
        Engine.MaxPhysicsStepsPerFrame = 8;
        Input.JoyConnectionChanged += OnJoyConnectionChanged;
        RefreshConnectedJoypads();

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

        _worldUpscaleMat = SpriteUpscaleMaterial.Create(0.55f);
        _uiUpscaleMat = SpriteUpscaleMaterial.Create(0.45f);

        _worldCanvas = new CanvasDrawProxy
        {
            Name = "WorldCanvas",
            Material = _worldUpscaleMat,
            TextureFilter = TextureFilterEnum.LinearWithMipmapsAnisotropic
        };
        _worldCanvas.SetDrawCallback(DrawWorldLayer);
        AddChild(_worldCanvas);

        _uiSpriteCanvas = new CanvasDrawProxy
        {
            Name = "UiSpriteCanvas",
            Material = _uiUpscaleMat,
            TextureFilter = TextureFilterEnum.LinearWithMipmapsAnisotropic
        };
        _uiSpriteCanvas.SetDrawCallback(DrawUiSpriteLayer);
        AddChild(_uiSpriteCanvas);

        _hudTextCanvas = new CanvasDrawProxy
        {
            Name = "HudTextCanvas",
            TextureFilter = TextureFilterEnum.LinearWithMipmapsAnisotropic
        };
        _hudTextCanvas.SetDrawCallback(DrawHudTextLayer);
        AddChild(_hudTextCanvas);

        DisplayServer.WindowSetMinSize(new Vector2I(640, 360));
        ApplyHardwareConfig();
        if (_debugOverlay.Visible)
        {
            _auditor.PerformAudit();
        }

        LoadSaveData();
        _season = SeasonalResolver.ResolveSeason(_session.EquippedCostumeId);
        _hero.Season = _season;
        _state = GameState.Loading;
        _loadingTimer = 0.0f;

        GameLog.Info("Main", $"Initialized with Season: {_season}, Costume: {_session.EquippedCostumeId}, Quality: {_quality.CurrentTier}");
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest || what == NotificationCrash)
        {
            QuitApplication();
        }
        else if (what == NotificationExitTree && !_isExiting)
        {
            _isExiting = true;
            SaveGameData();
            _assetMgr?.StopAllAudio();
        }
        else if (what == NotificationApplicationFocusIn || what == NotificationWMWindowFocusIn)
        {
            SetMouseState(_state != GameState.Playing || _mouseInactiveTimer < MouseHideDelay);
        }
    }

    private void QuitApplication()
    {
        if (_isExiting)
        {
            return;
        }

        _isExiting = true;
        SaveGameData();
        _inputConfig.Save();
        _assetMgr?.StopAllAudio();
        GetTree()?.Quit();
    }

    private void OnJoyConnectionChanged(long device, bool connected)
    {
        RefreshConnectedJoypads();
        _inputRouter.RefreshJoypads();
        GameLog.Info("Input", $"Joypad {device} {(connected ? "connected" : "disconnected")}");
    }

    private void RefreshConnectedJoypads()
    {
        _connectedJoypads.Clear();
        Godot.Collections.Array<int> pads = Input.GetConnectedJoypads();
        for (int i = 0; i < pads.Count; i++)
        {
            _connectedJoypads.Add(pads[i]);
        }
        if (_connectedJoypads.Count == 0)
        {
            _connectedJoypads.Add(0);
        }
    }

    private static bool IsNintendoJoypad(int joyId)
    {
        string name = Input.GetJoyName(joyId);
        if (string.IsNullOrEmpty(name))
        {
            return false;
        }

        return name.Contains("Nintendo", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("Switch", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("Joy-Con", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("Pro Controller", StringComparison.OrdinalIgnoreCase);
    }

    private string GetJoypadDisplayName(int joyId)
    {
        if (joyId == _lastJoyDeviceId && !string.IsNullOrEmpty(_cachedJoyDeviceName))
        {
            return _cachedJoyDeviceName;
        }

        string raw = Input.GetJoyName(joyId);
        _lastJoyDeviceId = joyId;
        _cachedJoyDeviceName = string.IsNullOrEmpty(raw) ? $"Gamepad #{joyId}" : raw;
        return _cachedJoyDeviceName;
    }

    private bool IsAnyJumpInputDown()
    {
        if (_state == GameState.Playing)
        {
            return _inputRouter.IsJumpDown;
        }

        if (Input.IsKeyPressed(_inputConfig.PrimaryJumpKey))
        {
            return true;
        }

        for (int i = 0; i < _connectedJoypads.Count; i++)
        {
            if (Input.IsJoyButtonPressed(_connectedJoypads[i], _inputConfig.JumpJoyButton))
            {
                return true;
            }
        }

        return false;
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
            string equippedCostume = StoreCatalog.DefaultCostumeId;
            List<string> unlockedCostumes = new List<string>();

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
            if (root.TryGetProperty("equipped_costume", out JsonElement eqEl) && eqEl.ValueKind == JsonValueKind.String)
            {
                equippedCostume = eqEl.GetString() ?? StoreCatalog.DefaultCostumeId;
            }
            if (root.TryGetProperty("unlocked_costumes", out JsonElement unlEl) && unlEl.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in unlEl.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        string id = item.GetString();
                        if (!string.IsNullOrEmpty(id))
                        {
                            unlockedCostumes.Add(id);
                        }
                    }
                }
            }

            int totalBananas = 0;
            if (root.TryGetProperty("total_bananas", out JsonElement tbEl) && tbEl.ValueKind == JsonValueKind.Number)
            {
                totalBananas = tbEl.GetInt32();
            }

            _session.SetSavedStats(hs, tc, wings, streak, unlockedCostumes, equippedCostume, totalBananas);
            if (_accountMgr.IsLoggedIn)
            {
                _accountMgr.ApplyToSession(_session);
            }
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
            List<string> unlockedList = new List<string>(_session.UnlockedCostumes);
            unlockedList.Sort(StringComparer.OrdinalIgnoreCase);

            var data = new
            {
                version = 4,
                high_score = _session.HighScore,
                total_coins = _session.TotalCoins,
                total_bananas = _session.TotalBananasCollected,
                wings_count = _session.WingsCount,
                record_streak = _session.RecordStreak,
                equipped_costume = _session.EquippedCostumeId,
                unlocked_costumes = unlockedList
            };
            string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
            string dir = Path.GetDirectoryName(globalSave);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, globalSave, true);
            _accountMgr.SyncFromSession(_session);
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
        SetMouseState(true);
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
        _camera.Reset();
        _combo.Reset();
        _replayRecorder.Start((ulong)DateTime.UtcNow.Ticks, _season);
        _prevBgXMountains = _bgXMountains;
        _prevBgXHills = _bgXHills;
        _prevBgXTrees = _bgXTrees;
        _prevBgXGrass = _bgXGrass;
        _assetMgr.PlayMusic("BabyMonkeyLoopable.mp3", true);
    }

    private void OpenStore(StoreTab initialTab = StoreTab.Powerups)
    {
        _state = GameState.Store;
        _storeTab = initialTab;
        _storeItemIndex = 0;
        _storeFeedbackText = "";
        _storeFeedbackTimer = 0.0f;
        _captureState = KeyCaptureState.Idle;
        _captureFeedbackTimer = 0.0f;
        _inputRouter.Reset();
        _mouseInactiveTimer = 0.0f;
        SetMouseState(true);
    }

    private void SelectStoreTab(StoreTab tab)
    {
        if (_storeTab == tab)
        {
            return;
        }

        _storeTab = tab;
        _storeItemIndex = 0;
        _storeFeedbackText = "";
        _storeFeedbackTimer = 0.0f;
    }

    private void StepStoreItem(int delta)
    {
        _storeItemIndex = StoreCatalog.WrapIndex(_storeTab, _storeItemIndex + delta);
        _storeFeedbackText = "";
        _storeFeedbackTimer = 0.0f;
    }

    private void SetMouseState(bool visible)
    {
        bool shouldConfine = _state == GameState.Playing && _inputConfig.DisplayMode == DisplayModeOption.Borderless;

        if (visible)
        {
            Input.MouseModeEnum target = shouldConfine ? Input.MouseModeEnum.Confined : Input.MouseModeEnum.Visible;
            if (Input.MouseMode != target)
            {
                Input.MouseMode = target;
            }
        }
        else
        {
            Input.MouseModeEnum target = shouldConfine ? Input.MouseModeEnum.ConfinedHidden : Input.MouseModeEnum.Hidden;
            if (Input.MouseMode != target)
            {
                Input.MouseMode = target;
            }
        }
    }

    private void SetStoreFeedback(string text, Color color, float duration = 2.0f)
    {
        _storeFeedbackText = text;
        _storeFeedbackColor = color;
        _storeFeedbackTimer = duration;
    }

    private void ExecuteStoreAction()
    {
        StoreItem item = StoreCatalog.GetItem(_storeTab, _storeItemIndex);
        if (item == null)
        {
            return;
        }

        bool unlocked = item.Kind == StoreItemKind.Costume && _session.IsCostumeUnlocked(item.Id);
        bool equipped = item.Kind == StoreItemKind.Costume && _session.IsCostumeEquipped(item.Id);
        StoreAction action = StoreCatalog.ResolveAction(item, _session.TotalCoins, _session.TotalBananasCollected, unlocked, equipped);

        switch (action)
        {
            case StoreAction.Buy:
                if (item.Kind == StoreItemKind.Powerup)
                {
                    if (_session.TryBuyWings(item.Price))
                    {
                        _assetMgr.PlaySound("coins_spent.wav");
                        SaveGameData();
                        SetStoreFeedback("PURCHASED ANGEL WINGS!", Colors.LimeGreen);
                    }
                }
                else if (item.Kind == StoreItemKind.Costume)
                {
                    if (_session.TryBuyCostume(item.Id, item.Price))
                    {
                        SeasonalResolver.UseOverride = false;
                        _season = SeasonalResolver.ResolveSeason(_session.EquippedCostumeId);
                        _hero.Season = _season;
                        _assetMgr.PlaySound("coins_spent.wav");
                        _assetMgr.PlaySound("costume_equip.wav");
                        SaveGameData();
                        SetStoreFeedback($"UNLOCKED & EQUIPPED {item.Title}!", Colors.LimeGreen, 2.2f);
                    }
                }
                else if (item.Kind == StoreItemKind.CoinPack)
                {
                    if (_session.TryExchangeBananasForCoins(item.Price, item.GrantAmount))
                    {
                        _assetMgr.PlaySound("coins_purchased.wav");
                        SaveGameData();
                        SetStoreFeedback($"EXCHANGED {item.Price} BANANAS FOR +{item.GrantAmount:N0} BUCKS!", Colors.Gold, 2.2f);
                    }
                }
                break;

            case StoreAction.Equip:
                if (_session.TryEquipCostume(item.Id))
                {
                    SeasonalResolver.UseOverride = false;
                    _season = SeasonalResolver.ResolveSeason(_session.EquippedCostumeId);
                    _hero.Season = _season;
                    _assetMgr.PlaySound("costume_equip.wav");
                    SaveGameData();
                    SetStoreFeedback($"EQUIPPED {item.Title}!", Colors.LimeGreen, 1.8f);
                }
                break;

            case StoreAction.Unequip:
                _session.UnequipCostume();
                SeasonalResolver.UseOverride = false;
                _season = SeasonalResolver.ResolveSeason(_session.EquippedCostumeId);
                _hero.Season = _season;
                _assetMgr.PlaySound("costume_equip.wav");
                SaveGameData();
                SetStoreFeedback("UNEQUIPPED COSTUME", Colors.Yellow, 1.8f);
                break;

            case StoreAction.InsufficientFunds:
                _assetMgr.PlaySound("splat8.wav");
                if (item.Kind == StoreItemKind.CoinPack)
                {
                    int neededBananas = Math.Max(1, item.Price - _session.TotalBananasCollected);
                    SetStoreFeedback($"NEED {neededBananas} MORE BANANAS!", Colors.OrangeRed);
                }
                else
                {
                    int neededCoins = Math.Max(1, item.Price - _session.TotalCoins);
                    SetStoreFeedback($"NEED {neededCoins} MORE MONKEY BUCKS!", Colors.OrangeRed);
                }
                break;
        }
    }

    private void HandleGameOverWingsAction()
    {
        if (_session.WingsCount > 0)
        {
            ReviveFromGameOver();
        }
        else if (_session.TryBuyWings(StoreCatalog.AngelWingsPrice))
        {
            _assetMgr.PlaySound("coins_spent.wav");
            SaveGameData();
        }
        else
        {
            _assetMgr.PlaySound("splat8.wav");
        }
    }

    private void ReviveFromGameOver()
    {
        if (!_session.TryUseWings())
        {
            return;
        }

        float clearMinX = _levelMgr.CurrentWorldX - 120.0f;
        float clearMaxX = _levelMgr.CurrentWorldX + 360.0f;
        for (int i = 0; i < _levelMgr.ActiveEntities.Count; i++)
        {
            LevelItem ent = _levelMgr.ActiveEntities[i];
            if (ent.IsObstacle && !ent.Exploded && ent.WorldX >= clearMinX && ent.WorldX <= clearMaxX)
            {
                ent.Exploded = true;
            }
        }

        _hero.ReviveWithWings();
        SaveGameData();

        _state = GameState.Playing;
        _smartControlledPig = false;
        _smartControlledMonkey = false;
        _inputRouter.Reset();
        _clock.Reset();
        _mouseInactiveTimer = 0.0f;
        _assetMgr.PlayMusic("BabyMonkeyLoopable.mp3", true);
    }

    private void TriggerGameOver()
    {
        _state = GameState.GameOver;
        _smartControlledPig = false;
        _smartControlledMonkey = false;
        _inputRouter.Reset();
        _mouseInactiveTimer = 0.0f;
        SetMouseState(true);
        _session.EndRun();
        SaveGameData();
        _leaderboardMgr.SubmitScore(
            _accountMgr.CurrentUser?.Id,
            _accountMgr.CurrentUser?.DisplayName,
            _session.Score,
            _session.TotalBananasCollected,
            _session.EquippedCostumeId
        );
        _platform.SubmitScore("leaderboard_high_score", _session.HighScore, null);
        _assetMgr.StopMusic();
        _assetMgr.PlaySound("Baby Monkey Outro (v2).wav");
    }

    private void ApplyHardwareConfig()
    {
        Engine.MaxFps = _inputConfig.FrameRateLimit;
        _debugOverlay.Visible = _inputConfig.ShowTelemetryOverlay;
        _debugOverlay.ForceRefresh();

        _quality.ApplyTier(_inputConfig.GraphicsTier);
        _quality.SetParticlesEnabled(_inputConfig.ParticlesEnabled);
        _quality.SetFullParallax(_inputConfig.FullParallax);

        if (_worldCanvas != null && _uiSpriteCanvas != null && _hudTextCanvas != null)
        {
            switch (_inputConfig.TextureFilter)
            {
                case TextureFilterOption.HighQuality:
                    _worldCanvas.Material = _worldUpscaleMat;
                    _uiSpriteCanvas.Material = _uiUpscaleMat;
                    _worldCanvas.TextureFilter = TextureFilterEnum.LinearWithMipmapsAnisotropic;
                    _uiSpriteCanvas.TextureFilter = TextureFilterEnum.LinearWithMipmapsAnisotropic;
                    _hudTextCanvas.TextureFilter = TextureFilterEnum.LinearWithMipmapsAnisotropic;
                    break;
                case TextureFilterOption.Standard:
                    _worldCanvas.Material = null;
                    _uiSpriteCanvas.Material = null;
                    _worldCanvas.TextureFilter = TextureFilterEnum.Linear;
                    _uiSpriteCanvas.TextureFilter = TextureFilterEnum.Linear;
                    _hudTextCanvas.TextureFilter = TextureFilterEnum.Linear;
                    break;
                case TextureFilterOption.Nearest:
                    _worldCanvas.Material = null;
                    _uiSpriteCanvas.Material = null;
                    _worldCanvas.TextureFilter = TextureFilterEnum.Nearest;
                    _uiSpriteCanvas.TextureFilter = TextureFilterEnum.Nearest;
                    _hudTextCanvas.TextureFilter = TextureFilterEnum.Nearest;
                    break;
            }
        }

        AudioServer.SetBusMute(0, _inputConfig.SoundMuted);

        if (DisplayServer.GetName() == "headless")
        {
            return;
        }

        DisplayServer.WindowSetVsyncMode(_inputConfig.VSyncEnabled ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);

        int screen = DisplayServer.WindowGetCurrentScreen();
        Vector2I screenPos = DisplayServer.ScreenGetPosition(screen);
        Vector2I screenSize = DisplayServer.ScreenGetSize(screen);

        if (_inputConfig.DisplayMode == DisplayModeOption.Borderless)
        {
            DisplayServer.WindowSetCurrentScreen(screen);
            DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, true);
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
            if (screenSize.X > 0 && screenSize.Y > 0)
            {
                DisplayServer.WindowSetPosition(screenPos);
                DisplayServer.WindowSetSize(screenSize);
            }
        }
        else
        {
            DisplayServer.WindowSetCurrentScreen(screen);
            DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, false);
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
            ApplyWindowedResolution(_inputConfig.ResolutionWidth, _inputConfig.ResolutionHeight, screen);
        }

        SetMouseState(_state != GameState.Playing || _mouseInactiveTimer < MouseHideDelay);
    }

    private static void ApplyWindowedResolution(int width, int height, int screen)
    {
        Rect2I usable = DisplayServer.ScreenGetUsableRect(screen);
        int targetW = width;
        int targetH = height;
        if (usable.Size.X > 0 && usable.Size.Y > 0)
        {
            int marginX = 80;
            int marginY = 90;
            int maxW = usable.Size.X > marginX ? usable.Size.X - marginX : usable.Size.X;
            int maxH = usable.Size.Y > marginY ? usable.Size.Y - marginY : usable.Size.Y;

            if (targetW > maxW || targetH > maxH)
            {
                float fit = Mathf.Min((float)maxW / targetW, (float)maxH / targetH);
                targetW = Mathf.Max(640, Mathf.RoundToInt(targetW * fit));
                targetH = Mathf.Max(360, Mathf.RoundToInt(targetH * fit));
            }

            Vector2I pos = new Vector2I(
                usable.Position.X + (usable.Size.X - targetW) / 2,
                usable.Position.Y + (usable.Size.Y - targetH) / 2
            );
            pos.Y = Mathf.Max(usable.Position.Y + 36, pos.Y);

            DisplayServer.WindowSetSize(new Vector2I(targetW, targetH));
            DisplayServer.WindowSetPosition(pos);
        }
        else
        {
            DisplayServer.WindowSetSize(new Vector2I(targetW, targetH));
        }
    }

    private void SetWindowResolutionPreset(int width, int height)
    {
        _inputConfig.DisplayMode = DisplayModeOption.Windowed;
        _inputConfig.ResolutionWidth = width;
        _inputConfig.ResolutionHeight = height;
        ApplyHardwareConfig();
        _inputConfig.Save();
    }

    private void ToggleFullscreen()
    {
        _inputConfig.DisplayMode = _inputConfig.DisplayMode == DisplayModeOption.Borderless
            ? DisplayModeOption.Windowed
            : DisplayModeOption.Borderless;
        ApplyHardwareConfig();
        _inputConfig.Save();
    }

    private void OpenSettings()
    {
        _state = GameState.Settings;
        _origSettingsSelectedIndex = 0;
        _captureState = KeyCaptureState.Idle;
        _captureFeedbackTimer = 0.0f;
        _inputRouter.Reset();
        _mouseInactiveTimer = 0.0f;
        SetMouseState(true);
    }

    private void OpenGraphicsSettings(GameState returnState)
    {
        _graphicsReturnState = returnState;
        _state = GameState.GraphicsSettings;
        _settingsSelectedIndex = 0;
        _captureState = KeyCaptureState.Idle;
        _captureFeedbackTimer = 0.0f;
        _inputRouter.Reset();
        _mouseInactiveTimer = 0.0f;
        SetMouseState(true);
    }

    private void OpenHelp()
    {
        _state = GameState.Help;
        _helpPageIndex = 0;
        _inputRouter.Reset();
        _mouseInactiveTimer = 0.0f;
        SetMouseState(true);
    }

    private void OpenCredits()
    {
        _state = GameState.Credits;
        _inputRouter.Reset();
        _mouseInactiveTimer = 0.0f;
        SetMouseState(true);
    }

    private void OpenControls()
    {
        _state = GameState.Controls;
        _controlsTab = ControlsTab.Keyboard;
        _controlsSelectedIndex = 0;
        _rebindingActionIndex = -1;
        _rebindingJoyActionIndex = -1;
        _inputRouter.Reset();
        _mouseInactiveTimer = 0.0f;
        SetMouseState(true);
    }

    private void OpenLeaderboard(GameState returnState)
    {
        _leaderboardReturnState = returnState;
        _leaderboardScrollOffset = 0;
        _state = GameState.Leaderboard;
        _inputRouter.Reset();
        _mouseInactiveTimer = 0.0f;
        SetMouseState(true);
    }

    private void ScrollLeaderboard(int delta)
    {
        int total = _leaderboardMgr.GetEntryCount(_accountMgr.CurrentUser?.Id, _leaderboardFriendsOnly);
        int maxOffset = Math.Max(0, total - 6);
        int newOffset = Math.Clamp(_leaderboardScrollOffset + delta, 0, maxOffset);
        if (newOffset != _leaderboardScrollOffset)
        {
            _leaderboardScrollOffset = newOffset;
            _assetMgr.PlaySound("coin.wav");
        }
    }

    private void ToggleLeaderboardFilter()
    {
        _leaderboardFriendsOnly = !_leaderboardFriendsOnly;
        _leaderboardScrollOffset = 0;
        _assetMgr.PlaySound("coin.wav");
    }

    private void OpenAccount(GameState returnState)
    {
        _accountReturnState = returnState;
        _state = GameState.Account;
        _accountFeedbackText = "";
        _accountFeedbackTimer = 0.0f;
        _inputRouter.Reset();
        _mouseInactiveTimer = 0.0f;
        SetMouseState(true);
    }

    private void SetAccountFeedback(string text, Color color, float duration = 2.5f)
    {
        _accountFeedbackText = text;
        _accountFeedbackColor = color;
        _accountFeedbackTimer = duration;
    }

    private void ExecuteGoogleLogin()
    {
        if (_accountMgr.LoginWithGoogle("player@gmail.com", "Google Rider", out string err))
        {
            _accountMgr.ApplyToSession(_session);
            SaveGameData();
            SetAccountFeedback("Signed in with Google! Cloud synced.", new Color(0.3f, 1.0f, 0.4f));
            _assetMgr.PlaySound("coin.wav");
        }
        else
        {
            SetAccountFeedback(err, Colors.Red);
            _assetMgr.PlaySound("splat8.wav");
        }
    }

    private void ExecuteAppleLogin()
    {
        if (_accountMgr.LoginWithApple("rider@icloud.com", "Apple Rider", out string err))
        {
            _accountMgr.ApplyToSession(_session);
            SaveGameData();
            SetAccountFeedback("Signed in with Apple! Cloud synced.", new Color(0.3f, 1.0f, 0.4f));
            _assetMgr.PlaySound("coin.wav");
        }
        else
        {
            SetAccountFeedback(err, Colors.Red);
            _assetMgr.PlaySound("splat8.wav");
        }
    }

    private void ExecuteEmailLogin()
    {
        string defaultEmail = "rider@babymonkey.com";
        string defaultPass = "rider2026";
        string defaultName = "Monkey Rider";

        bool ok = _accountMgr.Login(defaultEmail, defaultPass, out string err);
        if (!ok)
        {
            ok = _accountMgr.Register(defaultEmail, defaultPass, defaultName, out err);
        }

        if (ok)
        {
            _accountMgr.ApplyToSession(_session);
            SaveGameData();
            SetAccountFeedback("Signed in via Email! Cloud synced.", new Color(0.3f, 1.0f, 0.4f));
            _assetMgr.PlaySound("coin.wav");
        }
        else
        {
            SetAccountFeedback(err, Colors.Red);
            _assetMgr.PlaySound("splat8.wav");
        }
    }

    private void ExecuteLogout()
    {
        _accountMgr.Logout();
        SaveGameData();
        SetAccountFeedback("Logged out to Guest Rider.", Colors.Orange);
        _assetMgr.PlaySound("coins_spent.wav");
    }

    private void ExecuteGuestLogin()
    {
        _accountMgr.PlayAsGuest();
        SaveGameData();
        SetAccountFeedback("Playing as Local Guest.", Colors.LightGray);
        _assetMgr.PlaySound("coin.wav");
    }

    private void ToggleSoundMuted()
    {
        _inputConfig.SoundMuted = !_inputConfig.SoundMuted;
        AudioServer.SetBusMute(0, _inputConfig.SoundMuted);
        _inputConfig.Save();
        if (!_inputConfig.SoundMuted)
        {
            _assetMgr.PlaySound("coin.wav");
        }
    }

    private void ToggleTutorialEnabled()
    {
        _inputConfig.TutorialEnabled = !_inputConfig.TutorialEnabled;
        _inputConfig.Save();
        _assetMgr.PlaySound("coin.wav");
    }

    private void ExecuteOrigSettingsSelection()
    {
        switch (_origSettingsSelectedIndex)
        {
            case 0:
                OpenHelp();
                break;
            case 1:
                ToggleSoundMuted();
                break;
            case 2:
                OpenCredits();
                break;
            case 3:
                OpenLeaderboard(GameState.Settings);
                break;
            case 4:
                OpenControls();
                break;
            case 5:
                OpenGraphicsSettings(GameState.Settings);
                break;
            case 6:
                StartMenu();
                break;
        }
    }

    private void AdjustSettingRow(int rowIndex, int delta)
    {
        switch (rowIndex)
        {
            case 0:
                _inputConfig.CycleDisplayMode(delta);
                break;
            case 1:
                _inputConfig.CycleResolution(delta);
                break;
            case 2:
                _inputConfig.CycleFrameRateLimit(delta);
                break;
            case 3:
                _inputConfig.VSyncEnabled = !_inputConfig.VSyncEnabled;
                break;
            case 4:
                _inputConfig.CycleGraphicsTier(delta);
                break;
            case 5:
                _inputConfig.ParticlesEnabled = !_inputConfig.ParticlesEnabled;
                break;
            case 6:
                _inputConfig.FullParallax = !_inputConfig.FullParallax;
                break;
            case 7:
                _inputConfig.CycleTextureFilter(delta);
                break;
            case 8:
                _inputConfig.ShowTelemetryOverlay = !_inputConfig.ShowTelemetryOverlay;
                break;
        }

        ApplyHardwareConfig();
        if (_debugOverlay.Visible)
        {
            _auditor.PerformAudit();
            _telemetry.RecordFrame(_lastFrameDt);
        }
        _inputConfig.Save();
        _assetMgr.PlaySound("coin.wav");
    }

    private string GetSettingValueLabel(int rowIndex)
    {
        return rowIndex switch
        {
            0 => _inputConfig.GetDisplayModeLabel(),
            1 => _inputConfig.GetResolutionLabel(),
            2 => _inputConfig.GetFrameRateLabel(),
            3 => _inputConfig.VSyncEnabled ? "On" : "Off",
            4 => _inputConfig.GraphicsTier.ToString(),
            5 => _inputConfig.ParticlesEnabled ? "Enabled" : "Disabled",
            6 => _inputConfig.FullParallax ? "Full" : "Simple",
            7 => _inputConfig.GetTextureFilterLabel(),
            8 => _inputConfig.ShowTelemetryOverlay ? "Visible" : "Hidden",
            _ => ""
        };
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
                SetMouseState(true);
            }
        }
        else if (@event is InputEventMouseButton mouseBtn)
        {
            _activeInputDevice = "Keyboard / Mouse";
            _mousePos = GetLocalMousePosition();
            _isMouseDown = mouseBtn.Pressed;
            _mouseInactiveTimer = 0.0f;
            SetMouseState(true);
        }
        else if (@event is InputEventJoypadButton joyBtnEvent && joyBtnEvent.Pressed)
        {
            _activeInputDevice = GetJoypadDisplayName(joyBtnEvent.Device);
            if (_state == GameState.Controls && _controlsTab == ControlsTab.Gamepad && _rebindingJoyActionIndex >= 0)
            {
                if (joyBtnEvent.ButtonIndex != JoyButton.Back || InputBindingConfig.JoypadActions[_rebindingJoyActionIndex] == RemapAction.Pause)
                {
                    _inputConfig.SetJoyButtonForAction(InputBindingConfig.JoypadActions[_rebindingJoyActionIndex], joyBtnEvent.ButtonIndex);
                    _inputConfig.Save();
                    _rebindingJoyActionIndex = -1;
                    _assetMgr.PlaySound("coin.wav");
                }
                else
                {
                    _rebindingJoyActionIndex = -1;
                    _assetMgr.PlaySound("splat8.wav");
                }
                return;
            }
        }
        else if (@event is InputEventJoypadMotion joyMotionEvent && Mathf.Abs(joyMotionEvent.AxisValue) > 0.35f)
        {
            _activeInputDevice = GetJoypadDisplayName(joyMotionEvent.Device);
        }

        if (@event is InputEventKey keyEvent && keyEvent.Pressed && !keyEvent.Echo)
        {
            _activeInputDevice = "Keyboard / Mouse";
            if (_state == GameState.Playing)
            {
                _mouseInactiveTimer += 0.8f;
            }

            if (_state == GameState.Controls)
            {
                if (_controlsTab == ControlsTab.Gamepad && _rebindingJoyActionIndex >= 0)
                {
                    if (keyEvent.Keycode == Key.Escape)
                    {
                        _rebindingJoyActionIndex = -1;
                        _assetMgr.PlaySound("splat8.wav");
                    }
                    return;
                }

                if (_controlsTab == ControlsTab.Keyboard && _rebindingActionIndex >= 0)
                {
                    if (keyEvent.Keycode == Key.Escape && ControlsActions[_rebindingActionIndex] != RemapAction.Pause)
                    {
                        _rebindingActionIndex = -1;
                        _assetMgr.PlaySound("splat8.wav");
                    }
                    else if (keyEvent.Keycode != Key.None && keyEvent.Keycode != Key.F1 && keyEvent.Keycode != Key.F2 && keyEvent.Keycode != Key.F3 && keyEvent.Keycode != Key.F11)
                    {
                        _inputConfig.SetKeyForAction(ControlsActions[_rebindingActionIndex], keyEvent.Keycode);
                        _inputConfig.Save();
                        _rebindingActionIndex = -1;
                        _assetMgr.PlaySound("coin.wav");
                    }
                    return;
                }
            }

            if (keyEvent.Keycode == Key.F3 || keyEvent.Keycode == Key.F1)
            {
                _debugOverlay.Toggle();
                _inputConfig.ShowTelemetryOverlay = _debugOverlay.Visible;
                _inputConfig.Save();
                if (_debugOverlay.Visible)
                {
                    _auditor.PerformAudit();
                    _telemetry.RecordFrame(_lastFrameDt);
                }
            }
            else if (keyEvent.Keycode == Key.F2)
            {
                _season = (SeasonType)(((int)_season + 1) % SeasonalResolver.SeasonCount);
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
                else if (_state == GameState.Store && keyEvent.Keycode == Key.Escape)
                {
                    StartMenu();
                }
                else if (_state == GameState.Settings && keyEvent.Keycode == Key.Escape)
                {
                    StartMenu();
                }
                else if (_state == GameState.GraphicsSettings && keyEvent.Keycode == Key.Escape)
                {
                    if (_graphicsReturnState == GameState.Settings)
                    {
                        OpenSettings();
                    }
                    else
                    {
                        StartMenu();
                    }
                }
                else if ((_state == GameState.Help || _state == GameState.Credits || _state == GameState.Controls) && keyEvent.Keycode == Key.Escape)
                {
                    OpenSettings();
                }
                else if (_state == GameState.GameOver && keyEvent.Keycode == Key.Escape)
                {
                    StartMenu();
                }
                else if (_state == GameState.Leaderboard && keyEvent.Keycode == Key.Escape)
                {
                    if (_leaderboardReturnState == GameState.GameOver)
                    {
                        _state = GameState.GameOver;
                    }
                    else
                    {
                        StartMenu();
                    }
                }
                else if (_state == GameState.Account && keyEvent.Keycode == Key.Escape)
                {
                    if (_accountReturnState == GameState.GameOver)
                    {
                        _state = GameState.GameOver;
                    }
                    else
                    {
                        StartMenu();
                    }
                }
                else if (_state == GameState.Menu && keyEvent.Keycode == Key.Escape)
                {
                    QuitApplication();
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
                if (keyEvent.Keycode == Key.S)
                {
                    OpenStore();
                }
                else if (keyEvent.Keycode == Key.O)
                {
                    OpenSettings();
                }
                else if (keyEvent.Keycode == Key.G)
                {
                    OpenGraphicsSettings(GameState.Menu);
                }
                else if (keyEvent.Keycode == Key.L)
                {
                    OpenLeaderboard(GameState.Menu);
                }
                else if (keyEvent.Keycode == Key.A)
                {
                    OpenAccount(GameState.Menu);
                }
                else if (keyEvent.Keycode == Key.Space || keyEvent.Keycode == Key.Enter)
                {
                    StartGame();
                }
            }
            else if (_state == GameState.Settings)
            {
                if (keyEvent.Keycode == Key.Escape || keyEvent.Keycode == Key.B)
                {
                    StartMenu();
                }
                else if (keyEvent.Keycode == Key.G)
                {
                    OpenGraphicsSettings(GameState.Settings);
                }
                else if (keyEvent.Keycode == Key.K)
                {
                    OpenControls();
                }
                else if (keyEvent.Keycode == Key.M)
                {
                    ToggleSoundMuted();
                }
                else if (keyEvent.Keycode == Key.H)
                {
                    OpenHelp();
                }
                else if (keyEvent.Keycode == Key.C)
                {
                    OpenCredits();
                }
                else if (keyEvent.Keycode == Key.L)
                {
                    OpenLeaderboard(GameState.Settings);
                }
                else if (keyEvent.Keycode == Key.Left || keyEvent.Keycode == Key.A)
                {
                    _origSettingsSelectedIndex = (_origSettingsSelectedIndex + 6) % 7;
                }
                else if (keyEvent.Keycode == Key.Right || keyEvent.Keycode == Key.D)
                {
                    _origSettingsSelectedIndex = (_origSettingsSelectedIndex + 1) % 7;
                }
                else if (keyEvent.Keycode == Key.Up || keyEvent.Keycode == Key.W)
                {
                    _origSettingsSelectedIndex = (_origSettingsSelectedIndex + 6) % 7;
                }
                else if (keyEvent.Keycode == Key.Down || keyEvent.Keycode == Key.S)
                {
                    _origSettingsSelectedIndex = (_origSettingsSelectedIndex + 1) % 7;
                }
                else if (keyEvent.Keycode == Key.Space || keyEvent.Keycode == Key.Enter)
                {
                    ExecuteOrigSettingsSelection();
                }
            }
            else if (_state == GameState.Controls)
            {
                if (keyEvent.Keycode == Key.Escape || keyEvent.Keycode == Key.B)
                {
                    OpenSettings();
                }
                else if (keyEvent.Keycode == Key.Tab)
                {
                    _controlsTab = _controlsTab == ControlsTab.Keyboard ? ControlsTab.Gamepad : ControlsTab.Keyboard;
                    _controlsSelectedIndex = 0;
                    _rebindingActionIndex = -1;
                    _rebindingJoyActionIndex = -1;
                    _assetMgr.PlaySound("coin.wav");
                }
                else if (keyEvent.Keycode == Key.Up || keyEvent.Keycode == Key.W)
                {
                    int maxIdx = _controlsTab == ControlsTab.Keyboard ? 8 : 7;
                    _controlsSelectedIndex = (_controlsSelectedIndex + maxIdx - 1) % maxIdx;
                }
                else if (keyEvent.Keycode == Key.Down || keyEvent.Keycode == Key.S)
                {
                    int maxIdx = _controlsTab == ControlsTab.Keyboard ? 8 : 7;
                    _controlsSelectedIndex = (_controlsSelectedIndex + 1) % maxIdx;
                }
                else if (keyEvent.Keycode == Key.R)
                {
                    _inputConfig.ResetToDefaults();
                    _inputConfig.Save();
                    _rebindingActionIndex = -1;
                    _rebindingJoyActionIndex = -1;
                    _assetMgr.PlaySound("coins_spent.wav");
                }
                else if (keyEvent.Keycode == Key.Space || keyEvent.Keycode == Key.Enter)
                {
                    if (_controlsTab == ControlsTab.Keyboard)
                    {
                        if (_controlsSelectedIndex < 6)
                        {
                            _rebindingActionIndex = _controlsSelectedIndex;
                            _assetMgr.PlaySound("coin.wav");
                        }
                        else if (_controlsSelectedIndex == 6)
                        {
                            _inputConfig.ResetToDefaults();
                            _inputConfig.Save();
                            _rebindingActionIndex = -1;
                            _assetMgr.PlaySound("coins_spent.wav");
                        }
                        else if (_controlsSelectedIndex == 7)
                        {
                            OpenSettings();
                        }
                    }
                    else
                    {
                        if (_controlsSelectedIndex < 5)
                        {
                            _rebindingJoyActionIndex = _controlsSelectedIndex;
                            _assetMgr.PlaySound("coin.wav");
                        }
                        else if (_controlsSelectedIndex == 5)
                        {
                            _inputConfig.ResetToDefaults();
                            _inputConfig.Save();
                            _rebindingJoyActionIndex = -1;
                            _assetMgr.PlaySound("coins_spent.wav");
                        }
                        else if (_controlsSelectedIndex == 6)
                        {
                            OpenSettings();
                        }
                    }
                }
            }
            else if (_state == GameState.GraphicsSettings)
            {
                if (keyEvent.Keycode == Key.Escape || keyEvent.Keycode == Key.M || keyEvent.Keycode == Key.B)
                {
                    if (_graphicsReturnState == GameState.Settings)
                    {
                        OpenSettings();
                    }
                    else
                    {
                        StartMenu();
                    }
                }
                else if (keyEvent.Keycode == Key.Up || keyEvent.Keycode == Key.W)
                {
                    _settingsSelectedIndex = (_settingsSelectedIndex + SettingsRowLabels.Length - 1) % SettingsRowLabels.Length;
                }
                else if (keyEvent.Keycode == Key.Down || keyEvent.Keycode == Key.S)
                {
                    _settingsSelectedIndex = (_settingsSelectedIndex + 1) % SettingsRowLabels.Length;
                }
                else if (keyEvent.Keycode == Key.Left || keyEvent.Keycode == Key.A)
                {
                    AdjustSettingRow(_settingsSelectedIndex, -1);
                }
                else if (keyEvent.Keycode == Key.Right || keyEvent.Keycode == Key.D || keyEvent.Keycode == Key.Space || keyEvent.Keycode == Key.Enter)
                {
                    AdjustSettingRow(_settingsSelectedIndex, 1);
                }
            }
            else if (_state == GameState.Help)
            {
                if (keyEvent.Keycode == Key.Escape || keyEvent.Keycode == Key.B || keyEvent.Keycode == Key.Enter || keyEvent.Keycode == Key.Space)
                {
                    OpenSettings();
                }
                else if (keyEvent.Keycode == Key.Left || keyEvent.Keycode == Key.A)
                {
                    _helpPageIndex = (_helpPageIndex + HelpPageFrames.Length - 1) % HelpPageFrames.Length;
                }
                else if (keyEvent.Keycode == Key.Right || keyEvent.Keycode == Key.D)
                {
                    _helpPageIndex = (_helpPageIndex + 1) % HelpPageFrames.Length;
                }
                else if (keyEvent.Keycode == Key.T)
                {
                    ToggleTutorialEnabled();
                }
            }
            else if (_state == GameState.Credits)
            {
                if (keyEvent.Keycode == Key.Escape || keyEvent.Keycode == Key.B || keyEvent.Keycode == Key.Enter || keyEvent.Keycode == Key.Space)
                {
                    OpenSettings();
                }
            }
            else if (_state == GameState.Store)
            {
                if (keyEvent.Keycode == Key.Escape || keyEvent.Keycode == Key.M || keyEvent.Keycode == Key.B)
                {
                    StartMenu();
                }
                else if (keyEvent.Keycode == Key.Left || keyEvent.Keycode == Key.A)
                {
                    StepStoreItem(-1);
                }
                else if (keyEvent.Keycode == Key.Right || keyEvent.Keycode == Key.D)
                {
                    StepStoreItem(1);
                }
                else if (keyEvent.Keycode == Key.Up || keyEvent.Keycode == Key.W || keyEvent.Keycode == Key.Q)
                {
                    SelectStoreTab(StoreCatalog.NextTab(_storeTab, -1));
                }
                else if (keyEvent.Keycode == Key.Down || keyEvent.Keycode == Key.S || keyEvent.Keycode == Key.E || keyEvent.Keycode == Key.Tab)
                {
                    SelectStoreTab(StoreCatalog.NextTab(_storeTab, 1));
                }
                else if (keyEvent.Keycode == Key.Space || keyEvent.Keycode == Key.Enter)
                {
                    ExecuteStoreAction();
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
                else if (keyEvent.Keycode == Key.E || keyEvent.Keycode == Key.W)
                {
                    HandleGameOverWingsAction();
                }
                else if (keyEvent.Keycode == Key.L)
                {
                    OpenLeaderboard(GameState.GameOver);
                }
                else if (keyEvent.Keycode == Key.A)
                {
                    OpenAccount(GameState.GameOver);
                }
            }
            else if (_state == GameState.Leaderboard)
            {
                if (keyEvent.Keycode == Key.Escape || keyEvent.Keycode == Key.B)
                {
                    if (_leaderboardReturnState == GameState.GameOver)
                    {
                        _state = GameState.GameOver;
                    }
                    else
                    {
                        StartMenu();
                    }
                }
                else if (keyEvent.Keycode == Key.Up || keyEvent.Keycode == Key.W)
                {
                    ScrollLeaderboard(-1);
                }
                else if (keyEvent.Keycode == Key.Down || keyEvent.Keycode == Key.S)
                {
                    ScrollLeaderboard(1);
                }
                else if (keyEvent.Keycode == Key.Tab || keyEvent.Keycode == Key.F)
                {
                    ToggleLeaderboardFilter();
                }
            }
            else if (_state == GameState.Account)
            {
                if (keyEvent.Keycode == Key.Escape || keyEvent.Keycode == Key.B)
                {
                    if (_accountReturnState == GameState.GameOver)
                    {
                        _state = GameState.GameOver;
                    }
                    else
                    {
                        StartMenu();
                    }
                }
                else if (keyEvent.Keycode == Key.Key1 || keyEvent.Keycode == Key.G)
                {
                    ExecuteGoogleLogin();
                }
                else if (keyEvent.Keycode == Key.Key2 || keyEvent.Keycode == Key.P)
                {
                    ExecuteAppleLogin();
                }
                else if (keyEvent.Keycode == Key.Key3 || keyEvent.Keycode == Key.E)
                {
                    ExecuteEmailLogin();
                }
                else if (keyEvent.Keycode == Key.Key4 || keyEvent.Keycode == Key.O)
                {
                    ExecuteLogout();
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
                if (mouseEvent.ButtonIndex == MouseButton.WheelUp)
                {
                    if (_state == GameState.Leaderboard)
                    {
                        ScrollLeaderboard(-1);
                    }
                }
                else if (mouseEvent.ButtonIndex == MouseButton.WheelDown)
                {
                    if (_state == GameState.Leaderboard)
                    {
                        ScrollLeaderboard(1);
                    }
                }
                else if (mouseEvent.ButtonIndex == MouseButton.Left)
                {
                    if (_state == GameState.Menu)
                    {
                        if (_playBtnRect.HasPoint(m))
                        {
                            StartGame();
                        }
                        else if (_storeBtnRect.HasPoint(m))
                        {
                            OpenStore();
                        }
                        else if (_settingsBtnRect.HasPoint(m))
                        {
                            OpenSettings();
                        }
                        else if (_menuAccountBtnRect.HasPoint(m))
                        {
                            OpenAccount(GameState.Menu);
                        }
                    }
                    else if (_state == GameState.Settings)
                    {
                        if (_origSettingsBackRect.HasPoint(m))
                        {
                            StartMenu();
                        }
                        else if (_origSettingsHelpRect.HasPoint(m))
                        {
                            OpenHelp();
                        }
                        else if (_origSettingsSoundRect.HasPoint(m))
                        {
                            ToggleSoundMuted();
                        }
                        else if (_origSettingsCreditsRect.HasPoint(m))
                        {
                            OpenCredits();
                        }
                        else if (_origSettingsLeaderboardRect.HasPoint(m))
                        {
                            OpenLeaderboard(GameState.Settings);
                        }
                        else if (_origSettingsControlsRect.HasPoint(m))
                        {
                            OpenControls();
                        }
                        else if (_origSettingsGraphicsRect.HasPoint(m))
                        {
                            OpenGraphicsSettings(GameState.Settings);
                        }
                    }
                    else if (_state == GameState.Controls)
                    {
                        if (_controlsTabKeyboardRect.HasPoint(m))
                        {
                            _controlsTab = ControlsTab.Keyboard;
                            _controlsSelectedIndex = 0;
                            _rebindingActionIndex = -1;
                            _rebindingJoyActionIndex = -1;
                            _assetMgr.PlaySound("coin.wav");
                        }
                        else if (_controlsTabGamepadRect.HasPoint(m))
                        {
                            _controlsTab = ControlsTab.Gamepad;
                            _controlsSelectedIndex = 0;
                            _rebindingActionIndex = -1;
                            _rebindingJoyActionIndex = -1;
                            _assetMgr.PlaySound("coin.wav");
                        }
                        else if (_rebindingActionIndex >= 0)
                        {
                            _rebindingActionIndex = -1;
                        }
                        else if (_rebindingJoyActionIndex >= 0)
                        {
                            _rebindingJoyActionIndex = -1;
                        }
                        else if (_controlsBackBtnRect.HasPoint(m))
                        {
                            OpenSettings();
                        }
                        else if (_controlsResetBtnRect.HasPoint(m))
                        {
                            _inputConfig.ResetToDefaults();
                            _inputConfig.Save();
                            _rebindingActionIndex = -1;
                            _rebindingJoyActionIndex = -1;
                            _assetMgr.PlaySound("coins_spent.wav");
                        }
                        else if (_controlsTab == ControlsTab.Keyboard)
                        {
                            for (int i = 0; i < ControlsActions.Length; i++)
                            {
                                if (_controlsKeyBtnRects[i].HasPoint(m) || _controlsRowRects[i].HasPoint(m))
                                {
                                    _controlsSelectedIndex = i;
                                    _rebindingActionIndex = i;
                                    _assetMgr.PlaySound("coin.wav");
                                    break;
                                }
                            }
                        }
                        else if (_controlsTab == ControlsTab.Gamepad)
                        {
                            for (int i = 0; i < InputBindingConfig.JoypadActions.Length; i++)
                            {
                                if (_controlsJoyBtnRects[i].HasPoint(m) || _controlsJoyRowRects[i].HasPoint(m))
                                {
                                    _controlsSelectedIndex = i;
                                    _rebindingJoyActionIndex = i;
                                    _assetMgr.PlaySound("coin.wav");
                                    break;
                                }
                            }
                        }
                    }
                    else if (_state == GameState.GraphicsSettings)
                    {
                        if (_settingsExitBtnRect.HasPoint(m))
                        {
                            if (_graphicsReturnState == GameState.Settings)
                            {
                                OpenSettings();
                            }
                            else
                            {
                                StartMenu();
                            }
                        }
                        else
                        {
                            for (int i = 0; i < SettingsRowLabels.Length; i++)
                            {
                                if (_settingsLeftRects[i].HasPoint(m))
                                {
                                    _settingsSelectedIndex = i;
                                    AdjustSettingRow(i, -1);
                                    break;
                                }
                                if (_settingsRightRects[i].HasPoint(m) || _settingsRowRects[i].HasPoint(m))
                                {
                                    _settingsSelectedIndex = i;
                                    AdjustSettingRow(i, 1);
                                    break;
                                }
                            }
                        }
                    }
                    else if (_state == GameState.Help)
                    {
                        if (_helpBackBtnRect.HasPoint(m))
                        {
                            OpenSettings();
                        }
                        else if (_helpLeftBtnRect.HasPoint(m))
                        {
                            _helpPageIndex = (_helpPageIndex + HelpPageFrames.Length - 1) % HelpPageFrames.Length;
                        }
                        else if (_helpRightBtnRect.HasPoint(m))
                        {
                            _helpPageIndex = (_helpPageIndex + 1) % HelpPageFrames.Length;
                        }
                        else if (_helpTutorialBtnRect.HasPoint(m))
                        {
                            ToggleTutorialEnabled();
                        }
                    }
                    else if (_state == GameState.Credits)
                    {
                        if (_creditsBackBtnRect.HasPoint(m))
                        {
                            OpenSettings();
                        }
                    }
                    else if (_state == GameState.Store)
                    {
                        if (_storeExitBtnRect.HasPoint(m))
                        {
                            StartMenu();
                        }
                        else if (_storePowerupsTabRect.HasPoint(m))
                        {
                            SelectStoreTab(StoreTab.Powerups);
                        }
                        else if (_storeCostumesTabRect.HasPoint(m))
                        {
                            SelectStoreTab(StoreTab.Costumes);
                        }
                        else if (_storeCoinsTabRect.HasPoint(m))
                        {
                            SelectStoreTab(StoreTab.Coins);
                        }
                        else if (_storeLeftBtnRect.HasPoint(m))
                        {
                            StepStoreItem(-1);
                        }
                        else if (_storeRightBtnRect.HasPoint(m))
                        {
                            StepStoreItem(1);
                        }
                        else if (_storeActionBtnRect.HasPoint(m))
                        {
                            ExecuteStoreAction();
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
                            HandleGameOverWingsAction();
                        }
                        else if (_gameOverLeaderboardBtnRect.HasPoint(m))
                        {
                            OpenLeaderboard(GameState.GameOver);
                        }
                        else if (_gameOverAccountBtnRect.HasPoint(m))
                        {
                            OpenAccount(GameState.GameOver);
                        }
                    }
                    else if (_state == GameState.Leaderboard)
                    {
                        if (_leaderboardBackBtnRect.HasPoint(m))
                        {
                            if (_leaderboardReturnState == GameState.GameOver)
                            {
                                _state = GameState.GameOver;
                            }
                            else
                            {
                                StartMenu();
                            }
                        }
                        else if (_leaderboardFilterBtnRect.HasPoint(m))
                        {
                            ToggleLeaderboardFilter();
                        }
                        else if (_leaderboardUpBtnRect.HasPoint(m))
                        {
                            ScrollLeaderboard(-1);
                        }
                        else if (_leaderboardDownBtnRect.HasPoint(m))
                        {
                            ScrollLeaderboard(1);
                        }
                    }
                    else if (_state == GameState.Account)
                    {
                        if (_accountBackBtnRect.HasPoint(m))
                        {
                            if (_accountReturnState == GameState.GameOver)
                            {
                                _state = GameState.GameOver;
                            }
                            else
                            {
                                StartMenu();
                            }
                        }
                        else if (_accountGoogleBtnRect.HasPoint(m))
                        {
                            ExecuteGoogleLogin();
                        }
                        else if (_accountAppleBtnRect.HasPoint(m))
                        {
                            ExecuteAppleLogin();
                        }
                        else if (_accountEmailBtnRect.HasPoint(m))
                        {
                            ExecuteEmailLogin();
                        }
                        else if (_accountLogoutBtnRect.HasPoint(m))
                        {
                            ExecuteLogout();
                        }
                        else if (_accountGuestBtnRect.HasPoint(m))
                        {
                            if (_accountMgr.IsLoggedIn)
                            {
                                _accountMgr.SyncFromSession(_session);
                                SaveGameData();
                                SetAccountFeedback("Cloud save synchronized successfully!", new Color(0.3f, 1.0f, 0.4f));
                                _assetMgr.PlaySound("coin.wav");
                            }
                            else
                            {
                                ExecuteGuestLogin();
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
            _activeInputDevice = "Touchscreen";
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
                if (_state == GameState.Menu)
                {
                    if (_playBtnRect.HasPoint(tPos))
                    {
                        StartGame();
                    }
                    else if (_storeBtnRect.HasPoint(tPos))
                    {
                        OpenStore();
                    }
                    else if (_settingsBtnRect.HasPoint(tPos))
                    {
                        OpenSettings();
                    }
                }
                else if (_state == GameState.Settings)
                {
                    if (_origSettingsBackRect.HasPoint(tPos))
                    {
                        StartMenu();
                    }
                    else if (_origSettingsHelpRect.HasPoint(tPos))
                    {
                        OpenHelp();
                    }
                    else if (_origSettingsSoundRect.HasPoint(tPos))
                    {
                        ToggleSoundMuted();
                    }
                    else if (_origSettingsCreditsRect.HasPoint(tPos))
                    {
                        OpenCredits();
                    }
                    else if (_origSettingsControlsRect.HasPoint(tPos))
                    {
                        OpenControls();
                    }
                    else if (_origSettingsGraphicsRect.HasPoint(tPos))
                    {
                        OpenGraphicsSettings(GameState.Settings);
                    }
                }
                else if (_state == GameState.Controls)
                {
                    if (_rebindingActionIndex >= 0)
                    {
                        _rebindingActionIndex = -1;
                    }
                    else if (_controlsBackBtnRect.HasPoint(tPos))
                    {
                        OpenSettings();
                    }
                    else if (_controlsResetBtnRect.HasPoint(tPos))
                    {
                        _inputConfig.ResetToDefaults();
                        _inputConfig.Save();
                        _rebindingActionIndex = -1;
                        _assetMgr.PlaySound("coins_spent.wav");
                    }
                    else
                    {
                        for (int i = 0; i < ControlsActions.Length; i++)
                        {
                            if (_controlsKeyBtnRects[i].HasPoint(tPos) || _controlsRowRects[i].HasPoint(tPos))
                            {
                                _controlsSelectedIndex = i;
                                _rebindingActionIndex = i;
                                _assetMgr.PlaySound("coin.wav");
                                break;
                            }
                        }
                    }
                }
                else if (_state == GameState.GraphicsSettings)
                {
                    if (_settingsExitBtnRect.HasPoint(tPos))
                    {
                        if (_graphicsReturnState == GameState.Settings)
                        {
                            OpenSettings();
                        }
                        else
                        {
                            StartMenu();
                        }
                    }
                    else
                    {
                        for (int i = 0; i < SettingsRowLabels.Length; i++)
                        {
                            if (_settingsLeftRects[i].HasPoint(tPos))
                            {
                                _settingsSelectedIndex = i;
                                AdjustSettingRow(i, -1);
                                break;
                            }
                            if (_settingsRightRects[i].HasPoint(tPos) || _settingsRowRects[i].HasPoint(tPos))
                            {
                                _settingsSelectedIndex = i;
                                AdjustSettingRow(i, 1);
                                break;
                            }
                        }
                    }
                }
                else if (_state == GameState.Help)
                {
                    if (_helpBackBtnRect.HasPoint(tPos))
                    {
                        OpenSettings();
                    }
                    else if (_helpLeftBtnRect.HasPoint(tPos))
                    {
                        _helpPageIndex = (_helpPageIndex + HelpPageFrames.Length - 1) % HelpPageFrames.Length;
                    }
                    else if (_helpRightBtnRect.HasPoint(tPos))
                    {
                        _helpPageIndex = (_helpPageIndex + 1) % HelpPageFrames.Length;
                    }
                    else if (_helpTutorialBtnRect.HasPoint(tPos))
                    {
                        ToggleTutorialEnabled();
                    }
                }
                else if (_state == GameState.Credits)
                {
                    if (_creditsBackBtnRect.HasPoint(tPos))
                    {
                        OpenSettings();
                    }
                }
                else if (_state == GameState.Store)
                {
                    if (_storeExitBtnRect.HasPoint(tPos))
                    {
                        StartMenu();
                    }
                    else if (_storePowerupsTabRect.HasPoint(tPos))
                    {
                        SelectStoreTab(StoreTab.Powerups);
                    }
                    else if (_storeCostumesTabRect.HasPoint(tPos))
                    {
                        SelectStoreTab(StoreTab.Costumes);
                    }
                    else if (_storeCoinsTabRect.HasPoint(tPos))
                    {
                        SelectStoreTab(StoreTab.Coins);
                    }
                    else if (_storeLeftBtnRect.HasPoint(tPos))
                    {
                        StepStoreItem(-1);
                    }
                    else if (_storeRightBtnRect.HasPoint(tPos))
                    {
                        StepStoreItem(1);
                    }
                    else if (_storeActionBtnRect.HasPoint(tPos))
                    {
                        ExecuteStoreAction();
                    }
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
                    else if (_buyWingsBtnRect.HasPoint(tPos))
                    {
                        HandleGameOverWingsAction();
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
        bool joyUp = false;
        bool joyDown = false;
        bool joyLeft = false;
        bool joyRight = false;
        bool joyLb = false;
        bool joyRb = false;
        bool joyStore = false;
        bool joyConfirm = false;
        bool joyCancel = false;
        bool joyStart = false;

        for (int i = 0; i < _connectedJoypads.Count; i++)
        {
            int joyId = _connectedJoypads[i];
            float lx = Input.GetJoyAxis(joyId, JoyAxis.LeftX);
            float ly = Input.GetJoyAxis(joyId, JoyAxis.LeftY);

            if (Input.IsJoyButtonPressed(joyId, JoyButton.DpadUp) || ly < -0.6f)
            {
                joyUp = true;
            }
            if (Input.IsJoyButtonPressed(joyId, JoyButton.DpadDown) || ly > 0.6f)
            {
                joyDown = true;
            }
            if (Input.IsJoyButtonPressed(joyId, JoyButton.DpadLeft) || lx < -0.6f)
            {
                joyLeft = true;
            }
            if (Input.IsJoyButtonPressed(joyId, JoyButton.DpadRight) || lx > 0.6f)
            {
                joyRight = true;
            }
            if (Input.IsJoyButtonPressed(joyId, JoyButton.LeftShoulder))
            {
                joyLb = true;
            }
            if (Input.IsJoyButtonPressed(joyId, JoyButton.RightShoulder))
            {
                joyRb = true;
            }
            if (Input.IsJoyButtonPressed(joyId, JoyButton.Y))
            {
                joyStore = true;
            }
            if (Input.IsJoyButtonPressed(joyId, _inputConfig.PauseJoyButton))
            {
                joyStart = true;
            }

            bool isNintendo = IsNintendoJoypad(joyId);
            JoyButton confirmBtn = isNintendo ? JoyButton.B : _inputConfig.JumpJoyButton;
            JoyButton cancelBtn = isNintendo ? JoyButton.A : _inputConfig.PigJoyButton;

            if (Input.IsJoyButtonPressed(joyId, confirmBtn))
            {
                joyConfirm = true;
            }
            if (Input.IsJoyButtonPressed(joyId, cancelBtn) || Input.IsJoyButtonPressed(joyId, JoyButton.Back))
            {
                joyCancel = true;
            }
        }

        bool upJust = joyUp && !_prevJoyUp;
        bool downJust = joyDown && !_prevJoyDown;
        bool leftJust = joyLeft && !_prevJoyLeft;
        bool rightJust = joyRight && !_prevJoyRight;
        bool lbJust = joyLb && !_prevJoyLb;
        bool rbJust = joyRb && !_prevJoyRb;
        bool storeJust = joyStore && !_prevJoyStore;
        bool confirmJust = joyConfirm && !_prevJoyConfirm;
        bool cancelJust = joyCancel && !_prevJoyCancel;
        bool startJust = joyStart && !_prevJoyStart;

        _prevJoyUp = joyUp;
        _prevJoyDown = joyDown;
        _prevJoyLeft = joyLeft;
        _prevJoyRight = joyRight;
        _prevJoyLb = joyLb;
        _prevJoyRb = joyRb;
        _prevJoyStore = joyStore;
        _prevJoyConfirm = joyConfirm;
        _prevJoyCancel = joyCancel;
        _prevJoyStart = joyStart;

        if (_state == GameState.Menu)
        {
            if (confirmJust || startJust)
            {
                StartGame();
            }
            else if (storeJust)
            {
                OpenStore();
            }
        }
        else if (_state == GameState.Store)
        {
            if (cancelJust || startJust)
            {
                StartMenu();
            }
            else if (leftJust)
            {
                StepStoreItem(-1);
            }
            else if (rightJust)
            {
                StepStoreItem(1);
            }
            else if (lbJust || upJust)
            {
                SelectStoreTab(StoreCatalog.NextTab(_storeTab, -1));
            }
            else if (rbJust || downJust)
            {
                SelectStoreTab(StoreCatalog.NextTab(_storeTab, 1));
            }
            else if (confirmJust)
            {
                ExecuteStoreAction();
            }
        }
        else if (_state == GameState.Settings)
        {
            if (cancelJust || startJust)
            {
                StartMenu();
            }
            else if (leftJust)
            {
                _origSettingsSelectedIndex = (_origSettingsSelectedIndex + 5) % 6;
            }
            else if (rightJust)
            {
                _origSettingsSelectedIndex = (_origSettingsSelectedIndex + 1) % 6;
            }
            else if (upJust)
            {
                _origSettingsSelectedIndex = _origSettingsSelectedIndex >= 3 ? (_origSettingsSelectedIndex == 4 ? 3 : 1) : 3;
            }
            else if (downJust)
            {
                _origSettingsSelectedIndex = _origSettingsSelectedIndex < 3 ? 3 : (_origSettingsSelectedIndex == 3 ? 4 : 5);
            }
            else if (confirmJust)
            {
                ExecuteOrigSettingsSelection();
            }
        }
        else if (_state == GameState.Controls)
        {
            if (_rebindingActionIndex == -1)
            {
                if (cancelJust || startJust)
                {
                    OpenSettings();
                }
                else if (upJust)
                {
                    _controlsSelectedIndex = (_controlsSelectedIndex + 7) % 8;
                }
                else if (downJust)
                {
                    _controlsSelectedIndex = (_controlsSelectedIndex + 1) % 8;
                }
                else if (confirmJust)
                {
                    if (_controlsSelectedIndex < 6)
                    {
                        _rebindingActionIndex = _controlsSelectedIndex;
                        _assetMgr.PlaySound("coin.wav");
                    }
                    else if (_controlsSelectedIndex == 6)
                    {
                        _inputConfig.ResetToDefaults();
                        _inputConfig.Save();
                        _assetMgr.PlaySound("coins_spent.wav");
                    }
                    else if (_controlsSelectedIndex == 7)
                    {
                        OpenSettings();
                    }
                }
            }
            else
            {
                if (cancelJust)
                {
                    _rebindingActionIndex = -1;
                }
            }
        }
        else if (_state == GameState.GraphicsSettings)
        {
            if (cancelJust || startJust)
            {
                if (_graphicsReturnState == GameState.Settings)
                {
                    OpenSettings();
                }
                else
                {
                    StartMenu();
                }
            }
            else if (upJust)
            {
                _settingsSelectedIndex = (_settingsSelectedIndex + SettingsRowLabels.Length - 1) % SettingsRowLabels.Length;
            }
            else if (downJust)
            {
                _settingsSelectedIndex = (_settingsSelectedIndex + 1) % SettingsRowLabels.Length;
            }
            else if (leftJust)
            {
                AdjustSettingRow(_settingsSelectedIndex, -1);
            }
            else if (rightJust || confirmJust)
            {
                AdjustSettingRow(_settingsSelectedIndex, 1);
            }
        }
        else if (_state == GameState.Help)
        {
            if (cancelJust || startJust || confirmJust)
            {
                OpenSettings();
            }
            else if (leftJust)
            {
                _helpPageIndex = (_helpPageIndex + HelpPageFrames.Length - 1) % HelpPageFrames.Length;
            }
            else if (rightJust)
            {
                _helpPageIndex = (_helpPageIndex + 1) % HelpPageFrames.Length;
            }
        }
        else if (_state == GameState.Credits)
        {
            if (cancelJust || startJust || confirmJust)
            {
                OpenSettings();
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
            else if (storeJust)
            {
                HandleGameOverWingsAction();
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
        if (_debugOverlay.Visible)
        {
            _telemetry.RecordFrame(dt);
            _auditor.Update(dt);
        }
        else if (_state == GameState.Playing && _quality.AutoScaleEnabled)
        {
            _telemetry.RecordFrame(dt);
        }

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

        if (_storeFeedbackTimer > 0.0f)
        {
            _storeFeedbackTimer -= dt;
            if (_storeFeedbackTimer <= 0.0f)
            {
                _storeFeedbackText = "";
            }
        }

        if (_accountFeedbackTimer > 0.0f)
        {
            _accountFeedbackTimer -= dt;
            if (_accountFeedbackTimer <= 0.0f)
            {
                _accountFeedbackText = "";
            }
        }

        if (_state == GameState.Playing)
        {
            if (_quality.AutoScaleEnabled)
            {
                _quality.AutoEvaluate(_telemetry.CurrentFps, dt);
            }
            _mouseInactiveTimer += dt;
            if (_mouseInactiveTimer >= MouseHideDelay)
            {
                SetMouseState(false);
            }
        }
        else
        {
            _mouseInactiveTimer = 0.0f;
            SetMouseState(true);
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
        else if (_state == GameState.Menu || _state == GameState.Store || _state == GameState.Settings || _state == GameState.GraphicsSettings || _state == GameState.Help || _state == GameState.Credits)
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
            _camera.Update(dt, _currentSpeed, _baseSpeed);
            _camera.ApplyToNode(_worldCanvas);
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

        if (_camera.ConsumeHitStop(dt))
        {
            return;
        }

        _replayRecorder.RecordFrame(_clock.Ticks, _hero.PigJumpPressed, _hero.MonkeyJumpPressed);
        _combo.Update(dt);
        _missions.ReportProgress(MissionType.Distance, (int)_levelMgr.CurrentWorldX);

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
        _hero.Update(dt, _quality);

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

            Rect2 pigBox = _hero.GetPigCollider();
            Rect2 monkeyBox = _hero.GetMonkeyCollider();
            Rect2 prevPigBox = _hero.GetPrevPigCollider();
            Rect2 prevMonkeyBox = _hero.GetPrevMonkeyCollider();
            Rect2 sweptPig = _hero.GetSweptPigCollider();
            Rect2 sweptMonkey = _hero.GetSweptMonkeyCollider();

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

            Rect2 heroPickupBox = _hero.GetPickupCollectorCollider();
            Rect2 prevHeroPickupBox = _hero.GetPrevPickupCollectorCollider();
            float speedDx = Mathf.Max(8.0f, _currentSpeed * dt);
            Rect2 sweptPickupCollector = heroPickupBox.Merge(prevHeroPickupBox);
            sweptPickupCollector = new Rect2(
                sweptPickupCollector.Position.X - speedDx - 10.0f,
                sweptPickupCollector.Position.Y - 8.0f,
                sweptPickupCollector.Size.X + speedDx + 20.0f,
                sweptPickupCollector.Size.Y + 16.0f
            );

            _queryResults.Clear();
            Rect2 playerArea = sweptPig.Merge(sweptMonkey).Merge(sweptPickupCollector);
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
                    bool collidesPig = SpatialGrid.CheckContinuousCollision(prevPigBox, pigBox, obsBox);
                    bool collidesMonkey = SpatialGrid.CheckContinuousCollision(prevMonkeyBox, monkeyBox, obsBox);

                    if (collidesPig || collidesMonkey)
                    {
                        if (_hero.IsInvincible)
                        {
                            _camera.AddTrauma(0.35f);
                            _camera.TriggerHitStop(0.04f);
                            _combo.AddTrick(2);
                            _missions.ReportProgress(MissionType.JumpObstacles, 1);
                            _levelMgr.ExplodeObstacle(ent);
                            _session.AddPickupBonus(_combo.CalculateScore(100));
                        }
                        else
                        {
                            _camera.AddTrauma(0.75f);
                            _camera.TriggerHitStop(0.08f);
                            _combo.BreakCombo();
                            _replayRecorder.Finish(_session.Score, _levelMgr.CurrentWorldX);
                            _hero.Crash();
                            _levelMgr.ExplodeObstacle(ent);
                            break;
                        }
                    }
                }
                else if (ent.IsPickup)
                {
                    Rect2 itemBox = _levelMgr.GetPickupCollider(ent);
                    bool collidesPig = SpatialGrid.CheckContinuousCollision(prevPigBox, pigBox, itemBox);
                    bool collidesMonkey = SpatialGrid.CheckContinuousCollision(prevMonkeyBox, monkeyBox, itemBox);
                    bool collidesCollector = sweptPickupCollector.Intersects(itemBox)
                        || SpatialGrid.CheckContinuousCollision(prevHeroPickupBox, heroPickupBox, itemBox);

                    if (collidesPig || collidesMonkey || collidesCollector)
                    {
                        ent.Collected = true;
                        switch (ent.PickupType)
                        {
                            case PickupKind.RipeBanana:
                                _session.CollectBanana(true);
                                _combo.AddTrick(2);
                                _missions.ReportProgress(MissionType.CollectBananas, 1);
                                _missions.ReportProgress(MissionType.ReachMultiplier, (int)_combo.Multiplier);
                                _camera.AddTrauma(0.12f);
                                _session.AddStreak();
                                _session.AddPickupBonus(_combo.CalculateScore(100));
                                _assetMgr.PlaySound("score_ring_ripe.wav");
                                break;
                            case PickupKind.Banana:
                                _session.CollectBanana(false);
                                _combo.AddTrick(1);
                                _missions.ReportProgress(MissionType.CollectBananas, 1);
                                _missions.ReportProgress(MissionType.ReachMultiplier, (int)_combo.Multiplier);
                                _session.AddStreak();
                                _session.AddPickupBonus(_combo.CalculateScore(50));
                                _assetMgr.PlaySound("score_ring.wav");
                                break;
                            case PickupKind.Coin:
                                _session.AddCoin(1);
                                _session.AddPickupBonus(_combo.CalculateScore(25));
                                _assetMgr.PlaySound("coin.wav");
                                break;
                            case PickupKind.Pepper:
                                _hero.MakeInvincible(8.0f);
                                _combo.AddTrick(3);
                                _camera.AddTrauma(0.40f);
                                _session.AddPickupBonus(_combo.CalculateScore(200));
                                _assetMgr.PlaySound("score_ring_pepper.wav");
                                break;
                            case PickupKind.Gem:
                                _session.AddCoin(5);
                                _combo.AddTrick(2);
                                _missions.ReportProgress(MissionType.CollectBananas, 1);
                                _session.AddStreak();
                                _session.AddPickupBonus(_combo.CalculateScore(150));
                                _assetMgr.PlaySound("coin.wav");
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

        SpriteFrameData sky = _assetMgr.GetFrame("sky.png", "map_images.kss");
        if (sky?.Texture != null)
        {
            float sx = 0.0f;
            Vector2 skySz = sky.DrawSize;
            while (sx < viewW)
            {
                canvas.DrawTextureRect(sky.Texture, new Rect2(new Vector2(sx, skyTopY), skySz), false);
                sx += skySz.X;
            }
        }

        if (_quality.EnableFullParallax)
        {
            float bgM = LerpWrapped(_prevBgXMountains, _bgXMountains, alpha, 480.0f);
            SpriteFrameData mountains = _assetMgr.GetFrame("mountains.png", "map_images.kss");
            if (mountains?.Texture != null)
            {
                float mx = -bgM;
                float my = groundY - 180.0f;
                Vector2 mSz = mountains.DrawSize;
                while (mx < viewW)
                {
                    canvas.DrawTextureRect(mountains.Texture, new Rect2(new Vector2(mx, my), mSz), false);
                    mx += mSz.X;
                }
            }

            float bgH = LerpWrapped(_prevBgXHills, _bgXHills, alpha, 480.0f);
            SpriteFrameData hills = _assetMgr.GetFrame("hills.png", "map_images.kss");
            if (hills?.Texture != null)
            {
                float hx = -bgH;
                float hy = groundY - 140.0f;
                Vector2 hSz = hills.DrawSize;
                while (hx < viewW)
                {
                    canvas.DrawTextureRect(hills.Texture, new Rect2(new Vector2(hx, hy), hSz), false);
                    hx += hSz.X;
                }
            }

            float bgT = LerpWrapped(_prevBgXTrees, _bgXTrees, alpha, 480.0f);
            SpriteFrameData trees = _assetMgr.GetFrame("trees.png", "map_images.kss");
            if (trees?.Texture != null)
            {
                float tx = -bgT;
                float ty = groundY - 140.0f;
                Vector2 tSz = trees.DrawSize;
                while (tx < viewW)
                {
                    canvas.DrawTextureRect(trees.Texture, new Rect2(new Vector2(tx, ty), tSz), false);
                    tx += tSz.X;
                }
            }
        }

        float bgG = LerpWrapped(_prevBgXGrass, _bgXGrass, alpha, 480.0f);
        SpriteFrameData terrain = _assetMgr.GetFrame("grass_terrain.png", "map_images.kss");
        if (terrain?.Texture != null)
        {
            float gx = -bgG;
            float gy = groundY - 16.0f;
            Vector2 gSz = terrain.DrawSize;
            while (gx < viewW)
            {
                canvas.DrawTextureRect(terrain.Texture, new Rect2(new Vector2(gx, gy), gSz), false);
                gx += gSz.X;
            }
        }
    }

    private void DrawForegroundGrass(CanvasItem canvas, float viewW, float alpha)
    {
        float groundY = _currentGroundY;
        float bgG = LerpWrapped(_prevBgXGrass, _bgXGrass, alpha, 480.0f);
        SpriteFrameData fgGrass = _assetMgr.GetFrame("grass_texture.png", "map_images.kss");
        if (fgGrass?.Texture != null)
        {
            float gx = -bgG;
            float gy = groundY - 16.0f;
            Vector2 fgSz = fgGrass.DrawSize;
            float bottomEdgeY = gy + fgSz.Y;
            float fillBottomY = _currentLogicalH + 2.0f;
            bool needsExtension = bottomEdgeY < fillBottomY;
            Vector2 texSz = fgGrass.Texture.GetSize();
            float sampleH = Mathf.Min(8.0f, texSz.Y * 0.25f);
            Rect2 srcStrip = new Rect2(0.0f, Mathf.Max(0.0f, texSz.Y - sampleH), texSz.X, sampleH);
            float extY = bottomEdgeY - 0.5f;
            float extH = fillBottomY - extY;

            while (gx < viewW)
            {
                canvas.DrawTextureRect(fgGrass.Texture, new Rect2(new Vector2(gx, gy), fgSz), false);
                if (needsExtension)
                {
                    canvas.DrawTextureRectRegion(fgGrass.Texture, new Rect2(gx, extY, fgSz.X, extH), srcStrip);
                }
                gx += fgSz.X;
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

        if (_state == GameState.Menu || _state == GameState.Store || _state == GameState.Settings || _state == GameState.GraphicsSettings || _state == GameState.Help || _state == GameState.Credits)
        {
            float cx = _currentLogicalW * 0.5f;
            float groundY = _currentGroundY;
            float pigMenuX = cx;
            float monkeyMenuX = pigMenuX - 23.0f;
            int frameIdx = _menuAnimFrame % 7;

            SpriteFrameData pigSh = _assetMgr.GetFrame("shadow_pig.png", "pig_frames.kss");
            if (pigSh?.Texture != null)
            {
                Vector2 shSz = pigSh.DrawSize;
                canvas.DrawTextureRect(pigSh.Texture, new Rect2(new Vector2(pigMenuX - shSz.X * 0.5f, groundY - shSz.Y * 0.5f), shSz), false);
            }

            SpriteFrameData pigSpr = _assetMgr.GetFrame(Hero.PigRunFrames[frameIdx], "pig_frames.kss");
            if (pigSpr?.Texture != null)
            {
                Vector2 pSz = pigSpr.DrawSize;
                Vector2 pos = new Vector2(pigMenuX - pSz.X * 0.5f, groundY - pSz.Y);
                canvas.DrawTextureRect(pigSpr.Texture, new Rect2(pos, pSz), false);
                string pigCostumeFrame = Hero.GetPigRunCostumeFrame(_season, frameIdx);
                if (pigCostumeFrame != null)
                {
                    SpriteFrameData pigCostume = _assetMgr.GetFrame(pigCostumeFrame, SeasonalResolver.GetSeasonalPigSheet(_season));
                    Hero.DrawCostumeOverlay(canvas, pos, pSz, pigCostume);
                }
            }

            string mFrame = Hero.MonkeyRideFrames[frameIdx];
            SpriteFrameData monkeySpr = _assetMgr.GetFrame(mFrame, "monkey_frames_iphone.kss");
            if (monkeySpr?.Texture != null)
            {
                Vector2 mSz = monkeySpr.DrawSize;
                Vector2 pos = new Vector2(monkeyMenuX - mSz.X * 0.5f, (groundY - 42.0f) - mSz.Y);
                canvas.DrawTextureRect(monkeySpr.Texture, new Rect2(pos, mSz), false);
                string monkeyCostumeFrame = Hero.GetMonkeyRideCostumeFrame(_season, frameIdx);
                if (monkeyCostumeFrame != null)
                {
                    SpriteFrameData monkeyCostume = _assetMgr.GetFrame(monkeyCostumeFrame, SeasonalResolver.GetSeasonalHeroSheet(_season));
                    Hero.DrawCostumeOverlay(canvas, pos, mSz, monkeyCostume);
                }
            }

            DrawForegroundGrass(canvas, _currentLogicalW, 1.0f);
            return;
        }

        _levelMgr.Draw(canvas, alpha, _currentLogicalW);
        _hero.Draw(canvas, alpha);
        DrawForegroundGrass(canvas, _currentLogicalW, alpha);

        if (_debugOverlay.Visible && _state == GameState.Playing)
        {
            canvas.DrawLine(new Vector2(0.0f, _currentGroundY), new Vector2(_currentLogicalW, _currentGroundY), new Color(0.2f, 0.6f, 1.0f, 0.9f), 1.5f);
            canvas.DrawRect(_hero.GetPigCollider(), new Color(0.0f, 1.0f, 0.3f, 0.85f), false, 1.5f);
            canvas.DrawRect(_hero.GetMonkeyCollider(), new Color(0.2f, 0.8f, 1.0f, 0.85f), false, 1.5f);
            for (int i = 0; i < _levelMgr.ActiveEntities.Count; i++)
            {
                LevelItem e = _levelMgr.ActiveEntities[i];
                if (e.Collected || e.Exploded)
                {
                    continue;
                }
                if (e.IsObstacle)
                {
                    canvas.DrawRect(_levelMgr.GetObstacleCollider(e), new Color(1.0f, 0.2f, 0.2f, 0.85f), false, 1.5f);
                }
                else if (e.IsPickup)
                {
                    canvas.DrawRect(_levelMgr.GetPickupCollider(e), new Color(1.0f, 0.9f, 0.1f, 0.85f), false, 1.5f);
                }
            }
        }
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

            float storeW = 148.0f * uiScale;
            float storeH = 150.0f * uiScale;
            float storeX = _playBtnRect.End.X + 36.0f * uiScale;
            float storeY = playY + (playH - storeH) * 0.5f;
            _storeBtnRect = new Rect2(storeX, storeY, storeW, storeH);
            bool storeHov = _storeBtnRect.HasPoint(_mousePos);
            Rect2 drawStoreRect = storeHov
                ? new Rect2(_storeBtnRect.Position - new Vector2(5.0f, 5.0f) * uiScale, _storeBtnRect.Size + new Vector2(10.0f, 10.0f) * uiScale)
                : _storeBtnRect;

            Texture2D storeSpr = _assetMgr.GetTexture("store_btn.png", "menus/ui_sprite_sheet.kss");
            if (storeSpr != null)
            {
                canvas.DrawTextureRect(storeSpr, drawStoreRect, false, storeHov ? new Color(1.1f, 1.1f, 1.1f) : Colors.White);
            }

            float settingsX = _playBtnRect.Position.X - storeW - 36.0f * uiScale;
            _settingsBtnRect = new Rect2(settingsX, storeY, storeW, storeH);
            bool settingsHov = _settingsBtnRect.HasPoint(_mousePos);
            Rect2 drawSettingsRect = settingsHov
                ? new Rect2(_settingsBtnRect.Position - new Vector2(5.0f, 5.0f) * uiScale, _settingsBtnRect.Size + new Vector2(10.0f, 10.0f) * uiScale)
                : _settingsBtnRect;

            Texture2D settingsSpr = _assetMgr.GetTexture("options_btn.png", "menus/ui_sprite_sheet.kss");
            if (settingsSpr != null)
            {
                canvas.DrawTextureRect(settingsSpr, drawSettingsRect, false, settingsHov ? new Color(1.1f, 1.1f, 1.1f) : Colors.White);
            }

            Texture2D coinIcon = _assetMgr.GetTexture("coin_sm.png", StoreCatalog.StoreSheet);
            if (coinIcon != null)
            {
                float iconSz = 42.0f * uiScale;
                canvas.DrawTextureRect(coinIcon, new Rect2(safe.Position.X, safe.Position.Y + 8.0f * uiScale, iconSz, iconSz), false);
            }

            Texture2D wingIcon = _assetMgr.GetTexture("angel_wings_inventory_icon.png", StoreCatalog.StoreSheet);
            if (wingIcon != null)
            {
                float wingW = 48.0f * uiScale;
                float wingH = 42.0f * uiScale;
                canvas.DrawTextureRect(wingIcon, new Rect2(safe.Position.X, safe.Position.Y + 58.0f * uiScale, wingW, wingH), false);
            }

            float accBtnW = 164.0f * uiScale;
            float accBtnH = 38.0f * uiScale;
            _menuAccountBtnRect = new Rect2(safe.End.X - accBtnW, safe.Position.Y + 54.0f * uiScale, accBtnW, accBtnH);
        }
        else if (_state == GameState.Leaderboard)
        {
            DrawLeaderboardSprites(canvas, vpW, vpH, uiScale, safe);
        }
        else if (_state == GameState.Account)
        {
            DrawAccountSprites(canvas, vpW, vpH, uiScale, safe);
        }
        else if (_state == GameState.Store)
        {
            DrawStoreSprites(canvas, vpW, vpH, uiScale, safe);
        }
        else if (_state == GameState.Settings)
        {
            DrawOriginalSettingsSprites(canvas, vpW, vpH, uiScale, safe);
        }
        else if (_state == GameState.GraphicsSettings)
        {
            DrawGraphicsSettingsSprites(canvas, vpW, vpH, uiScale, safe);
        }
        else if (_state == GameState.Help)
        {
            DrawHelpSprites(canvas, vpW, vpH, uiScale, safe);
        }
        else if (_state == GameState.Credits)
        {
            DrawCreditsSprites(canvas, vpW, vpH, uiScale, safe);
        }
        else if (_state == GameState.Controls)
        {
            DrawControlsSprites(canvas, vpW, vpH, uiScale, safe);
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

            SpriteFrameData reasonSpr = _assetMgr.GetFrame("monkey_crashed_game_over_text.png", "menus/ui_sprite_sheet.kss");
            if (reasonSpr?.Texture != null)
            {
                Vector2 rSz = reasonSpr.DrawSize * boardScale;
                Vector2 rPos = new Vector2(boardX + 350.0f * boardScale - rSz.X * 0.5f, boardY + 68.0f * boardScale);
                canvas.DrawTextureRect(reasonSpr.Texture, new Rect2(rPos, rSz), false);
            }

            SpriteFrameData contSpr = _assetMgr.GetFrame("continue_your_game_text.png", "menus/ui_sprite_sheet.kss");
            if (contSpr?.Texture != null)
            {
                Vector2 cSz = contSpr.DrawSize * boardScale;
                Vector2 cPos = new Vector2(boardX + 350.0f * boardScale - cSz.X * 0.5f, boardY + 110.0f * boardScale);
                canvas.DrawTextureRect(contSpr.Texture, new Rect2(cPos, cSz), false);
            }

            string wingsBtnFrame = _session.WingsCount > 0 ? "game_over_use_wings_btn.png" : "game_over_buy_wings_btn.png";
            Texture2D wingsActionSpr = _assetMgr.GetTexture(wingsBtnFrame, "menus/ui_sprite_sheet.kss");
            if (wingsActionSpr != null)
            {
                float bwW = 110.0f * boardScale;
                float bwH = 50.0f * boardScale;
                _buyWingsBtnRect = new Rect2(boardX + 348.0f * boardScale, boardY + 138.0f * boardScale, bwW, bwH);
                bool bwHov = _buyWingsBtnRect.HasPoint(_mousePos);
                bool canAffordOrUse = _session.WingsCount > 0 || _session.TotalCoins >= StoreCatalog.AngelWingsPrice;
                Color tint = !canAffordOrUse
                    ? new Color(0.55f, 0.55f, 0.55f, 0.85f)
                    : (bwHov ? new Color(1.1f, 1.1f, 1.1f) : Colors.White);
                canvas.DrawTextureRect(wingsActionSpr, _buyWingsBtnRect, false, tint);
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

            Texture2D goCoinIcon = _assetMgr.GetTexture("coin_sm.png", StoreCatalog.StoreSheet);
            if (goCoinIcon != null)
            {
                float iconSz = 42.0f * uiScale;
                canvas.DrawTextureRect(goCoinIcon, new Rect2(safe.Position.X, safe.Position.Y + 8.0f * uiScale, iconSz, iconSz), false);
            }

            float goTopBtnW = 180.0f * uiScale;
            float goTopBtnH = 38.0f * uiScale;
            _gameOverLeaderboardBtnRect = new Rect2(safe.End.X - goTopBtnW, safe.Position.Y + 10.0f * uiScale, goTopBtnW, goTopBtnH);
            _gameOverAccountBtnRect = new Rect2(safe.End.X - goTopBtnW, safe.Position.Y + 54.0f * uiScale, goTopBtnW, goTopBtnH);
        }
    }

    private void DrawHudTextLayer(CanvasItem canvas)
    {
        float vpW = _currentVpW;
        float vpH = _currentVpH;
        float uiScale = Mathf.Min(vpW / 1920.0f, vpH / 1080.0f);
        Rect2 safe = _currentSafeRect;

        Font hvdBig = _assetMgr.GetFont("hvd_44");
        Font hvdMed = _assetMgr.GetFont("hvd_25") ?? hvdBig;
        Font hvdSmall = _assetMgr.GetFont("hvd_20") ?? hvdMed;
        Font hvdWhite = _assetMgr.GetFont("hvd_20_wht") ?? hvdMed;
        Font tektonFont = _assetMgr.GetFont("tekton_17") ?? hvdWhite;
        Font debugFont = ThemeDB.FallbackFont;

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
            canvas.DrawString(hvdBig, new Vector2(cx - t1Sz.X * 0.5f, titleY), title, HorizontalAlignment.Left, -1.0f, titleSz, Colors.White);

            int subSz = Mathf.Max(16, Mathf.RoundToInt(40.0f * uiScale));
            string sub = "Riding Backwards On A Pig";
            Vector2 t2Sz = hvdBig.GetStringSize(sub, HorizontalAlignment.Left, -1.0f, subSz);
            float subY = titleY + 62.0f * uiScale;
            canvas.DrawString(hvdBig, new Vector2(cx - t2Sz.X * 0.5f + 2.0f * uiScale, subY + 2.0f * uiScale), sub, HorizontalAlignment.Left, -1.0f, subSz, new Color(0.0f, 0.0f, 0.0f, 0.55f));
            canvas.DrawString(hvdBig, new Vector2(cx - t2Sz.X * 0.5f, subY), sub, HorizontalAlignment.Left, -1.0f, subSz, Colors.White);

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
                canvas.DrawString(hvdMed, new Vector2(safe.End.X - _cachedHighScoreSz.X, safe.Position.Y + 36.0f * uiScale), _cachedHighScoreStr, HorizontalAlignment.Left, -1.0f, hsFontSz, Colors.White);
            }

            if (_session.TotalCoins != _cachedMenuCoins)
            {
                _cachedMenuCoins = _session.TotalCoins;
                _cachedMenuCoinsStr = _cachedMenuCoins.ToString();
            }
            if (_session.WingsCount != _cachedMenuWings)
            {
                _cachedMenuWings = _session.WingsCount;
                _cachedMenuWingsStr = _cachedMenuWings.ToString();
            }

            int menuStatSz = Mathf.Max(14, Mathf.RoundToInt(30.0f * uiScale));
            canvas.DrawString(hvdMed, new Vector2(safe.Position.X + 56.0f * uiScale, safe.Position.Y + 38.0f * uiScale), _cachedMenuCoinsStr, HorizontalAlignment.Left, -1.0f, menuStatSz, Colors.White);
            canvas.DrawString(hvdMed, new Vector2(safe.Position.X + 56.0f * uiScale, safe.Position.Y + 88.0f * uiScale), _cachedMenuWingsStr, HorizontalAlignment.Left, -1.0f, menuStatSz, Colors.White);

            int storeLblSz = Mathf.Max(14, Mathf.RoundToInt(28.0f * uiScale));
            Vector2 stSz = hvdBig.GetStringSize("STORE", HorizontalAlignment.Left, -1.0f, storeLblSz);
            DrawShadowedString(canvas, hvdBig, new Vector2(_storeBtnRect.Position.X + (_storeBtnRect.Size.X - stSz.X) * 0.5f, _storeBtnRect.End.Y + 32.0f * uiScale), "STORE", storeLblSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale, 0.65f);

            Vector2 optSz = hvdBig.GetStringSize("SETTINGS", HorizontalAlignment.Left, -1.0f, storeLblSz);
            DrawShadowedString(canvas, hvdBig, new Vector2(_settingsBtnRect.Position.X + (_settingsBtnRect.Size.X - optSz.X) * 0.5f, _settingsBtnRect.End.Y + 32.0f * uiScale), "SETTINGS", storeLblSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale, 0.65f);

            bool accHov = _menuAccountBtnRect.HasPoint(_mousePos);
            string accLabel = _accountMgr.IsLoggedIn ? _accountMgr.CurrentUser.DisplayName.ToUpperInvariant() : "ACCOUNT";
            int accFontSz = Mathf.Max(12, Mathf.RoundToInt(17.0f * uiScale));
            DrawCartoonButton(canvas, _menuAccountBtnRect, accLabel, accHov, hvdMed, accFontSz, uiScale, accHov ? new Color(0.48f, 0.26f, 0.06f, 0.95f) : new Color(0.38f, 0.20f, 0.05f, 0.90f), accHov ? Colors.Yellow : Colors.Gold, Colors.White);

            int cleanHintSz = Mathf.Max(14, Mathf.RoundToInt(24.0f * uiScale));
            string cleanHint = "[SPACE] Play   |   [S] Store   |   [O] Settings";
            Vector2 hSz = hvdBig.GetStringSize(cleanHint, HorizontalAlignment.Left, -1.0f, cleanHintSz);
            DrawShadowedString(canvas, hvdBig, new Vector2(cx - hSz.X * 0.5f, safe.End.Y - 18.0f * uiScale), cleanHint, cleanHintSz, new Color(1.0f, 1.0f, 1.0f, 0.80f), new Vector2(2.0f, 2.0f) * uiScale, 0.72f);
        }
        else if (_state == GameState.Leaderboard)
        {
            DrawLeaderboardText(canvas, vpW, vpH, uiScale, safe, hvdBig, hvdMed, hvdSmall, tektonFont);
        }
        else if (_state == GameState.Account)
        {
            DrawAccountText(canvas, vpW, vpH, uiScale, safe, hvdBig, hvdMed, hvdSmall, tektonFont);
        }
        else if (_state == GameState.Store)
        {
            DrawStoreText(canvas, vpW, vpH, uiScale, safe, hvdBig, hvdMed, hvdWhite, tektonFont);
        }
        else if (_state == GameState.Settings)
        {
            DrawOriginalSettingsText(canvas, vpW, vpH, uiScale, safe, hvdBig);
        }
        else if (_state == GameState.GraphicsSettings)
        {
            DrawGraphicsSettingsText(canvas, vpW, vpH, uiScale, safe, hvdBig);
        }
        else if (_state == GameState.Help)
        {
            DrawHelpText(canvas, vpW, vpH, uiScale, safe, hvdBig);
        }
        else if (_state == GameState.Credits)
        {
            DrawCreditsText(canvas, vpW, vpH, uiScale, safe, hvdBig);
        }
        else if (_state == GameState.Controls)
        {
            DrawControlsText(canvas, vpW, vpH, uiScale, safe, hvdBig, hvdSmall, tektonFont);
        }
        else if (_state == GameState.Playing || _state == GameState.Paused)
        {
            DrawHudText(canvas, safe, uiScale, hvdBig, hvdSmall);
            if (_state == GameState.Paused)
            {
                DrawPausedText(canvas, vpW, vpH, uiScale, hvdBig, hvdBig);
            }
        }
        else if (_state == GameState.GameOver)
        {
            DrawGameOverText(canvas, vpW, vpH, uiScale, safe, hvdMed, hvdSmall, tektonFont);
        }

        if (_debugOverlay.Visible)
        {
            Vector2I winSz = DisplayServer.WindowGetSize();
            int dispW = winSz.X > 0 ? winSz.X : Mathf.RoundToInt(vpW);
            int dispH = winSz.Y > 0 ? winSz.Y : Mathf.RoundToInt(vpH);
            _debugOverlay.Draw(
                canvas,
                _telemetry,
                _auditor,
                _quality,
                _season,
                _platform,
                _inputConfig,
                IsAnyJumpInputDown(),
                _activeInputDevice,
                _inputConfig.GetDisplayModeLabel(),
                dispW,
                dispH,
                _inputConfig.VSyncEnabled,
                _inputConfig.FrameRateLimit,
                debugFont,
                _lastFrameDt,
                safe.Position.X,
                safe.End.Y - 256.0f * uiScale,
                uiScale);
        }
    }

    private void DrawHudText(CanvasItem canvas, Rect2 safe, float uiScale, Font hvdBig, Font hvdSmall)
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

        float comboY = safe.Position.Y + 128.0f * uiScale;

        if (_combo.IsActive && _combo.Multiplier > 1.0f)
        {
            int comboFontSz = Mathf.Max(16, Mathf.RoundToInt(34.0f * uiScale));
            string comboStr = $"COMBO {ComboTracker.GetTierName(_combo.ComboCount)} {_combo.Multiplier:0.0}x";
            Vector2 cSz = hvdSmall.GetStringSize(comboStr, HorizontalAlignment.Left, -1.0f, comboFontSz);
            float maxComboW = safe.Size.X * 0.6f;
            int fitComboFontSz = FitFontSize(hvdSmall, comboStr, comboFontSz, maxComboW, 16);
            cSz = hvdSmall.GetStringSize(comboStr, HorizontalAlignment.Left, -1.0f, fitComboFontSz);
            float comboX = safe.Position.X + (safe.Size.X - cSz.X) * 0.5f;
            canvas.DrawString(hvdSmall, new Vector2(comboX + 2.0f, comboY + 2.0f), comboStr, HorizontalAlignment.Left, -1.0f, fitComboFontSz, new Color(0.0f, 0.0f, 0.0f, 0.5f));
            canvas.DrawString(hvdSmall, new Vector2(comboX, comboY), comboStr, HorizontalAlignment.Left, -1.0f, fitComboFontSz, Colors.Gold);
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
            Vector2 bSz = hvdSmall.GetStringSize("BOOST!", HorizontalAlignment.Left, -1.0f, boostFontSz);
            canvas.DrawString(hvdSmall, new Vector2(safe.Position.X + (safe.Size.X - bSz.X) * 0.5f, barY + barH + 28.0f * uiScale), "BOOST!", HorizontalAlignment.Left, -1.0f, boostFontSz, Colors.White);
        }

        if (_missions.ActiveMissions.Count > 0)
        {
            Mission activeMission = _missions.ActiveMissions[0];
            int mFontSz = Mathf.Max(12, Mathf.RoundToInt(22.0f * uiScale));
            string mStr = $"GOAL: {activeMission.Description} ({activeMission.CurrentProgress}/{activeMission.TargetValue})";
            float maxGoalW = safe.Size.X * 0.5f - 24.0f * uiScale;
            int fitGoalFontSz = FitFontSize(hvdSmall, mStr, mFontSz, maxGoalW, 12);
            canvas.DrawString(hvdSmall, new Vector2(safe.Position.X + 24.0f * uiScale, safe.End.Y - 24.0f * uiScale), mStr, HorizontalAlignment.Left, -1.0f, fitGoalFontSz, new Color(1.0f, 1.0f, 1.0f, 0.75f));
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

    private static void DrawShadowedString(
        CanvasItem canvas,
        Font font,
        Vector2 pos,
        string text,
        int fontSize,
        Color color,
        Vector2 shadowOffset,
        float shadowAlpha = 0.68f)
    {
        canvas.DrawString(font, pos + shadowOffset, text, HorizontalAlignment.Left, -1.0f, fontSize, new Color(0.0f, 0.0f, 0.0f, shadowAlpha));
        canvas.DrawString(font, pos, text, HorizontalAlignment.Left, -1.0f, fontSize, color);
    }

    private static int FitFontSize(Font font, string text, int baseSize, float maxWidth, int minSize = 12)
    {
        if (maxWidth <= 0.0f || string.IsNullOrEmpty(text))
        {
            return baseSize;
        }

        Vector2 measured = font.GetStringSize(text, HorizontalAlignment.Left, -1.0f, baseSize);
        if (measured.X > maxWidth && measured.X > 1.0f)
        {
            return Mathf.Max(minSize, Mathf.FloorToInt(baseSize * (maxWidth / measured.X)));
        }
        return baseSize;
    }

    private static void DrawCartoonButton(
        CanvasItem canvas,
        Rect2 rect,
        string label,
        bool highlighted,
        Font font,
        int baseFontSize,
        float uiScale,
        Color fillColor,
        Color borderColor,
        Color textColor)
    {
        float pad = 3.0f * uiScale;
        Rect2 outerRect = new Rect2(rect.Position - new Vector2(pad, pad), rect.Size + new Vector2(pad * 2.0f, pad * 2.0f));
        canvas.DrawRect(outerRect, new Color(0.22f, 0.11f, 0.03f, 0.95f), true);
        canvas.DrawRect(rect, fillColor, true);
        Rect2 glossRect = new Rect2(rect.Position.X + 2.0f * uiScale, rect.Position.Y + 2.0f * uiScale, Mathf.Max(0.0f, rect.Size.X - 4.0f * uiScale), rect.Size.Y * 0.38f);
        canvas.DrawRect(glossRect, new Color(1.0f, 0.92f, 0.65f, highlighted ? 0.18f : 0.11f), true);
        canvas.DrawRect(rect, borderColor, false, (highlighted ? 3.8f : 2.8f) * uiScale);

        int fitSz = FitFontSize(font, label, baseFontSize, rect.Size.X - 24.0f * uiScale, 12);
        Vector2 sz = font.GetStringSize(label, HorizontalAlignment.Left, -1.0f, fitSz);
        Vector2 textPos = new Vector2(rect.Position.X + (rect.Size.X - sz.X) * 0.5f, rect.Position.Y + (rect.Size.Y + sz.Y * 0.56f) * 0.5f);
        DrawShadowedString(canvas, font, textPos, label, fitSz, textColor, new Vector2(2.0f, 2.0f) * uiScale, 0.70f);
    }

    private static void DrawPauseButton(CanvasItem canvas, Rect2 rect, string label, bool highlighted, Font font, int fontSize, float uiScale)
    {
        Color fill = highlighted ? new Color(0.52f, 0.28f, 0.06f, 0.96f) : new Color(0.40f, 0.21f, 0.05f, 0.94f);
        Color border = highlighted ? Colors.Yellow : Colors.Gold;
        Color textCol = highlighted ? new Color(1.15f, 1.15f, 0.90f) : Colors.White;
        DrawCartoonButton(canvas, rect, label, highlighted, font, fontSize, uiScale, fill, border, textCol);
    }

    private void DrawGameOverText(CanvasItem canvas, float vpW, float vpH, float uiScale, Rect2 safe, Font hvdMed, Font hvdSmall, Font tektonFont)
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
        if (_session.TotalCoins != _cachedGoWallet)
        {
            _cachedGoWallet = _session.TotalCoins;
            _cachedGoWalletStr = _cachedGoWallet.ToString();
        }

        int scoreFontSz = Mathf.Max(16, Mathf.RoundToInt(22.0f * boardScale));
        int statFontSz = Mathf.Max(14, Mathf.RoundToInt(20.0f * boardScale));

        canvas.DrawString(hvdMed, new Vector2(boardX + 214.0f * boardScale, boardY + 53.0f * boardScale), _cachedGoScoreStr, HorizontalAlignment.Left, -1.0f, scoreFontSz, Colors.White);
        canvas.DrawString(hvdMed, new Vector2(boardX + 135.0f * boardScale, boardY + 91.0f * boardScale), _session.RankText, HorizontalAlignment.Left, -1.0f, statFontSz, Colors.White);
        canvas.DrawString(hvdMed, new Vector2(boardX + 135.0f * boardScale, boardY + 133.0f * boardScale), _cachedGoCoinsStr, HorizontalAlignment.Left, -1.0f, statFontSz, Colors.White);
        canvas.DrawString(hvdMed, new Vector2(boardX + 135.0f * boardScale, boardY + 175.0f * boardScale), _cachedGoStreakStr, HorizontalAlignment.Left, -1.0f, statFontSz, Colors.White);
        canvas.DrawString(hvdMed, new Vector2(boardX + 312.0f * boardScale, boardY + 168.0f * boardScale), _cachedGoWingsStr, HorizontalAlignment.Left, -1.0f, statFontSz, Colors.White);

        int walletStatSz = Mathf.Max(14, Mathf.RoundToInt(30.0f * uiScale));
        canvas.DrawString(hvdMed, new Vector2(safe.Position.X + 56.0f * uiScale, safe.Position.Y + 38.0f * uiScale), _cachedGoWalletStr, HorizontalAlignment.Left, -1.0f, walletStatSz, Colors.White);

        bool goLbHov = _gameOverLeaderboardBtnRect.HasPoint(_mousePos);
        DrawCartoonButton(canvas, _gameOverLeaderboardBtnRect, "LEADERBOARD", goLbHov, hvdMed, Mathf.Max(12, Mathf.RoundToInt(18.0f * uiScale)), uiScale, goLbHov ? new Color(0.55f, 0.35f, 0.1f, 0.95f) : new Color(0.40f, 0.22f, 0.05f, 0.9f), goLbHov ? Colors.Yellow : Colors.Gold, Colors.White);

        bool goAccHov = _gameOverAccountBtnRect.HasPoint(_mousePos);
        string goAccLabel = _accountMgr.IsLoggedIn ? "ACCOUNT" : "LOGIN";
        DrawCartoonButton(canvas, _gameOverAccountBtnRect, goAccLabel, goAccHov, hvdMed, Mathf.Max(12, Mathf.RoundToInt(18.0f * uiScale)), uiScale, goAccHov ? new Color(0.2f, 0.45f, 0.2f, 0.95f) : new Color(0.12f, 0.32f, 0.12f, 0.9f), goAccHov ? Colors.LightGreen : Colors.Green, Colors.White);

        if (_session.WingsCount != _cachedGoFooterWings || _session.TotalCoins != _cachedGoFooterCoins || string.IsNullOrEmpty(_cachedGoFooterHint))
        {
            _cachedGoFooterWings = _session.WingsCount;
            _cachedGoFooterCoins = _session.TotalCoins;
            string wingsKeyHint = _cachedGoFooterWings > 0 ? "[E] Use Wings" : "[E] Buy Wings (50)";
            _cachedGoFooterHint = $"[SPACE] Replay   |   [M] Menu   |   [L] Leaderboard   |   [A] Account   |   {wingsKeyHint}";
        }


        int footerFontSz = Mathf.Max(14, Mathf.RoundToInt(24.0f * uiScale));
        float footerY = Mathf.Min(safe.End.Y - 10.0f * uiScale, boardY + 322.0f * boardScale);
        Vector2 krSz = tektonFont.GetStringSize(_cachedGoFooterHint, HorizontalAlignment.Left, -1.0f, footerFontSz);

        if (_session.HighScore > 0)
        {
            if (_session.HighScore != _cachedGoBest || footerFontSz != _cachedGoBestFontSz)
            {
                _cachedGoBest = _session.HighScore;
                _cachedGoBestFontSz = footerFontSz;
                _cachedGoBestStr = $"   |   BEST: {_cachedGoBest}";
                _cachedGoBestSz = hvdSmall.GetStringSize(_cachedGoBestStr, HorizontalAlignment.Left, -1.0f, footerFontSz);
            }
            float totalW = krSz.X + _cachedGoBestSz.X;
            float startX = cx - totalW * 0.5f;
            canvas.DrawString(tektonFont, new Vector2(startX + 1.5f * uiScale, footerY + 1.5f * uiScale), _cachedGoFooterHint, HorizontalAlignment.Left, -1.0f, footerFontSz, new Color(0.0f, 0.0f, 0.0f, 0.75f));
            canvas.DrawString(tektonFont, new Vector2(startX, footerY), _cachedGoFooterHint, HorizontalAlignment.Left, -1.0f, footerFontSz, Colors.White);
            canvas.DrawString(hvdSmall, new Vector2(startX + krSz.X, footerY), _cachedGoBestStr, HorizontalAlignment.Left, -1.0f, footerFontSz, Colors.White);
        }
        else
        {
            canvas.DrawString(tektonFont, new Vector2(cx - krSz.X * 0.5f + 1.5f * uiScale, footerY + 1.5f * uiScale), _cachedGoFooterHint, HorizontalAlignment.Left, -1.0f, footerFontSz, new Color(0.0f, 0.0f, 0.0f, 0.75f));
            canvas.DrawString(tektonFont, new Vector2(cx - krSz.X * 0.5f, footerY), _cachedGoFooterHint, HorizontalAlignment.Left, -1.0f, footerFontSz, Colors.White);
        }
    }

    private void ComputeStorePanelLayout(float vpW, float vpH, float uiScale, Rect2 safe, out float storeScale, out float panelX, out float panelY, out float panelW, out float panelH)
    {
        storeScale = Mathf.Min(vpW / 1920.0f, vpH / 1080.0f) * 3.5f;
        panelW = 280.0f * storeScale;
        panelH = 221.0f * storeScale;
        panelX = (vpW - panelW) * 0.5f;
        panelY = Mathf.Max(safe.Position.Y + 44.0f * uiScale, (vpH - panelH) * 0.5f + 6.0f * uiScale);
    }

    private void DrawStoreSprites(CanvasItem canvas, float vpW, float vpH, float uiScale, Rect2 safe)
    {
        canvas.DrawRect(new Rect2(0.0f, 0.0f, vpW, vpH), new Color(0.0f, 0.0f, 0.0f, 0.65f));

        ComputeStorePanelLayout(vpW, vpH, uiScale, safe, out float storeScale, out float panelX, out float panelY, out float panelW, out float panelH);

        Texture2D bgSpr = _assetMgr.GetTexture("store_background.png", StoreCatalog.StoreSheet);
        if (bgSpr != null)
        {
            canvas.DrawTextureRect(bgSpr, new Rect2(panelX, panelY, panelW, panelH), false);
        }

        float tabY = panelY - 24.0f * storeScale;
        float tabH = 26.0f * storeScale;
        float pTabW = 78.0f * storeScale;
        float cTabW = 78.0f * storeScale;
        float mTabW = 28.0f * storeScale;
        float tabGap = 6.0f * storeScale;

        _storePowerupsTabRect = new Rect2(panelX + 10.0f * storeScale, tabY, pTabW, tabH);
        _storeCostumesTabRect = new Rect2(_storePowerupsTabRect.End.X + tabGap, tabY, cTabW, tabH);
        _storeCoinsTabRect = new Rect2(_storeCostumesTabRect.End.X + tabGap, tabY, mTabW, tabH);

        Texture2D pTabSpr = _assetMgr.GetTexture(_storeTab == StoreTab.Powerups ? "powerups_btn_selected.png" : "powerups_btn.png", StoreCatalog.StoreSheet);
        if (pTabSpr != null)
        {
            canvas.DrawTextureRect(pTabSpr, _storePowerupsTabRect, false, _storePowerupsTabRect.HasPoint(_mousePos) ? new Color(1.08f, 1.08f, 1.08f) : Colors.White);
        }

        Texture2D cTabSpr = _assetMgr.GetTexture(_storeTab == StoreTab.Costumes ? "constume_btn_selected.png" : "constume_btn.png", StoreCatalog.StoreSheet);
        if (cTabSpr != null)
        {
            canvas.DrawTextureRect(cTabSpr, _storeCostumesTabRect, false, _storeCostumesTabRect.HasPoint(_mousePos) ? new Color(1.08f, 1.08f, 1.08f) : Colors.White);
        }

        Texture2D mTabSpr = _assetMgr.GetTexture(_storeTab == StoreTab.Coins ? "coins_btn_selected.png" : "coins_btn.png", StoreCatalog.StoreSheet);
        if (mTabSpr != null)
        {
            canvas.DrawTextureRect(mTabSpr, _storeCoinsTabRect, false, _storeCoinsTabRect.HasPoint(_mousePos) ? new Color(1.08f, 1.08f, 1.08f) : Colors.White);
        }

        float exitW = 46.0f * storeScale;
        float exitH = 20.0f * storeScale;
        _storeExitBtnRect = new Rect2(panelX + panelW - exitW - 10.0f * storeScale, panelY + 10.0f * storeScale, exitW, exitH);
        Texture2D exitSpr = _assetMgr.GetTexture("exit_btn.png", StoreCatalog.StoreSheet);
        if (exitSpr != null)
        {
            canvas.DrawTextureRect(exitSpr, _storeExitBtnRect, false, _storeExitBtnRect.HasPoint(_mousePos) ? new Color(1.1f, 1.1f, 1.1f) : Colors.White);
        }

        Texture2D coinLg = _assetMgr.GetTexture("coin_lg.png", StoreCatalog.StoreSheet);
        if (coinLg != null)
        {
            float cSz = 52.0f * uiScale;
            canvas.DrawTextureRect(coinLg, new Rect2(safe.End.X - 240.0f * uiScale, safe.Position.Y + 10.0f * uiScale, cSz, cSz), false);
        }

        Texture2D wingIcon = _assetMgr.GetTexture("angel_wings_inventory_icon.png", StoreCatalog.StoreSheet);
        if (wingIcon != null)
        {
            float wW = 56.0f * uiScale;
            float wH = 48.0f * uiScale;
            canvas.DrawTextureRect(wingIcon, new Rect2(safe.End.X - 242.0f * uiScale, safe.Position.Y + 72.0f * uiScale, wW, wH), false);
        }

        Texture2D bananaStoreIcon = _assetMgr.GetTexture("banana_streak_icon.png", "menus/ui_sprite_sheet.kss");
        if (bananaStoreIcon != null)
        {
            float bW = 38.0f * uiScale;
            float bH = 50.0f * uiScale;
            canvas.DrawTextureRect(bananaStoreIcon, new Rect2(safe.End.X - 238.0f * uiScale, safe.Position.Y + 130.0f * uiScale, bW, bH), false);
        }

        StoreItem[] items = StoreCatalog.GetItems(_storeTab);
        bool hasMultiple = items.Length > 1;
        float arrowW = 28.0f * storeScale;
        float arrowH = 44.0f * storeScale;
        float arrowY = panelY + (panelH - arrowH) * 0.5f;
        _storeLeftBtnRect = new Rect2(panelX - arrowW - 14.0f * storeScale, arrowY, arrowW, arrowH);
        _storeRightBtnRect = new Rect2(panelX + panelW + 14.0f * storeScale, arrowY, arrowW, arrowH);

        Texture2D leftSpr = _assetMgr.GetTexture("arrow_left.png", StoreCatalog.StoreSheet);
        if (leftSpr != null)
        {
            Color lTint = !hasMultiple ? new Color(0.5f, 0.5f, 0.5f, 0.45f) : (_storeLeftBtnRect.HasPoint(_mousePos) ? new Color(1.12f, 1.12f, 1.12f) : Colors.White);
            canvas.DrawTextureRect(leftSpr, _storeLeftBtnRect, false, lTint);
        }

        Texture2D rightSpr = _assetMgr.GetTexture("arrow_right.png", StoreCatalog.StoreSheet);
        if (rightSpr != null)
        {
            Color rTint = !hasMultiple ? new Color(0.5f, 0.5f, 0.5f, 0.45f) : (_storeRightBtnRect.HasPoint(_mousePos) ? new Color(1.12f, 1.12f, 1.12f) : Colors.White);
            canvas.DrawTextureRect(rightSpr, _storeRightBtnRect, false, rTint);
        }

        StoreItem item = StoreCatalog.GetItem(_storeTab, _storeItemIndex);
        if (item == null)
        {
            return;
        }

        SpriteFrameData itemSpr = _assetMgr.GetFrame(item.FrameName, item.SheetName);
        if (itemSpr?.Texture != null)
        {
            Vector2 rawSz = itemSpr.DrawSize;
            float maxW = 136.0f * storeScale;
            float maxH = 78.0f * storeScale;
            float fit = Mathf.Min(maxW / Mathf.Max(1.0f, rawSz.X), maxH / Mathf.Max(1.0f, rawSz.Y));
            fit = Mathf.Min(fit, storeScale * 0.82f);
            Vector2 drawSz = rawSz * fit;
            Vector2 drawPos = new Vector2(panelX + (panelW - drawSz.X) * 0.5f, panelY + 102.0f * storeScale - drawSz.Y * 0.5f);
            canvas.DrawTextureRect(itemSpr.Texture, new Rect2(drawPos, drawSz), false);

            if (item.IsNew)
            {
                SpriteFrameData newSpr = _assetMgr.GetFrame("new.png", StoreCatalog.StoreSheet);
                if (newSpr?.Texture != null)
                {
                    Vector2 nSz = newSpr.DrawSize * (storeScale * 0.75f);
                    canvas.DrawTextureRect(newSpr.Texture, new Rect2(drawPos.X + drawSz.X - nSz.X * 0.35f, drawPos.Y - nSz.Y * 0.25f, nSz.X, nSz.Y), false);
                }
            }

            if (item.Kind == StoreItemKind.Costume && _session.IsCostumeEquipped(item.Id))
            {
                SpriteFrameData stampSpr = _assetMgr.GetFrame("equipped_stamp.png", StoreCatalog.StoreSheet);
                if (stampSpr?.Texture != null)
                {
                    Vector2 sSz = stampSpr.DrawSize * (storeScale * 0.52f);
                    Vector2 sPos = new Vector2(panelX + (panelW - sSz.X) * 0.5f, panelY + 102.0f * storeScale - sSz.Y * 0.5f);
                    canvas.DrawTextureRect(stampSpr.Texture, new Rect2(sPos, sSz), false);
                }
            }
        }

        bool unlocked = item.Kind == StoreItemKind.Costume && _session.IsCostumeUnlocked(item.Id);
        bool equipped = item.Kind == StoreItemKind.Costume && _session.IsCostumeEquipped(item.Id);
        StoreAction action = StoreCatalog.ResolveAction(item, _session.TotalCoins, _session.TotalBananasCollected, unlocked, equipped);

        string actionFrame = action switch
        {
            StoreAction.Equip => "equip_btn.png",
            StoreAction.Unequip => "unequip_btn.png",
            _ => item.ActionButtonFrame
        };

        float actW = 76.0f * storeScale;
        float actH = 32.0f * storeScale;
        _storeActionBtnRect = new Rect2(panelX + panelW - actW - 22.0f * storeScale, panelY + panelH - actH - 14.0f * storeScale, actW, actH);
        Texture2D actSpr = _assetMgr.GetTexture(actionFrame, StoreCatalog.StoreSheet);
        if (actSpr != null)
        {
            Color actTint = action == StoreAction.InsufficientFunds
                ? new Color(0.55f, 0.55f, 0.55f, 0.85f)
                : (_storeActionBtnRect.HasPoint(_mousePos) ? new Color(1.1f, 1.1f, 1.1f) : Colors.White);
            canvas.DrawTextureRect(actSpr, _storeActionBtnRect, false, actTint);
        }

        if (item.Price > 0 && !unlocked)
        {
            if (item.Kind == StoreItemKind.CoinPack)
            {
                Texture2D bananaPriceIcon = _assetMgr.GetTexture("banana_streak_icon.png", "menus/ui_sprite_sheet.kss");
                if (bananaPriceIcon != null)
                {
                    float smW = 16.0f * storeScale;
                    float smH = 22.0f * storeScale;
                    canvas.DrawTextureRect(bananaPriceIcon, new Rect2(panelX + 24.0f * storeScale, panelY + panelH - 40.0f * storeScale, smW, smH), false);
                }
            }
            else
            {
                Texture2D coinSm = _assetMgr.GetTexture("coin_sm.png", StoreCatalog.StoreSheet);
                if (coinSm != null)
                {
                    float smSz = 18.0f * storeScale;
                    canvas.DrawTextureRect(coinSm, new Rect2(panelX + 24.0f * storeScale, panelY + panelH - 39.0f * storeScale, smSz, smSz), false);
                }
            }
        }
    }

    private void DrawStoreText(CanvasItem canvas, float vpW, float vpH, float uiScale, Rect2 safe, Font hvdBig, Font hvdMed, Font hvdWhite, Font tektonFont)
    {
        ComputeStorePanelLayout(vpW, vpH, uiScale, safe, out float storeScale, out float panelX, out float panelY, out float panelW, out float panelH);

        if (_session.TotalCoins != _cachedStoreCoins)
        {
            _cachedStoreCoins = _session.TotalCoins;
            _cachedStoreCoinsStr = _cachedStoreCoins.ToString();
        }
        if (_session.WingsCount != _cachedStoreWings)
        {
            _cachedStoreWings = _session.WingsCount;
            _cachedStoreWingsStr = _cachedStoreWings.ToString();
        }

        int walletFontSz = Mathf.Max(16, Mathf.RoundToInt(36.0f * uiScale));
        canvas.DrawString(hvdMed, new Vector2(safe.End.X - 174.0f * uiScale, safe.Position.Y + 48.0f * uiScale), _cachedStoreCoinsStr, HorizontalAlignment.Left, -1.0f, walletFontSz, Colors.White);
        canvas.DrawString(hvdMed, new Vector2(safe.End.X - 174.0f * uiScale, safe.Position.Y + 108.0f * uiScale), _cachedStoreWingsStr, HorizontalAlignment.Left, -1.0f, walletFontSz, Colors.White);
        canvas.DrawString(hvdMed, new Vector2(safe.End.X - 174.0f * uiScale, safe.Position.Y + 168.0f * uiScale), _session.TotalBananasCollected.ToString(), HorizontalAlignment.Left, -1.0f, walletFontSz, Colors.Gold);

        StoreItem[] items = StoreCatalog.GetItems(_storeTab);
        int wrappedIdx = StoreCatalog.WrapIndex(_storeTab, _storeItemIndex);
        if (_storeTab != _cachedStoreIndexTab || wrappedIdx != _cachedStoreIndexVal)
        {
            _cachedStoreIndexTab = _storeTab;
            _cachedStoreIndexVal = wrappedIdx;
            _cachedStoreIndexStr = $"{wrappedIdx + 1} / {items.Length}";
        }

        int idxFontSz = Mathf.Max(12, Mathf.RoundToInt(12.0f * storeScale));
        canvas.DrawString(hvdWhite, new Vector2(panelX + 18.0f * storeScale, panelY + 26.0f * storeScale), _cachedStoreIndexStr, HorizontalAlignment.Left, -1.0f, idxFontSz, Colors.White);

        StoreItem item = StoreCatalog.GetItem(_storeTab, wrappedIdx);
        if (item == null)
        {
            return;
        }

        float centerX = panelX + panelW * 0.5f;
        int titleFontSz = Mathf.Max(16, Mathf.RoundToInt(15.0f * storeScale));
        Vector2 titleSz = hvdBig.GetStringSize(item.Title, HorizontalAlignment.Left, -1.0f, titleFontSz);
        canvas.DrawString(hvdBig, new Vector2(centerX - titleSz.X * 0.5f, panelY + 52.0f * storeScale), item.Title, HorizontalAlignment.Left, -1.0f, titleFontSz, Colors.White);

        int descFontSz = Mathf.Max(14, Mathf.RoundToInt(12.5f * storeScale));
        Vector2 descSz = tektonFont.GetStringSize(item.Description, HorizontalAlignment.Left, -1.0f, descFontSz);
        canvas.DrawString(tektonFont, new Vector2(centerX - descSz.X * 0.5f + 1.5f * uiScale, panelY + 160.0f * storeScale + 1.5f * uiScale), item.Description, HorizontalAlignment.Left, -1.0f, descFontSz, new Color(0.0f, 0.0f, 0.0f, 0.75f));
        canvas.DrawString(tektonFont, new Vector2(centerX - descSz.X * 0.5f, panelY + 160.0f * storeScale), item.Description, HorizontalAlignment.Left, -1.0f, descFontSz, Colors.White);

        bool unlocked = item.Kind == StoreItemKind.Costume && _session.IsCostumeUnlocked(item.Id);
        bool equipped = item.Kind == StoreItemKind.Costume && _session.IsCostumeEquipped(item.Id);

        int priceFontSz = Mathf.Max(14, Mathf.RoundToInt(14.0f * storeScale));
        if (item.Kind == StoreItemKind.CoinPack)
        {
            Color priceColor = _session.TotalBananasCollected >= item.Price ? Colors.Gold : new Color(1.0f, 0.55f, 0.45f);
            string priceStr = $"{item.Price} BANANAS";
            canvas.DrawString(hvdMed, new Vector2(panelX + 46.0f * storeScale, panelY + panelH - 22.0f * storeScale), priceStr, HorizontalAlignment.Left, -1.0f, priceFontSz, priceColor);
        }
        else if (unlocked)
        {
            string statusText = equipped ? "EQUIPPED" : "OWNED";
            Color statusColor = equipped ? new Color(0.78f, 1.0f, 0.78f) : Colors.White;
            canvas.DrawString(hvdMed, new Vector2(panelX + 24.0f * storeScale, panelY + panelH - 22.0f * storeScale), statusText, HorizontalAlignment.Left, -1.0f, priceFontSz, statusColor);
        }
        else
        {
            if (item.Price != _cachedStorePrice)
            {
                _cachedStorePrice = item.Price;
                _cachedStorePriceStr = _cachedStorePrice.ToString();
            }
            Color priceColor = _session.TotalCoins >= item.Price ? Colors.White : new Color(1.0f, 0.55f, 0.45f);
            canvas.DrawString(hvdMed, new Vector2(panelX + 48.0f * storeScale, panelY + panelH - 22.0f * storeScale), _cachedStorePriceStr, HorizontalAlignment.Left, -1.0f, priceFontSz, priceColor);
        }

        if (_storeFeedbackTimer > 0.0f && !string.IsNullOrEmpty(_storeFeedbackText))
        {
            int fbFontSz = Mathf.Max(14, Mathf.RoundToInt(28.0f * uiScale));
            Vector2 fbSz = hvdWhite.GetStringSize(_storeFeedbackText, HorizontalAlignment.Left, -1.0f, fbFontSz);
            float fbY = Mathf.Min(safe.End.Y - 42.0f * uiScale, panelY + panelH + 32.0f * uiScale);
            canvas.DrawString(hvdWhite, new Vector2(centerX - fbSz.X * 0.5f, fbY), _storeFeedbackText, HorizontalAlignment.Left, -1.0f, fbFontSz, _storeFeedbackColor);
        }

        int footerFontSz = Mathf.Max(14, Mathf.RoundToInt(24.0f * uiScale));
        float footerY = safe.End.Y - 10.0f * uiScale;
        string storeHint = "[LEFT/RIGHT] Browse   |   [UP/DOWN] Tab   |   [SPACE] Buy/Equip   |   [ESC] Back";
        Vector2 shSz = tektonFont.GetStringSize(storeHint, HorizontalAlignment.Left, -1.0f, footerFontSz);
        canvas.DrawString(tektonFont, new Vector2(centerX - shSz.X * 0.5f + 1.5f * uiScale, footerY + 1.5f * uiScale), storeHint, HorizontalAlignment.Left, -1.0f, footerFontSz, new Color(0.0f, 0.0f, 0.0f, 0.75f));
        canvas.DrawString(tektonFont, new Vector2(centerX - shSz.X * 0.5f, footerY), storeHint, HorizontalAlignment.Left, -1.0f, footerFontSz, Colors.White);
    }

    private void ComputeOriginalSettingsLayout(float vpW, float vpH, float uiScale, Rect2 safe, out float panelScale, out float panelX, out float panelY, out float panelW, out float panelH)
    {
        panelScale = Mathf.Min(vpW / 1920.0f, vpH / 1080.0f) * 3.5f;
        panelW = 310.0f * panelScale;
        panelH = 248.0f * panelScale;
        panelX = (vpW - panelW) * 0.5f;
        panelY = Mathf.Max(safe.Position.Y + 20.0f * uiScale, (vpH - panelH) * 0.5f - 10.0f * uiScale);
    }

    private void DrawOriginalSettingsSprites(CanvasItem canvas, float vpW, float vpH, float uiScale, Rect2 safe)
    {
        canvas.DrawRect(new Rect2(0.0f, 0.0f, vpW, vpH), new Color(0.0f, 0.0f, 0.0f, 0.65f));

        ComputeOriginalSettingsLayout(vpW, vpH, uiScale, safe, out float panelScale, out float panelX, out float panelY, out float panelW, out float panelH);

        Texture2D bgSpr = _assetMgr.GetTexture("store_background.png", StoreCatalog.StoreSheet);
        if (bgSpr != null)
        {
            canvas.DrawTextureRect(bgSpr, new Rect2(panelX, panelY, panelW, panelH), false);
        }

        float centerX = panelX + panelW * 0.5f;
        float iconSz = 50.0f * panelScale;
        float iconGap = 24.0f * panelScale;
        float rowY = panelY + 46.0f * panelScale;

        _origSettingsHelpRect = new Rect2(centerX - iconSz * 1.5f - iconGap, rowY, iconSz, iconSz);
        _origSettingsSoundRect = new Rect2(centerX - iconSz * 0.5f, rowY, iconSz, iconSz);
        _origSettingsCreditsRect = new Rect2(centerX + iconSz * 0.5f + iconGap, rowY, iconSz, iconSz);

        bool helpActive = _origSettingsHelpRect.HasPoint(_mousePos) || _origSettingsSelectedIndex == 0;
        bool soundActive = _origSettingsSoundRect.HasPoint(_mousePos) || _origSettingsSelectedIndex == 1;
        bool creditsActive = _origSettingsCreditsRect.HasPoint(_mousePos) || _origSettingsSelectedIndex == 2;

        Texture2D helpSpr = _assetMgr.GetTexture("help_btn.png", "menus/ui_sprite_sheet.kss");
        if (helpSpr != null)
        {
            Rect2 r = helpActive ? new Rect2(_origSettingsHelpRect.Position - new Vector2(3.0f, 3.0f) * uiScale, _origSettingsHelpRect.Size + new Vector2(6.0f, 6.0f) * uiScale) : _origSettingsHelpRect;
            canvas.DrawTextureRect(helpSpr, r, false, helpActive ? new Color(1.12f, 1.12f, 1.12f) : Colors.White);
        }

        string soundFrame = _inputConfig.SoundMuted ? "sound_off_btn.png" : "sound_btn.png";
        Texture2D soundSpr = _assetMgr.GetTexture(soundFrame, "menus/ui_sprite_sheet.kss");
        if (soundSpr != null)
        {
            Rect2 r = soundActive ? new Rect2(_origSettingsSoundRect.Position - new Vector2(3.0f, 3.0f) * uiScale, _origSettingsSoundRect.Size + new Vector2(6.0f, 6.0f) * uiScale) : _origSettingsSoundRect;
            canvas.DrawTextureRect(soundSpr, r, false, soundActive ? new Color(1.12f, 1.12f, 1.12f) : Colors.White);
        }

        Texture2D infoSpr = _assetMgr.GetTexture("info_btn.png", "menus/ui_sprite_sheet.kss");
        if (infoSpr != null)
        {
            Rect2 r = creditsActive ? new Rect2(_origSettingsCreditsRect.Position - new Vector2(3.0f, 3.0f) * uiScale, _origSettingsCreditsRect.Size + new Vector2(6.0f, 6.0f) * uiScale) : _origSettingsCreditsRect;
            canvas.DrawTextureRect(infoSpr, r, false, creditsActive ? new Color(1.12f, 1.12f, 1.12f) : Colors.White);
        }

        float btnW = 210.0f * panelScale;
        float btnH = 23.0f * panelScale;
        _origSettingsLeaderboardRect = new Rect2(centerX - btnW * 0.5f, panelY + 116.0f * panelScale, btnW, btnH);
        _origSettingsControlsRect = new Rect2(centerX - btnW * 0.5f, panelY + 144.0f * panelScale, btnW, btnH);
        _origSettingsGraphicsRect = new Rect2(centerX - btnW * 0.5f, panelY + 172.0f * panelScale, btnW, btnH);

        float backSz = 36.0f * panelScale;
        _origSettingsBackRect = new Rect2(panelX + 14.0f * panelScale, panelY + panelH - backSz - 12.0f * panelScale, backSz, backSz);
        bool backActive = _origSettingsBackRect.HasPoint(_mousePos) || _origSettingsSelectedIndex == 6;
        Texture2D backSpr = _assetMgr.GetTexture("back_btn.png", "menus/ui_sprite_sheet.kss");
        if (backSpr != null)
        {
            Rect2 r = backActive ? new Rect2(_origSettingsBackRect.Position - new Vector2(2.0f, 2.0f) * uiScale, _origSettingsBackRect.Size + new Vector2(4.0f, 4.0f) * uiScale) : _origSettingsBackRect;
            canvas.DrawTextureRect(backSpr, r, false, backActive ? new Color(1.12f, 1.12f, 1.12f) : Colors.White);
        }
    }

    private void DrawOriginalSettingsText(CanvasItem canvas, float vpW, float vpH, float uiScale, Rect2 safe, Font hvdBig)
    {
        ComputeOriginalSettingsLayout(vpW, vpH, uiScale, safe, out float panelScale, out float panelX, out float panelY, out float panelW, out float panelH);
        float centerX = panelX + panelW * 0.5f;

        int titleSz = Mathf.Max(18, Mathf.RoundToInt(18.0f * panelScale));
        string title = "SETTINGS";
        Vector2 tSz = hvdBig.GetStringSize(title, HorizontalAlignment.Left, -1.0f, titleSz);
        DrawShadowedString(canvas, hvdBig, new Vector2(centerX - tSz.X * 0.5f, panelY + 34.0f * panelScale), title, titleSz, Colors.White, new Vector2(2.5f, 2.5f) * uiScale);

        int iconLblSz = Mathf.Max(11, Mathf.RoundToInt(9.5f * panelScale));
        string soundLbl = _inputConfig.SoundMuted ? "SOUND: OFF" : "SOUND: ON";

        Vector2 hSz = hvdBig.GetStringSize("HELP", HorizontalAlignment.Left, -1.0f, iconLblSz);
        DrawShadowedString(canvas, hvdBig, new Vector2(_origSettingsHelpRect.Position.X + (_origSettingsHelpRect.Size.X - hSz.X) * 0.5f, _origSettingsHelpRect.End.Y + 13.0f * panelScale), "HELP", iconLblSz, _origSettingsSelectedIndex == 0 ? new Color(1.15f, 1.15f, 0.85f) : Colors.White, new Vector2(1.5f, 1.5f) * uiScale);

        Vector2 sSz = hvdBig.GetStringSize(soundLbl, HorizontalAlignment.Left, -1.0f, iconLblSz);
        DrawShadowedString(canvas, hvdBig, new Vector2(_origSettingsSoundRect.Position.X + (_origSettingsSoundRect.Size.X - sSz.X) * 0.5f, _origSettingsSoundRect.End.Y + 13.0f * panelScale), soundLbl, iconLblSz, _origSettingsSelectedIndex == 1 ? new Color(1.15f, 1.15f, 0.85f) : Colors.White, new Vector2(1.5f, 1.5f) * uiScale);

        Vector2 cSz = hvdBig.GetStringSize("CREDITS", HorizontalAlignment.Left, -1.0f, iconLblSz);
        DrawShadowedString(canvas, hvdBig, new Vector2(_origSettingsCreditsRect.Position.X + (_origSettingsCreditsRect.Size.X - cSz.X) * 0.5f, _origSettingsCreditsRect.End.Y + 13.0f * panelScale), "CREDITS", iconLblSz, _origSettingsSelectedIndex == 2 ? new Color(1.15f, 1.15f, 0.85f) : Colors.White, new Vector2(1.5f, 1.5f) * uiScale);

        bool lbActive = _origSettingsLeaderboardRect.HasPoint(_mousePos) || _origSettingsSelectedIndex == 3;
        Color lbFill = lbActive ? new Color(0.52f, 0.28f, 0.06f, 0.96f) : new Color(0.40f, 0.21f, 0.05f, 0.94f);
        Color lbBorder = lbActive ? Colors.Yellow : Colors.Gold;
        Color lbTextCol = lbActive ? new Color(1.15f, 1.15f, 0.88f) : Colors.White;
        int btnFontSz = Mathf.Max(12, Mathf.RoundToInt(10.5f * panelScale));
        DrawCartoonButton(canvas, _origSettingsLeaderboardRect, "GLOBAL LEADERBOARD", lbActive, hvdBig, btnFontSz, uiScale, lbFill, lbBorder, lbTextCol);

        bool ctrlActive = _origSettingsControlsRect.HasPoint(_mousePos) || _origSettingsSelectedIndex == 4;
        Color ctrlFill = ctrlActive ? new Color(0.52f, 0.28f, 0.06f, 0.96f) : new Color(0.40f, 0.21f, 0.05f, 0.94f);
        Color ctrlBorder = ctrlActive ? Colors.Yellow : Colors.Gold;
        Color ctrlTextCol = ctrlActive ? new Color(1.15f, 1.15f, 0.88f) : Colors.White;
        DrawCartoonButton(canvas, _origSettingsControlsRect, "CONTROLS & INPUT MAPPING", ctrlActive, hvdBig, btnFontSz, uiScale, ctrlFill, ctrlBorder, ctrlTextCol);

        bool gfxActive = _origSettingsGraphicsRect.HasPoint(_mousePos) || _origSettingsSelectedIndex == 5;
        Color gfxFill = gfxActive ? new Color(0.52f, 0.28f, 0.06f, 0.96f) : new Color(0.40f, 0.21f, 0.05f, 0.94f);
        Color gfxBorder = gfxActive ? Colors.Yellow : Colors.Gold;
        Color gfxTextCol = gfxActive ? new Color(1.15f, 1.15f, 0.88f) : Colors.White;
        DrawCartoonButton(canvas, _origSettingsGraphicsRect, "GRAPHICS & HARDWARE", gfxActive, hvdBig, btnFontSz, uiScale, gfxFill, gfxBorder, gfxTextCol);

        int baseHintSz = Mathf.Max(14, Mathf.RoundToInt(22.0f * uiScale));
        string hint = "[L] Ranks   |   [H] Help   |   [M] Sound   |   [C] Credits   |   [K] Controls   |   [ESC] Back";
        int hintSz = FitFontSize(hvdBig, hint, baseHintSz, safe.Size.X - 24.0f * uiScale, 12);
        Vector2 hintVec = hvdBig.GetStringSize(hint, HorizontalAlignment.Left, -1.0f, hintSz);
        float footerY = Mathf.Min(safe.End.Y - 12.0f * uiScale, panelY + panelH + 34.0f * uiScale);
        DrawShadowedString(canvas, hvdBig, new Vector2(centerX - hintVec.X * 0.5f, footerY), hint, hintSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale, 0.72f);
    }

    private void DrawControlsSprites(CanvasItem canvas, float vpW, float vpH, float uiScale, Rect2 safe)
    {
        canvas.DrawRect(new Rect2(0.0f, 0.0f, vpW, vpH), new Color(0.0f, 0.0f, 0.0f, 0.68f));

        ComputeOriginalSettingsLayout(vpW, vpH, uiScale, safe, out float panelScale, out float panelX, out float panelY, out float panelW, out float panelH);

        Texture2D bgSpr = _assetMgr.GetTexture("store_background.png", StoreCatalog.StoreSheet);
        if (bgSpr != null)
        {
            canvas.DrawTextureRect(bgSpr, new Rect2(panelX, panelY, panelW, panelH), false);
        }

        float backSz = 36.0f * panelScale;
        _controlsBackBtnRect = new Rect2(panelX + 14.0f * panelScale, panelY + panelH - backSz - 12.0f * panelScale, backSz, backSz);
        bool backActive = _controlsBackBtnRect.HasPoint(_mousePos);
        Texture2D backSpr = _assetMgr.GetTexture("back_btn.png", "menus/ui_sprite_sheet.kss");
        if (backSpr != null)
        {
            Rect2 r = backActive ? new Rect2(_controlsBackBtnRect.Position - new Vector2(2.0f, 2.0f) * uiScale, _controlsBackBtnRect.Size + new Vector2(4.0f, 4.0f) * uiScale) : _controlsBackBtnRect;
            canvas.DrawTextureRect(backSpr, r, false, backActive ? new Color(1.12f, 1.12f, 1.12f) : Colors.White);
        }
    }

    private void DrawControlsText(CanvasItem canvas, float vpW, float vpH, float uiScale, Rect2 safe, Font hvdBig, Font hvdSmall, Font tektonFont)
    {
        ComputeOriginalSettingsLayout(vpW, vpH, uiScale, safe, out float panelScale, out float panelX, out float panelY, out float panelW, out float panelH);
        float centerX = panelX + panelW * 0.5f;

        int titleSz = Mathf.Max(16, Mathf.RoundToInt(15.0f * panelScale));
        string title = "CONTROLS & INPUT MAPPING";
        Vector2 tSz = hvdBig.GetStringSize(title, HorizontalAlignment.Left, -1.0f, titleSz);
        DrawShadowedString(canvas, hvdBig, new Vector2(centerX - tSz.X * 0.5f, panelY + 24.0f * panelScale), title, titleSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale);

        float tabW = 120.0f * panelScale;
        float tabH = 20.0f * panelScale;
        _controlsTabKeyboardRect = new Rect2(centerX - tabW - 4.0f * panelScale, panelY + 34.0f * panelScale, tabW, tabH);
        _controlsTabGamepadRect = new Rect2(centerX + 4.0f * panelScale, panelY + 34.0f * panelScale, tabW, tabH);

        bool kbTabActive = _controlsTab == ControlsTab.Keyboard;
        bool gpTabActive = _controlsTab == ControlsTab.Gamepad;
        int tabFontSz = Mathf.Max(11, Mathf.RoundToInt(9.5f * panelScale));

        DrawCartoonButton(canvas, _controlsTabKeyboardRect, "KEYBOARD", kbTabActive, hvdBig, tabFontSz, uiScale, kbTabActive ? new Color(0.52f, 0.28f, 0.06f, 0.96f) : new Color(0.24f, 0.12f, 0.04f, 0.85f), kbTabActive ? Colors.Yellow : Colors.Gray, Colors.White);
        DrawCartoonButton(canvas, _controlsTabGamepadRect, "GAMEPAD / CONTROLLER", gpTabActive, hvdBig, tabFontSz, uiScale, gpTabActive ? new Color(0.52f, 0.28f, 0.06f, 0.96f) : new Color(0.24f, 0.12f, 0.04f, 0.85f), gpTabActive ? Colors.Yellow : Colors.Gray, Colors.White);

        float rowStartY = panelY + 60.0f * panelScale;
        float rowStep = 21.0f * panelScale;
        float rowH = 19.0f * panelScale;
        float rowX = panelX + 16.0f * panelScale;
        float rowW = panelW - 32.0f * panelScale;

        float keyBtnW = 110.0f * panelScale;
        float keyBtnH = 18.0f * panelScale;
        float keyBtnX = rowX + rowW - keyBtnW;

        int labelFontSz = Mathf.Max(12, Mathf.RoundToInt(10.0f * panelScale));
        int btnFontSz = Mathf.Max(10, Mathf.RoundToInt(9.0f * panelScale));

        if (_controlsTab == ControlsTab.Keyboard)
        {
            for (int i = 0; i < ControlsActions.Length; i++)
            {
                float ry = rowStartY + i * rowStep;
                Rect2 rowRect = new Rect2(rowX, ry, rowW, rowH);
                Rect2 btnRect = new Rect2(keyBtnX, ry + (rowH - keyBtnH) * 0.5f, keyBtnW, keyBtnH);
                _controlsRowRects[i] = rowRect;
                _controlsKeyBtnRects[i] = btnRect;

                bool isRebinding = _rebindingActionIndex == i;
                bool isHovered = rowRect.HasPoint(_mousePos);
                bool isSelected = _rebindingActionIndex == -1 && _controlsSelectedIndex == i;
                bool highlight = isRebinding || isHovered || isSelected;

                if (highlight)
                {
                    Color highlightFill = isRebinding
                        ? new Color(0.70f, 0.30f, 0.05f, 0.40f)
                        : new Color(0.55f, 0.30f, 0.06f, 0.28f);
                    canvas.DrawRect(rowRect, highlightFill, true);
                    canvas.DrawRect(rowRect, isRebinding ? Colors.Yellow : Colors.Gold, false, 1.2f * uiScale);
                }

                string actionName = _inputConfig.GetActionName(ControlsActions[i]);
                Color labelCol = isRebinding ? Colors.Yellow : (highlight ? Colors.White : Colors.Gold);
                float labelY = ry + (rowH + 6.0f * panelScale) * 0.5f;
                DrawShadowedString(canvas, hvdSmall, new Vector2(rowX + 8.0f * panelScale, labelY), actionName, labelFontSz, labelCol, new Vector2(1.5f, 1.5f) * uiScale, 0.6f);

                string keyText = isRebinding ? "> PRESS KEY <" : $"[ {_inputConfig.GetKeyName(ControlsActions[i])} ]";
                Color btnFill = isRebinding
                    ? new Color(0.68f, 0.24f, 0.05f, 0.98f)
                    : (highlight ? new Color(0.52f, 0.28f, 0.06f, 0.96f) : new Color(0.38f, 0.20f, 0.05f, 0.92f));
                Color btnBorder = isRebinding ? Colors.Yellow : (highlight ? Colors.Yellow : Colors.Gold);
                Color btnTextCol = isRebinding ? Colors.Yellow : (highlight ? new Color(1.15f, 1.15f, 0.88f) : Colors.White);

                DrawCartoonButton(canvas, btnRect, keyText, highlight, hvdBig, btnFontSz, uiScale, btnFill, btnBorder, btnTextCol);
            }
        }
        else
        {
            for (int i = 0; i < InputBindingConfig.JoypadActions.Length; i++)
            {
                float ry = rowStartY + i * rowStep;
                Rect2 rowRect = new Rect2(rowX, ry, rowW, rowH);
                Rect2 btnRect = new Rect2(keyBtnX, ry + (rowH - keyBtnH) * 0.5f, keyBtnW, keyBtnH);
                _controlsJoyRowRects[i] = rowRect;
                _controlsJoyBtnRects[i] = btnRect;

                bool isRebinding = _rebindingJoyActionIndex == i;
                bool isHovered = rowRect.HasPoint(_mousePos);
                bool isSelected = _rebindingJoyActionIndex == -1 && _controlsSelectedIndex == i;
                bool highlight = isRebinding || isHovered || isSelected;

                if (highlight)
                {
                    Color highlightFill = isRebinding
                        ? new Color(0.70f, 0.30f, 0.05f, 0.40f)
                        : new Color(0.55f, 0.30f, 0.06f, 0.28f);
                    canvas.DrawRect(rowRect, highlightFill, true);
                    canvas.DrawRect(rowRect, isRebinding ? Colors.Yellow : Colors.Gold, false, 1.2f * uiScale);
                }

                string actionName = _inputConfig.GetActionName(InputBindingConfig.JoypadActions[i]);
                Color labelCol = isRebinding ? Colors.Yellow : (highlight ? Colors.White : Colors.Gold);
                float labelY = ry + (rowH + 6.0f * panelScale) * 0.5f;
                DrawShadowedString(canvas, hvdSmall, new Vector2(rowX + 8.0f * panelScale, labelY), actionName, labelFontSz, labelCol, new Vector2(1.5f, 1.5f) * uiScale, 0.6f);

                string btnText = isRebinding ? "> PRESS BUTTON <" : $"[ {_inputConfig.GetJoyButtonName(InputBindingConfig.JoypadActions[i])} ]";
                Color btnFill = isRebinding
                    ? new Color(0.68f, 0.24f, 0.05f, 0.98f)
                    : (highlight ? new Color(0.52f, 0.28f, 0.06f, 0.96f) : new Color(0.38f, 0.20f, 0.05f, 0.92f));
                Color btnBorder = isRebinding ? Colors.Yellow : (highlight ? Colors.Yellow : Colors.Gold);
                Color btnTextCol = isRebinding ? Colors.Yellow : (highlight ? new Color(1.15f, 1.15f, 0.88f) : Colors.White);

                DrawCartoonButton(canvas, btnRect, btnText, highlight, hvdBig, btnFontSz, uiScale, btnFill, btnBorder, btnTextCol);
            }

            string devText = $"CONTROLLER: {_activeInputDevice}";
            int devFontSz = Mathf.Max(11, Mathf.RoundToInt(9.5f * panelScale));
            Vector2 devSz = hvdSmall.GetStringSize(devText, HorizontalAlignment.Left, -1.0f, devFontSz);
            DrawShadowedString(canvas, hvdSmall, new Vector2(centerX - devSz.X * 0.5f, rowStartY + 5 * rowStep + 12.0f * panelScale), devText, devFontSz, Colors.LightGreen, new Vector2(1.2f, 1.2f) * uiScale);
        }

        float rBtnW = 144.0f * panelScale;
        float rBtnH = 22.0f * panelScale;
        float rBtnY = panelY + 192.0f * panelScale;
        _controlsResetBtnRect = new Rect2(centerX - rBtnW * 0.5f + 16.0f * panelScale, rBtnY, rBtnW, rBtnH);

        int resetTargetIdx = _controlsTab == ControlsTab.Keyboard ? 6 : 5;
        bool resetActive = _controlsResetBtnRect.HasPoint(_mousePos) || (_rebindingActionIndex == -1 && _rebindingJoyActionIndex == -1 && _controlsSelectedIndex == resetTargetIdx);
        Color resetFill = resetActive ? new Color(0.50f, 0.22f, 0.06f, 0.96f) : new Color(0.38f, 0.18f, 0.05f, 0.94f);
        DrawCartoonButton(canvas, _controlsResetBtnRect, "RESET DEFAULTS", resetActive, hvdBig, btnFontSz, uiScale, resetFill, resetActive ? Colors.Yellow : Colors.Gold, Colors.White);

        string hint = (_rebindingActionIndex >= 0 || _rebindingJoyActionIndex >= 0)
            ? "PRESS BUTTON / KEY TO ASSIGN   |   [ESC / BACK] CANCEL"
            : "[CLICK] Rebind   |   [TAB] Mode   |   [R] Reset   |   [ESC] Back";
        int hintSz = Mathf.Max(13, Mathf.RoundToInt(20.0f * uiScale));
        Vector2 hintVec = hvdBig.GetStringSize(hint, HorizontalAlignment.Left, -1.0f, hintSz);
        float footerY = Mathf.Min(safe.End.Y - 12.0f * uiScale, panelY + panelH + 34.0f * uiScale);
        DrawShadowedString(canvas, hvdBig, new Vector2(centerX - hintVec.X * 0.5f, footerY), hint, hintSz, (_rebindingActionIndex >= 0 || _rebindingJoyActionIndex >= 0) ? Colors.Yellow : Colors.White, new Vector2(2.0f, 2.0f) * uiScale, 0.72f);
    }

    private void DrawHelpSprites(CanvasItem canvas, float vpW, float vpH, float uiScale, Rect2 safe)
    {
        canvas.DrawRect(new Rect2(0.0f, 0.0f, vpW, vpH), new Color(0.0f, 0.0f, 0.0f, 0.68f));

        ComputeOriginalSettingsLayout(vpW, vpH, uiScale, safe, out float panelScale, out float panelX, out float panelY, out float panelW, out float panelH);
        float centerX = panelX + panelW * 0.5f;

        SpriteFrameData pageSpr = _assetMgr.GetFrame(HelpPageFrames[_helpPageIndex], "menus/ui_sprite_sheet.kss");
        if (pageSpr?.Texture != null)
        {
            Vector2 drawSz = pageSpr.DrawSize * (panelScale * 0.82f);
            Vector2 drawPos = new Vector2(centerX - drawSz.X * 0.5f, panelY + 24.0f * panelScale);
            canvas.DrawTextureRect(pageSpr.Texture, new Rect2(drawPos, drawSz), false);
        }

        float arrowW = 28.0f * panelScale;
        float arrowH = 44.0f * panelScale;
        float arrowY = panelY + 94.0f * panelScale;
        _helpLeftBtnRect = new Rect2(panelX - arrowW - 8.0f * panelScale, arrowY, arrowW, arrowH);
        _helpRightBtnRect = new Rect2(panelX + panelW + 8.0f * panelScale, arrowY, arrowW, arrowH);

        Texture2D leftSpr = _assetMgr.GetTexture("arrow_left.png", StoreCatalog.StoreSheet);
        if (leftSpr != null)
        {
            canvas.DrawTextureRect(leftSpr, _helpLeftBtnRect, false, _helpLeftBtnRect.HasPoint(_mousePos) ? new Color(1.12f, 1.12f, 1.12f) : Colors.White);
        }
        Texture2D rightSpr = _assetMgr.GetTexture("arrow_right.png", StoreCatalog.StoreSheet);
        if (rightSpr != null)
        {
            canvas.DrawTextureRect(rightSpr, _helpRightBtnRect, false, _helpRightBtnRect.HasPoint(_mousePos) ? new Color(1.12f, 1.12f, 1.12f) : Colors.White);
        }

        float tutW = 88.0f * panelScale;
        float tutH = 39.0f * panelScale;
        _helpTutorialBtnRect = new Rect2(centerX + 20.0f * panelScale, panelY + panelH - tutH + 8.0f * panelScale, tutW, tutH);
        string tutFrame = _inputConfig.TutorialEnabled ? "help_on_btn.png" : "help_off_btn.png";
        Texture2D tutSpr = _assetMgr.GetTexture(tutFrame, "menus/ui_sprite_sheet.kss");
        if (tutSpr != null)
        {
            canvas.DrawTextureRect(tutSpr, _helpTutorialBtnRect, false, _helpTutorialBtnRect.HasPoint(_mousePos) ? new Color(1.1f, 1.1f, 1.1f) : Colors.White);
        }

        float backSz = 38.0f * panelScale;
        _helpBackBtnRect = new Rect2(centerX - 96.0f * panelScale, panelY + panelH - backSz + 8.0f * panelScale, backSz, backSz);
        Texture2D backSpr = _assetMgr.GetTexture("back_btn.png", "menus/ui_sprite_sheet.kss");
        if (backSpr != null)
        {
            canvas.DrawTextureRect(backSpr, _helpBackBtnRect, false, _helpBackBtnRect.HasPoint(_mousePos) ? new Color(1.12f, 1.12f, 1.12f) : Colors.White);
        }
    }

    private void DrawHelpText(CanvasItem canvas, float vpW, float vpH, float uiScale, Rect2 safe, Font hvdBig)
    {
        ComputeOriginalSettingsLayout(vpW, vpH, uiScale, safe, out float panelScale, out float panelX, out float panelY, out float panelW, out float panelH);
        float centerX = panelX + panelW * 0.5f;

        int pageFontSz = Mathf.Max(14, Mathf.RoundToInt(13.0f * panelScale));
        string pageTxt = $"HELP ({_helpPageIndex + 1} / {HelpPageFrames.Length})";
        Vector2 pSz = hvdBig.GetStringSize(pageTxt, HorizontalAlignment.Left, -1.0f, pageFontSz);
        DrawShadowedString(canvas, hvdBig, new Vector2(centerX - pSz.X * 0.5f, panelY + 14.0f * panelScale), pageTxt, pageFontSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale);

        int baseHintSz = Mathf.Max(14, Mathf.RoundToInt(22.0f * uiScale));
        string hint = "[LEFT/RIGHT] Page   |   [T] Toggle Tutorial   |   [ESC] Back";
        int hintSz = FitFontSize(hvdBig, hint, baseHintSz, safe.Size.X - 24.0f * uiScale, 12);
        Vector2 hSz = hvdBig.GetStringSize(hint, HorizontalAlignment.Left, -1.0f, hintSz);
        DrawShadowedString(canvas, hvdBig, new Vector2(centerX - hSz.X * 0.5f, safe.End.Y - 12.0f * uiScale), hint, hintSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale, 0.72f);
    }

    private void DrawCreditsSprites(CanvasItem canvas, float vpW, float vpH, float uiScale, Rect2 safe)
    {
        canvas.DrawRect(new Rect2(0.0f, 0.0f, vpW, vpH), new Color(0.0f, 0.0f, 0.0f, 0.68f));

        ComputeOriginalSettingsLayout(vpW, vpH, uiScale, safe, out float panelScale, out float panelX, out float panelY, out float panelW, out float panelH);
        float centerX = panelX + panelW * 0.5f;

        SpriteFrameData credSpr = _assetMgr.GetFrame("credits.png", "menus/ui_sprite_sheet.kss");
        if (credSpr?.Texture != null)
        {
            Vector2 drawSz = credSpr.DrawSize * (panelScale * 0.64f);
            Vector2 drawPos = new Vector2(centerX - drawSz.X * 0.5f, panelY + 8.0f * panelScale);
            canvas.DrawTextureRect(credSpr.Texture, new Rect2(drawPos, drawSz), false);
        }

        float backSz = 38.0f * panelScale;
        _creditsBackBtnRect = new Rect2(centerX - backSz * 0.5f, panelY + panelH - backSz + 10.0f * panelScale, backSz, backSz);
        Texture2D backSpr = _assetMgr.GetTexture("back_btn.png", "menus/ui_sprite_sheet.kss");
        if (backSpr != null)
        {
            canvas.DrawTextureRect(backSpr, _creditsBackBtnRect, false, _creditsBackBtnRect.HasPoint(_mousePos) ? new Color(1.12f, 1.12f, 1.12f) : Colors.White);
        }
    }

    private void DrawCreditsText(CanvasItem canvas, float vpW, float vpH, float uiScale, Rect2 safe, Font hvdBig)
    {
        float cx = vpW * 0.5f;
        int baseHintSz = Mathf.Max(14, Mathf.RoundToInt(22.0f * uiScale));
        string hint = "[ESC] / [SPACE] Back to Settings";
        int hintSz = FitFontSize(hvdBig, hint, baseHintSz, safe.Size.X - 24.0f * uiScale, 12);
        Vector2 hSz = hvdBig.GetStringSize(hint, HorizontalAlignment.Left, -1.0f, hintSz);
        DrawShadowedString(canvas, hvdBig, new Vector2(cx - hSz.X * 0.5f, safe.End.Y - 12.0f * uiScale), hint, hintSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale, 0.72f);
    }

    private void ComputeSettingsPanelLayout(float vpW, float vpH, float uiScale, Rect2 safe, out float panelScale, out float panelX, out float panelY, out float panelW, out float panelH)
    {
        panelScale = Mathf.Min(vpW / 1920.0f, vpH / 1080.0f) * 3.6f;
        panelW = 356.0f * panelScale;
        panelH = 256.0f * panelScale;
        panelX = (vpW - panelW) * 0.5f;
        panelY = Mathf.Max(safe.Position.Y + 24.0f * uiScale, (vpH - panelH) * 0.5f - 8.0f * uiScale);
    }

    private void DrawGraphicsSettingsSprites(CanvasItem canvas, float vpW, float vpH, float uiScale, Rect2 safe)
    {
        canvas.DrawRect(new Rect2(0.0f, 0.0f, vpW, vpH), new Color(0.0f, 0.0f, 0.0f, 0.68f));

        ComputeSettingsPanelLayout(vpW, vpH, uiScale, safe, out float panelScale, out float panelX, out float panelY, out float panelW, out float panelH);

        Texture2D bgSpr = _assetMgr.GetTexture("store_background.png", StoreCatalog.StoreSheet);
        if (bgSpr != null)
        {
            canvas.DrawTextureRect(bgSpr, new Rect2(panelX, panelY, panelW, panelH), false);
        }

        float exitW = 46.0f * panelScale;
        float exitH = 20.0f * panelScale;
        _settingsExitBtnRect = new Rect2(panelX + panelW - exitW - 12.0f * panelScale, panelY + 10.0f * panelScale, exitW, exitH);
        Texture2D exitSpr = _assetMgr.GetTexture("exit_btn.png", StoreCatalog.StoreSheet);
        if (exitSpr != null)
        {
            canvas.DrawTextureRect(exitSpr, _settingsExitBtnRect, false, _settingsExitBtnRect.HasPoint(_mousePos) ? new Color(1.1f, 1.1f, 1.1f) : Colors.White);
        }

        Texture2D leftSpr = _assetMgr.GetTexture("arrow_left.png", StoreCatalog.StoreSheet);
        Texture2D rightSpr = _assetMgr.GetTexture("arrow_right.png", StoreCatalog.StoreSheet);

        float rowStartY = panelY + 46.0f * panelScale;
        float rowH = 21.0f * panelScale;
        float rowX = panelX + 18.0f * panelScale;
        float rowW = panelW - 36.0f * panelScale;
        float arrowW = 12.0f * panelScale;
        float arrowH = 16.0f * panelScale;

        for (int i = 0; i < SettingsRowLabels.Length; i++)
        {
            float ry = rowStartY + i * rowH;
            Rect2 rowRect = new Rect2(rowX, ry, rowW, rowH - 2.0f * panelScale);
            _settingsRowRects[i] = rowRect;

            bool hovered = rowRect.HasPoint(_mousePos);
            bool selected = _settingsSelectedIndex == i;
            if (hovered || selected)
            {
                canvas.DrawRect(rowRect, new Color(0.55f, 0.30f, 0.06f, hovered ? 0.55f : 0.42f), true);
                canvas.DrawRect(rowRect, Colors.Gold, false, 1.5f * uiScale);
            }

            float arrowY = ry + (rowRect.Size.Y - arrowH) * 0.5f;
            Rect2 lRect = new Rect2(rowX + 150.0f * panelScale, arrowY, arrowW, arrowH);
            Rect2 rRect = new Rect2(rowX + rowW - arrowW - 6.0f * panelScale, arrowY, arrowW, arrowH);
            _settingsLeftRects[i] = lRect;
            _settingsRightRects[i] = rRect;

            if (leftSpr != null)
            {
                canvas.DrawTextureRect(leftSpr, lRect, false, lRect.HasPoint(_mousePos) ? new Color(1.15f, 1.15f, 1.15f) : Colors.White);
            }
            if (rightSpr != null)
            {
                canvas.DrawTextureRect(rightSpr, rRect, false, rRect.HasPoint(_mousePos) ? new Color(1.15f, 1.15f, 1.15f) : Colors.White);
            }
        }
    }

    private void DrawGraphicsSettingsText(CanvasItem canvas, float vpW, float vpH, float uiScale, Rect2 safe, Font hvdBig)
    {
        ComputeSettingsPanelLayout(vpW, vpH, uiScale, safe, out float panelScale, out float panelX, out float panelY, out float panelW, out float panelH);

        float centerX = panelX + panelW * 0.5f;
        int titleFontSz = Mathf.Max(16, Mathf.RoundToInt(15.0f * panelScale));
        string title = "GRAPHICS & HARDWARE";
        Vector2 titleSz = hvdBig.GetStringSize(title, HorizontalAlignment.Left, -1.0f, titleFontSz);
        DrawShadowedString(canvas, hvdBig, new Vector2(centerX - titleSz.X * 0.5f, panelY + 32.0f * panelScale), title, titleFontSz, Colors.White, new Vector2(2.2f, 2.2f) * uiScale);

        float rowStartY = panelY + 46.0f * panelScale;
        float rowH = 21.0f * panelScale;
        float rowX = panelX + 18.0f * panelScale;
        float rowW = panelW - 36.0f * panelScale;
        float arrowW = 12.0f * panelScale;
        float labelMaxW = 138.0f * panelScale;
        float valAreaLeft = rowX + 150.0f * panelScale + arrowW + 4.0f * panelScale;
        float valAreaRight = rowX + rowW - arrowW - 10.0f * panelScale;
        float valMaxW = Mathf.Max(40.0f, valAreaRight - valAreaLeft);
        float valCenterX = (valAreaLeft + valAreaRight) * 0.5f;

        int baseRowFontSz = Mathf.Max(12, Mathf.RoundToInt(10.0f * panelScale));
        Vector2 shadowOff = new Vector2(1.6f, 1.6f) * uiScale;

        for (int i = 0; i < SettingsRowLabels.Length; i++)
        {
            float ry = rowStartY + i * rowH;
            bool active = _settingsSelectedIndex == i || _settingsRowRects[i].HasPoint(_mousePos);
            Color rowColor = active ? new Color(1.16f, 1.16f, 0.88f) : Colors.White;

            string labelText = SettingsRowLabels[i];
            int labelFontSz = FitFontSize(hvdBig, labelText, baseRowFontSz, labelMaxW, 10);
            Vector2 lSz = hvdBig.GetStringSize(labelText, HorizontalAlignment.Left, -1.0f, labelFontSz);
            float labelY = ry + ((rowH - 2.0f * panelScale) + lSz.Y * 0.56f) * 0.5f;
            DrawShadowedString(canvas, hvdBig, new Vector2(rowX + 8.0f * panelScale, labelY), labelText, labelFontSz, rowColor, shadowOff, 0.72f);

            string valText = GetSettingValueLabel(i);
            int valFontSz = FitFontSize(hvdBig, valText, baseRowFontSz, valMaxW, 10);
            Vector2 valSz = hvdBig.GetStringSize(valText, HorizontalAlignment.Left, -1.0f, valFontSz);
            float valY = ry + ((rowH - 2.0f * panelScale) + valSz.Y * 0.56f) * 0.5f;
            DrawShadowedString(canvas, hvdBig, new Vector2(valCenterX - valSz.X * 0.5f, valY), valText, valFontSz, rowColor, shadowOff, 0.72f);
        }

        int baseFooterSz = Mathf.Max(14, Mathf.RoundToInt(22.0f * uiScale));
        float footerY = Mathf.Min(safe.End.Y - 10.0f * uiScale, panelY + panelH + 38.0f * uiScale);
        string settingsHint = "[UP/DOWN] Select   |   [LEFT/RIGHT] Change   |   [F3] Telemetry   |   [ESC] Save & Back";
        int footerFontSz = FitFontSize(hvdBig, settingsHint, baseFooterSz, safe.Size.X - 24.0f * uiScale, 12);
        Vector2 shSz = hvdBig.GetStringSize(settingsHint, HorizontalAlignment.Left, -1.0f, footerFontSz);
        DrawShadowedString(canvas, hvdBig, new Vector2(centerX - shSz.X * 0.5f, footerY), settingsHint, footerFontSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale, 0.72f);
    }

    private void ComputeLeaderboardLayout(float vpW, float vpH, float uiScale, Rect2 safe, out float panelScale, out float panelX, out float panelY, out float panelW, out float panelH)
    {
        panelScale = Mathf.Min(vpW / 1920.0f, vpH / 1080.0f) * 3.4f;
        panelW = 390.0f * panelScale;
        panelH = 254.0f * panelScale;
        panelX = (vpW - panelW) * 0.5f;
        panelY = Mathf.Max(safe.Position.Y + 12.0f * uiScale, (vpH - panelH) * 0.5f);
    }

    private void DrawLeaderboardSprites(CanvasItem canvas, float vpW, float vpH, float uiScale, Rect2 safe)
    {
        canvas.DrawRect(new Rect2(0.0f, 0.0f, vpW, vpH), new Color(0.0f, 0.0f, 0.0f, 0.70f));

        ComputeLeaderboardLayout(vpW, vpH, uiScale, safe, out float panelScale, out float panelX, out float panelY, out float panelW, out float panelH);

        Texture2D bgSpr = _assetMgr.GetTexture("store_background.png", StoreCatalog.StoreSheet);
        if (bgSpr != null)
        {
            canvas.DrawTextureRect(bgSpr, new Rect2(panelX, panelY, panelW, panelH), false);
        }

        float backSz = 28.0f * panelScale;
        _leaderboardBackBtnRect = new Rect2(panelX + 16.0f * panelScale, panelY + panelH - backSz - 8.0f * panelScale, backSz, backSz);
        bool backActive = _leaderboardBackBtnRect.HasPoint(_mousePos);
        Texture2D backSpr = _assetMgr.GetTexture("back_btn.png", "menus/ui_sprite_sheet.kss");
        if (backSpr != null)
        {
            Rect2 r = backActive ? new Rect2(_leaderboardBackBtnRect.Position - new Vector2(2.0f, 2.0f) * uiScale, _leaderboardBackBtnRect.Size + new Vector2(4.0f, 4.0f) * uiScale) : _leaderboardBackBtnRect;
            canvas.DrawTextureRect(backSpr, r, false, backActive ? new Color(1.12f, 1.12f, 1.12f) : Colors.White);
        }

        float fltW = 94.0f * panelScale;
        float fltH = 21.0f * panelScale;
        _leaderboardFilterBtnRect = new Rect2(panelX + panelW - fltW - 14.0f * panelScale, panelY + 14.0f * panelScale, fltW, fltH);

        float arrowSz = 18.0f * panelScale;
        float arrowX = panelX + panelW - arrowSz - 14.0f * panelScale;
        _leaderboardUpBtnRect = new Rect2(arrowX, panelY + 54.0f * panelScale, arrowSz, arrowSz);
        _leaderboardDownBtnRect = new Rect2(arrowX, panelY + 160.0f * panelScale, arrowSz, arrowSz);
    }

    private void DrawLeaderboardText(CanvasItem canvas, float vpW, float vpH, float uiScale, Rect2 safe, Font hvdBig, Font hvdMed, Font hvdSmall, Font tektonFont)
    {
        ComputeLeaderboardLayout(vpW, vpH, uiScale, safe, out float panelScale, out float panelX, out float panelY, out float panelW, out float panelH);
        float centerX = panelX + panelW * 0.5f;

        string title = "GLOBAL LEADERBOARD";
        float maxTitleW = panelW - _leaderboardFilterBtnRect.Size.X - 44.0f * panelScale;
        int baseTitleSz = Mathf.Max(15, Mathf.RoundToInt(15.5f * panelScale));
        int titleSz = FitFontSize(hvdBig, title, baseTitleSz, maxTitleW, 12);
        DrawShadowedString(canvas, hvdBig, new Vector2(panelX + 18.0f * panelScale, panelY + 30.0f * panelScale), title, titleSz, Colors.Gold, new Vector2(2.2f, 2.2f) * uiScale);

        bool fltHov = _leaderboardFilterBtnRect.HasPoint(_mousePos);
        string fltLabel = _leaderboardFriendsOnly ? "FRIENDS ONLY" : "ALL PLAYERS";
        int fltFontSz = Mathf.Max(10, Mathf.RoundToInt(9.0f * panelScale));
        DrawCartoonButton(canvas, _leaderboardFilterBtnRect, fltLabel, fltHov, hvdMed, fltFontSz, uiScale, fltHov ? new Color(0.55f, 0.32f, 0.08f, 0.95f) : new Color(0.40f, 0.22f, 0.05f, 0.90f), fltHov ? Colors.Yellow : Colors.Gold, Colors.White);

        int totalEntries = _leaderboardMgr.GetEntryCount(_accountMgr.CurrentUser?.Id, _leaderboardFriendsOnly);
        bool canScrollUp = _leaderboardScrollOffset > 0;
        bool canScrollDown = _leaderboardScrollOffset < Math.Max(0, totalEntries - 6);

        float arrowX = _leaderboardUpBtnRect.Position.X;
        float arrowSz = _leaderboardUpBtnRect.Size.X;
        float trackX = arrowX + (arrowSz - 4.0f * panelScale) * 0.5f;
        float trackY = panelY + 74.0f * panelScale;
        float trackH = 84.0f * panelScale;
        canvas.DrawRect(new Rect2(trackX, trackY, 4.0f * panelScale, trackH), new Color(0.12f, 0.07f, 0.03f, 0.70f), true);

        int maxOffset = Math.Max(0, totalEntries - 6);
        float thumbH = maxOffset > 0 ? Math.Max(14.0f * panelScale, trackH * (6.0f / totalEntries)) : trackH;
        float thumbProg = maxOffset > 0 ? (float)_leaderboardScrollOffset / maxOffset : 0.0f;
        float thumbY = trackY + thumbProg * (trackH - thumbH);
        canvas.DrawRect(new Rect2(trackX - 1.0f * panelScale, thumbY, 6.0f * panelScale, thumbH), canScrollUp || canScrollDown ? Colors.Gold : Colors.Gray, true);

        bool upHov = _leaderboardUpBtnRect.HasPoint(_mousePos);
        DrawCartoonButton(canvas, _leaderboardUpBtnRect, "^", upHov && canScrollUp, hvdBig, Mathf.Max(10, Mathf.RoundToInt(10.0f * panelScale)), uiScale, canScrollUp ? (upHov ? new Color(0.55f, 0.35f, 0.1f, 0.95f) : new Color(0.40f, 0.22f, 0.05f, 0.9f)) : new Color(0.2f, 0.2f, 0.2f, 0.6f), canScrollUp ? Colors.Gold : Colors.Gray, canScrollUp ? Colors.White : Colors.DimGray);

        bool downHov = _leaderboardDownBtnRect.HasPoint(_mousePos);
        DrawCartoonButton(canvas, _leaderboardDownBtnRect, "v", downHov && canScrollDown, hvdBig, Mathf.Max(10, Mathf.RoundToInt(10.0f * panelScale)), uiScale, canScrollDown ? (downHov ? new Color(0.55f, 0.35f, 0.1f, 0.95f) : new Color(0.40f, 0.22f, 0.05f, 0.9f)) : new Color(0.2f, 0.2f, 0.2f, 0.6f), canScrollDown ? Colors.Gold : Colors.Gray, canScrollDown ? Colors.White : Colors.DimGray);

        int headSz = Mathf.Max(11, Mathf.RoundToInt(9.5f * panelScale));
        float headY = panelY + 50.0f * panelScale;
        DrawShadowedString(canvas, tektonFont, new Vector2(panelX + 20.0f * panelScale, headY), "RANK", headSz, Colors.Gold, new Vector2(1.5f, 1.5f) * uiScale);
        DrawShadowedString(canvas, tektonFont, new Vector2(panelX + 58.0f * panelScale, headY), "RIDER", headSz, Colors.Gold, new Vector2(1.5f, 1.5f) * uiScale);
        DrawShadowedString(canvas, tektonFont, new Vector2(panelX + 164.0f * panelScale, headY), "SCORE", headSz, Colors.Gold, new Vector2(1.5f, 1.5f) * uiScale);
        DrawShadowedString(canvas, tektonFont, new Vector2(panelX + 226.0f * panelScale, headY), "BANANAS", headSz, Colors.Gold, new Vector2(1.5f, 1.5f) * uiScale);
        DrawShadowedString(canvas, tektonFont, new Vector2(panelX + 282.0f * panelScale, headY), "SUIT", headSz, Colors.Gold, new Vector2(1.5f, 1.5f) * uiScale);

        List<GlobalLeaderboardEntry> list = _leaderboardMgr.GetDisplayEntriesPaged(_accountMgr.CurrentUser?.Id, _leaderboardFriendsOnly, _leaderboardScrollOffset, 6);
        int rowSz = Mathf.Max(11, Mathf.RoundToInt(9.0f * panelScale));
        float rowStartY = panelY + 68.0f * panelScale;
        float rowGap = 19.5f * panelScale;

        for (int i = 0; i < list.Count; i++)
        {
            GlobalLeaderboardEntry entry = list[i];
            float ry = rowStartY + i * rowGap;

            if (entry.IsCurrentPlayer)
            {
                Rect2 rowBox = new Rect2(panelX + 16.0f * panelScale, ry - 13.0f * panelScale, 334.0f * panelScale, 17.0f * panelScale);
                canvas.DrawRect(rowBox, new Color(1.0f, 0.85f, 0.2f, 0.22f), true);
                canvas.DrawRect(rowBox, new Color(1.0f, 0.9f, 0.3f, 0.75f), false, 1.5f * uiScale);
            }

            Color rankCol = entry.Rank switch
            {
                1 => Colors.Gold,
                2 => new Color(0.88f, 0.88f, 0.95f),
                3 => new Color(0.85f, 0.55f, 0.28f),
                _ => Colors.White
            };

            Color textCol = entry.IsCurrentPlayer ? Colors.Yellow : Colors.White;
            string friendStar = entry.IsFriend ? "* " : "";
            DrawShadowedString(canvas, hvdMed, new Vector2(panelX + 20.0f * panelScale, ry), $"#{entry.Rank}", rowSz, rankCol, new Vector2(1.2f, 1.2f) * uiScale);
            DrawShadowedString(canvas, hvdMed, new Vector2(panelX + 58.0f * panelScale, ry), friendStar + entry.PlayerName, rowSz, textCol, new Vector2(1.2f, 1.2f) * uiScale);
            DrawShadowedString(canvas, hvdMed, new Vector2(panelX + 164.0f * panelScale, ry), entry.Score.ToString("N0"), rowSz, textCol, new Vector2(1.2f, 1.2f) * uiScale);
            DrawShadowedString(canvas, hvdMed, new Vector2(panelX + 226.0f * panelScale, ry), entry.Bananas.ToString("N0"), rowSz, textCol, new Vector2(1.2f, 1.2f) * uiScale);
            DrawShadowedString(canvas, hvdMed, new Vector2(panelX + 282.0f * panelScale, ry), entry.Costume.ToUpperInvariant(), rowSz, textCol, new Vector2(1.2f, 1.2f) * uiScale);
        }

        Rect2 riderBox = new Rect2(panelX + 16.0f * panelScale, panelY + 190.0f * panelScale, panelW - 32.0f * panelScale, 20.0f * panelScale);
        canvas.DrawRect(riderBox, new Color(0.18f, 0.10f, 0.04f, 0.92f), true);
        canvas.DrawRect(riderBox, Colors.Gold, false, 1.5f * uiScale);

        int myRank = _leaderboardMgr.GetPlayerRank(_accountMgr.CurrentUser?.Id);
        string statusText = myRank > 0
            ? $"ACTIVE RIDER: {_accountMgr.CurrentUser?.DisplayName}   |   BEST: {_session.HighScore:N0}   |   RANK #{myRank}"
            : $"ACTIVE RIDER: {_accountMgr.CurrentUser?.DisplayName}   |   BEST: {_session.HighScore:N0}   (UNRANKED)";
        int statusSz = Mathf.Max(11, Mathf.RoundToInt(9.5f * panelScale));
        Vector2 statSz = hvdMed.GetStringSize(statusText, HorizontalAlignment.Left, -1.0f, statusSz);
        DrawShadowedString(canvas, hvdMed, new Vector2(centerX - statSz.X * 0.5f, riderBox.Position.Y + 14.5f * panelScale), statusText, statusSz, Colors.Gold, new Vector2(1.2f, 1.2f) * uiScale);

        int hintSz = Mathf.Max(12, Mathf.RoundToInt(9.5f * panelScale));
        int fromNum = totalEntries > 0 ? _leaderboardScrollOffset + 1 : 0;
        int toNum = Math.Min(_leaderboardScrollOffset + 6, totalEntries);
        string hint = $"[ESC] Back   |   [UP/DOWN/WHEEL] Scroll ({fromNum}-{toNum}/{totalEntries})   |   [TAB] Filter";
        float hintX = panelX + 52.0f * panelScale;
        DrawShadowedString(canvas, tektonFont, new Vector2(hintX, panelY + panelH - 12.0f * panelScale), hint, hintSz, Colors.White, new Vector2(1.5f, 1.5f) * uiScale, 0.70f);
    }

    private void ComputeAccountLayout(float vpW, float vpH, float uiScale, Rect2 safe, out float panelScale, out float panelX, out float panelY, out float panelW, out float panelH)
    {
        panelScale = Mathf.Min(vpW / 1920.0f, vpH / 1080.0f) * 3.4f;
        panelW = 320.0f * panelScale;
        panelH = 248.0f * panelScale;
        panelX = (vpW - panelW) * 0.5f;
        panelY = Mathf.Max(safe.Position.Y + 14.0f * uiScale, (vpH - panelH) * 0.5f);
    }

    private void DrawAccountSprites(CanvasItem canvas, float vpW, float vpH, float uiScale, Rect2 safe)
    {
        canvas.DrawRect(new Rect2(0.0f, 0.0f, vpW, vpH), new Color(0.0f, 0.0f, 0.0f, 0.70f));

        ComputeAccountLayout(vpW, vpH, uiScale, safe, out float panelScale, out float panelX, out float panelY, out float panelW, out float panelH);

        Texture2D bgSpr = _assetMgr.GetTexture("store_background.png", StoreCatalog.StoreSheet);
        if (bgSpr != null)
        {
            canvas.DrawTextureRect(bgSpr, new Rect2(panelX, panelY, panelW, panelH), false);
        }

        float backSz = 36.0f * panelScale;
        _accountBackBtnRect = new Rect2(panelX + 14.0f * panelScale, panelY + panelH - backSz - 12.0f * panelScale, backSz, backSz);
        bool backActive = _accountBackBtnRect.HasPoint(_mousePos);
        Texture2D backSpr = _assetMgr.GetTexture("back_btn.png", "menus/ui_sprite_sheet.kss");
        if (backSpr != null)
        {
            Rect2 r = backActive ? new Rect2(_accountBackBtnRect.Position - new Vector2(2.0f, 2.0f) * uiScale, _accountBackBtnRect.Size + new Vector2(4.0f, 4.0f) * uiScale) : _accountBackBtnRect;
            canvas.DrawTextureRect(backSpr, r, false, backActive ? new Color(1.12f, 1.12f, 1.12f) : Colors.White);
        }
    }

    private void DrawAccountText(CanvasItem canvas, float vpW, float vpH, float uiScale, Rect2 safe, Font hvdBig, Font hvdMed, Font hvdSmall, Font tektonFont)
    {
        ComputeAccountLayout(vpW, vpH, uiScale, safe, out float panelScale, out float panelX, out float panelY, out float panelW, out float panelH);
        float centerX = panelX + panelW * 0.5f;

        int titleSz = Mathf.Max(18, Mathf.RoundToInt(18.0f * panelScale));
        string title = "PLAYER ACCOUNT";
        Vector2 tSz = hvdBig.GetStringSize(title, HorizontalAlignment.Left, -1.0f, titleSz);
        DrawShadowedString(canvas, hvdBig, new Vector2(centerX - tSz.X * 0.5f, panelY + 34.0f * panelScale), title, titleSz, Colors.White, new Vector2(2.5f, 2.5f) * uiScale);

        Rect2 infoBox = new Rect2(panelX + 18.0f * panelScale, panelY + 44.0f * panelScale, panelW - 36.0f * panelScale, 56.0f * panelScale);
        canvas.DrawRect(infoBox, new Color(0.18f, 0.10f, 0.04f, 0.90f), true);
        canvas.DrawRect(infoBox, Colors.Gold, false, 2.0f * uiScale);

        int cardHeaderSz = Mathf.Max(12, Mathf.RoundToInt(11.0f * panelScale));
        int cardBodySz = Mathf.Max(10, Mathf.RoundToInt(9.0f * panelScale));

        UserAccount user = _accountMgr.CurrentUser;
        bool isLoggedIn = _accountMgr.IsLoggedIn;

        if (isLoggedIn)
        {
            string statusLine = $"STATUS: ONLINE ({user.Provider.ToString().ToUpperInvariant()})";
            DrawShadowedString(canvas, hvdMed, new Vector2(infoBox.Position.X + 10.0f * panelScale, infoBox.Position.Y + 18.0f * panelScale), statusLine, cardHeaderSz, Colors.LightGreen, new Vector2(1.2f, 1.2f) * uiScale);

            string userLine = $"Rider: {user.DisplayName}   |   {user.Email}";
            DrawShadowedString(canvas, hvdMed, new Vector2(infoBox.Position.X + 10.0f * panelScale, infoBox.Position.Y + 34.0f * panelScale), userLine, cardBodySz, Colors.White, new Vector2(1.2f, 1.2f) * uiScale);

            string statLine = $"BEST: {user.HighScore:N0}   COINS: {user.TotalCoins:N0}   BANANAS: {user.TotalBananas:N0}   WINGS: {user.WingsCount}";
            DrawShadowedString(canvas, hvdMed, new Vector2(infoBox.Position.X + 10.0f * panelScale, infoBox.Position.Y + 48.0f * panelScale), statLine, cardBodySz, Colors.Gold, new Vector2(1.2f, 1.2f) * uiScale);
        }
        else
        {
            string statusLine = "STATUS: GUEST RIDER (LOCAL SAVE)";
            DrawShadowedString(canvas, hvdMed, new Vector2(infoBox.Position.X + 10.0f * panelScale, infoBox.Position.Y + 18.0f * panelScale), statusLine, cardHeaderSz, Colors.Orange, new Vector2(1.2f, 1.2f) * uiScale);

            string info1 = "Sign in to backup progress and rank on global leaderboards!";
            DrawShadowedString(canvas, hvdMed, new Vector2(infoBox.Position.X + 10.0f * panelScale, infoBox.Position.Y + 34.0f * panelScale), info1, cardBodySz, Colors.White, new Vector2(1.2f, 1.2f) * uiScale);

            string info2 = "Supports 1-click Google, Apple, and Email authentication.";
            DrawShadowedString(canvas, hvdMed, new Vector2(infoBox.Position.X + 10.0f * panelScale, infoBox.Position.Y + 48.0f * panelScale), info2, cardBodySz, new Color(0.9f, 0.9f, 0.9f), new Vector2(1.2f, 1.2f) * uiScale);
        }

        float btnW = 220.0f * panelScale;
        float btnH = 26.0f * panelScale;
        float btnX = panelX + (panelW - btnW) * 0.5f;
        int btnSz = Mathf.Max(12, Mathf.RoundToInt(10.5f * panelScale));

        if (isLoggedIn)
        {
            _accountLogoutBtnRect = new Rect2(btnX, panelY + 116.0f * panelScale, btnW, btnH);
            _accountGuestBtnRect = new Rect2(btnX, panelY + 152.0f * panelScale, btnW, btnH);
            _accountGoogleBtnRect = default;
            _accountAppleBtnRect = default;
            _accountEmailBtnRect = default;

            bool loHov = _accountLogoutBtnRect.HasPoint(_mousePos);
            DrawCartoonButton(canvas, _accountLogoutBtnRect, "LOGOUT / SWITCH ACCOUNT", loHov, hvdMed, btnSz, uiScale, loHov ? new Color(0.6f, 0.15f, 0.15f, 0.95f) : new Color(0.45f, 0.1f, 0.1f, 0.92f), loHov ? Colors.Red : new Color(0.9f, 0.3f, 0.3f), Colors.White);

            bool syncHov = _accountGuestBtnRect.HasPoint(_mousePos);
            DrawCartoonButton(canvas, _accountGuestBtnRect, "SYNC CLOUD SAVE NOW", syncHov, hvdMed, btnSz, uiScale, syncHov ? new Color(0.15f, 0.5f, 0.15f, 0.95f) : new Color(0.1f, 0.38f, 0.1f, 0.92f), syncHov ? Colors.LightGreen : Colors.Green, Colors.White);
        }
        else
        {
            _accountGoogleBtnRect = new Rect2(btnX, panelY + 108.0f * panelScale, btnW, btnH);
            _accountAppleBtnRect = new Rect2(btnX, panelY + 138.0f * panelScale, btnW, btnH);
            _accountEmailBtnRect = new Rect2(btnX, panelY + 168.0f * panelScale, btnW, btnH);
            _accountGuestBtnRect = new Rect2(btnX, panelY + 198.0f * panelScale, btnW, btnH);
            _accountLogoutBtnRect = default;

            bool gHov = _accountGoogleBtnRect.HasPoint(_mousePos);
            DrawCartoonButton(canvas, _accountGoogleBtnRect, "SIGN IN WITH GOOGLE", gHov, hvdMed, btnSz, uiScale, gHov ? new Color(0.2f, 0.35f, 0.75f, 0.95f) : new Color(0.15f, 0.25f, 0.60f, 0.92f), gHov ? Colors.SkyBlue : Colors.DodgerBlue, Colors.White);

            bool aHov = _accountAppleBtnRect.HasPoint(_mousePos);
            DrawCartoonButton(canvas, _accountAppleBtnRect, "SIGN IN WITH APPLE", aHov, hvdMed, btnSz, uiScale, aHov ? new Color(0.35f, 0.35f, 0.38f, 0.95f) : new Color(0.22f, 0.22f, 0.25f, 0.92f), aHov ? Colors.White : Colors.LightGray, Colors.White);

            bool eHov = _accountEmailBtnRect.HasPoint(_mousePos);
            DrawCartoonButton(canvas, _accountEmailBtnRect, "SIGN IN WITH EMAIL", eHov, hvdMed, btnSz, uiScale, eHov ? new Color(0.55f, 0.32f, 0.08f, 0.95f) : new Color(0.42f, 0.22f, 0.05f, 0.92f), eHov ? Colors.Yellow : Colors.Gold, Colors.White);

            bool guestHov = _accountGuestBtnRect.HasPoint(_mousePos);
            DrawCartoonButton(canvas, _accountGuestBtnRect, "CONTINUE AS GUEST", guestHov, hvdMed, btnSz, uiScale, guestHov ? new Color(0.3f, 0.3f, 0.3f, 0.95f) : new Color(0.2f, 0.2f, 0.2f, 0.90f), guestHov ? Colors.White : Colors.Gray, Colors.White);
        }

        if (_accountFeedbackTimer > 0.0f && !string.IsNullOrEmpty(_accountFeedbackText))
        {
            int fbSz = Mathf.Max(12, Mathf.RoundToInt(11.0f * panelScale));
            Vector2 fbDim = hvdMed.GetStringSize(_accountFeedbackText, HorizontalAlignment.Left, -1.0f, fbSz);
            DrawShadowedString(canvas, hvdMed, new Vector2(centerX - fbDim.X * 0.5f, panelY + panelH - 18.0f * panelScale), _accountFeedbackText, fbSz, _accountFeedbackColor, new Vector2(1.5f, 1.5f) * uiScale);
        }

        int hintSz = Mathf.Max(14, Mathf.RoundToInt(22.0f * uiScale));
        float footerY = Mathf.Min(safe.End.Y - 10.0f * uiScale, panelY + panelH + 34.0f * uiScale);
        string hint = "[ESC / B] Back   |   [1] Google   |   [2] Apple   |   [3] Email";
        Vector2 hSz = hvdBig.GetStringSize(hint, HorizontalAlignment.Left, -1.0f, hintSz);
        DrawShadowedString(canvas, hvdBig, new Vector2(centerX - hSz.X * 0.5f, footerY), hint, hintSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale, 0.70f);
    }
}
