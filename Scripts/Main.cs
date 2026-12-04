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
    private const float MouseHideDelay = 3.0f;
    private const int ControlsTabKeyboard = 0;
    private const int ControlsTabGamepad = 1;
    private const int ControlsGamepadOptionRows = 2;
    private const float StickNavInitialDelay = 0.36f;
    private const float StickNavRepeatDelay = 0.14f;


    private readonly DeterministicClock _clock = new DeterministicClock();
    private readonly Action<float> _fixedTickDelegate;
    private readonly Telemetry _telemetry = new Telemetry();
    private readonly MemoryAuditor _auditor = new MemoryAuditor();
    private readonly QualityProfile _quality = new QualityProfile();
    private readonly StateRollbackManager _rollback = new StateRollbackManager();
    private readonly DebugOverlay _debugOverlay = new DebugOverlay();
    private readonly SpatialGrid _spatialGrid = new SpatialGrid();
    private readonly List<LevelItem> _queryResults = new List<LevelItem>(32);
    private readonly InputBindingConfig _inputConfig = new InputBindingConfig();
    private readonly InputRouter _inputRouter = new InputRouter();
    private readonly IntroSequence _intro = new IntroSequence();
    private readonly GameSession _session = new GameSession();
    private readonly AccountManager _accountMgr = new AccountManager();
    private readonly LeaderboardManager _leaderboardMgr = new LeaderboardManager();

    private Rect2 _menuAccountBtnRect;
    private Rect2 _menuLeaderboardBtnRect;
    private Rect2 _leaderboardBackBtnRect;
    private Rect2 _leaderboardUpBtnRect;
    private Rect2 _leaderboardDownBtnRect;
    private Rect2 _leaderboardFilterBtnRect;
    private bool _leaderboardFriendsOnly;
    private int _leaderboardScrollOffset;
    private Rect2 _accountBackBtnRect;
    private Rect2 _accountEditNameBtnRect;
    private Rect2 _accountEmailBtnRect;
    private Rect2 _accountRegisterBtnRect;
    private Rect2 _accountGoogleBtnRect;
    private Rect2 _accountAppleBtnRect;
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
    private Rect2 _accountExportSyncBtnRect;
    private Rect2 _accountImportSyncBtnRect;

    private enum AccountModalMode { None, EditRiderName, EmailLogin, EmailRegister, GoogleLogin, AppleLogin, ImportSyncCode }
    private AccountModalMode _authModalMode = AccountModalMode.None;
    private int _authFocusedField = 0;
    private string _authFieldEmail = "";
    private string _authFieldPassword = "";
    private string _authFieldName = "";
    private string _authFieldSyncCode = "";
    private float _authCursorTimer = 0.0f;
    private Rect2 _authField0Rect;
    private Rect2 _authField1Rect;
    private Rect2 _authField2Rect;
    private Rect2 _authSubmitBtnRect;
    private Rect2 _authSwitchBtnRect;
    private Rect2 _authCancelBtnRect;
    private Rect2 _authAuxBtnRect;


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

    private float _bgXMountains = 0.0f;
    private float _bgXHills = 0.0f;
    private float _bgXTrees = 0.0f;
    private float _bgXGrass = 0.0f;

    private float _prevBgXMountains = 0.0f;
    private float _prevBgXHills = 0.0f;
    private float _prevBgXTrees = 0.0f;
    private float _prevBgXGrass = 0.0f;

    private float _frozenBgXMountains = 0.0f;
    private float _frozenBgXHills = 0.0f;
    private float _frozenBgXTrees = 0.0f;
    private float _frozenBgXGrass = 0.0f;

    private float _menuAnimTimer = 0.0f;
    private int _menuAnimFrame = 0;
    private float _uiClock = 0.0f;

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
    private Rect2 _settingsPauseBtnRect;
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
    private readonly Rect2[] _controlsGamepadRowRects = new Rect2[6];
    private readonly Rect2[] _controlsGamepadBtnRects = new Rect2[6];
    private int _controlsSelectedIndex = 0;
    private int _controlsGamepadSelectedIndex = 0;
    private int _controlsTabIndex = ControlsTabKeyboard;
    private int _rebindingActionIndex = -1;
    private Rect2 _controlsBackBtnRect;
    private Rect2 _controlsResetBtnRect;
    private Rect2 _controlsKeyboardTabRect;
    private Rect2 _controlsGamepadTabRect;
    private Rect2 _controlsProfileRect;
    private Rect2 _controlsDeadzoneRect;
    private bool _dispatchingSyntheticInput;
    private int _stickNavDirection;
    private float _stickNavRepeatTimer;
    private bool _gamepadTriggerHeld;
    private GamepadFamily _lastResolvedGamepadFamily = GamepadFamily.Generic;
    private string _lastGamepadName = "";
    private int _origSettingsSelectedIndex = 0;
    private GameState _graphicsReturnState = GameState.Menu;
    private GameState _settingsReturnState = GameState.Menu;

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

    private float _lastFrameDt = 0.016f;
    private readonly InputDeviceTracker _deviceTracker = new InputDeviceTracker();
    private string _activeInputDevice = "Keyboard / Mouse";

    private int _cachedScore = -1;
    private int _cachedScoreFontSz = -1;
    private string _cachedScoreStr = string.Empty;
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
    private int _cachedGoWallet = -1;
    private string _cachedGoWalletStr = "0";

    private int _cachedComboCount = -1;
    private float _cachedComboMultiplier = -1.0f;
    private int _cachedComboFontSz = -1;
    private string _cachedComboStr = "";
    private Vector2 _cachedComboSz;

    private string _cachedGoalDesc = "";
    private int _cachedGoalProgress = -1;
    private int _cachedGoalTarget = -1;
    private int _cachedGoalFontSz = -1;
    private string _cachedGoalStr = "";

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

    private float _currentWorldScale = 3.375f;
    private float _currentLogicalW = 568.89f;
    private float _currentLogicalH = 320.0f;
    private float _currentGroundY = BaseGroundY;
    private float _currentVpW = 1920.0f;
    private float _currentVpH = 1080.0f;
    private Rect2 _currentSafeRect = new Rect2(24.0f, 20.0f, 1872.0f, 1040.0f);

    private readonly string _saveFilePath = "user://save_data.json";

    public Main()
    {
        _fixedTickDelegate = FixedTick;
    }

    public override void _Ready()
    {
        GetTree().AutoAcceptQuit = false;
        Engine.PhysicsTicksPerSecond = 60;
        Engine.MaxPhysicsStepsPerFrame = 8;

        if (OS.IsDebugBuild())
        {
            ParserAuditor.RunAudit("res://assets", "user://parsers_report.txt");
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

        GameIdentity.ApplyWindowBranding();
        _intro.Initialize(_assetMgr, this);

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
            if (_state == GameState.Playing)
            {
                ResumeSessionAudio();
            }
        }
        else if (what == NotificationApplicationFocusOut || what == NotificationWMWindowFocusOut)
        {
            if (_state == GameState.Playing)
            {
                PauseSessionAudio();
            }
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

    private void PauseSessionAudio()
    {
        _assetMgr?.PauseAllAudio();
    }

    private void ResumeSessionAudio()
    {
        _assetMgr?.ResumeAllAudio();
    }

    private bool IsAnyJumpInputDown()
    {
        if (_state == GameState.Playing)
        {
            return _inputRouter.IsJumpDown;
        }

        return Input.IsKeyPressed(_inputConfig.PrimaryJumpKey);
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
        ResumeSessionAudio();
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
        ResumeSessionAudio();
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

    private void FreezeParallaxForPause()
    {
        _frozenBgXMountains = _bgXMountains;
        _frozenBgXHills = _bgXHills;
        _frozenBgXTrees = _bgXTrees;
        _frozenBgXGrass = _bgXGrass;
    }

    private void OpenSettings(GameState returnState = GameState.Menu)
    {
        _settingsReturnState = returnState;
        if (returnState == GameState.Paused)
        {
            FreezeParallaxForPause();
        }
        _state = GameState.Settings;
        _origSettingsSelectedIndex = 0;
        _captureState = KeyCaptureState.Idle;
        _captureFeedbackTimer = 0.0f;
        _inputRouter.Reset();
        _mouseInactiveTimer = 0.0f;
        SetMouseState(true);
    }

    private void ReturnFromSettings()
    {
        if (_settingsReturnState == GameState.Paused)
        {
            _state = GameState.Paused;
            _pauseMenuIndex = 0;
            _inputRouter.Reset();
            PauseSessionAudio();
        }
        else
        {
            StartMenu();
        }
    }

    private void ReturnToSettings()
    {
        OpenSettings(_settingsReturnState);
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
        _controlsSelectedIndex = 0;
        _controlsGamepadSelectedIndex = 0;
        _controlsTabIndex = _deviceTracker.CurrentDevice == InputDeviceType.Gamepad ? ControlsTabGamepad : ControlsTabKeyboard;
        _rebindingActionIndex = -1;
        _inputRouter.Reset();
        _mouseInactiveTimer = 0.0f;
        SetMouseState(true);
    }

    private int ControlsItemCount()
    {
        int rowCount = ControlsActions.Length;
        return rowCount + (_controlsTabIndex == ControlsTabGamepad ? ControlsGamepadOptionRows : 0) + 2;
    }

    private int ControlsSelection()
    {
        return _controlsTabIndex == ControlsTabGamepad ? _controlsGamepadSelectedIndex : _controlsSelectedIndex;
    }

    private void SetControlsSelection(int index)
    {
        if (_controlsTabIndex == ControlsTabGamepad)
        {
            _controlsGamepadSelectedIndex = index;
        }
        else
        {
            _controlsSelectedIndex = index;
        }
    }

    private void SwitchControlsTab(int delta)
    {
        const int tabCount = 2;
        _controlsTabIndex = ((_controlsTabIndex + delta) % tabCount + tabCount) % tabCount;
        _rebindingActionIndex = -1;
        _assetMgr.PlaySound("coin.wav");
    }

    private void ResetActiveControlsTab()
    {
        if (_controlsTabIndex == ControlsTabGamepad)
        {
            _inputConfig.ResetGamepadToDefaults();
        }
        else
        {
            _inputConfig.ResetKeyboardToDefaults();
        }

        _inputConfig.Save();
        _rebindingActionIndex = -1;
        _assetMgr.PlaySound("coins_spent.wav");
    }

    private void AdjustControlsOption(int delta)
    {
        if (_controlsTabIndex != ControlsTabGamepad)
        {
            return;
        }

        int rowCount = ControlsActions.Length;
        int selection = ControlsSelection();

        if (selection == rowCount)
        {
            _inputConfig.CycleGamepadProfile(delta);
        }
        else if (selection == rowCount + 1)
        {
            _inputConfig.AdjustGamepadDeadzone(delta);
        }
        else
        {
            return;
        }

        _inputConfig.Save();
        _assetMgr.PlaySound("coin.wav");
    }

    private void ActivateControlsSelection()
    {
        int rowCount = ControlsActions.Length;
        int selection = ControlsSelection();
        bool gamepadTab = _controlsTabIndex == ControlsTabGamepad;
        int resetIndex = rowCount + (gamepadTab ? ControlsGamepadOptionRows : 0);

        if (selection < rowCount)
        {
            _rebindingActionIndex = selection;
            _assetMgr.PlaySound("coin.wav");
        }
        else if (selection == resetIndex)
        {
            ResetActiveControlsTab();
        }
        else if (selection == resetIndex + 1)
        {
            ReturnToSettings();
        }
        else if (gamepadTab && selection == rowCount)
        {
            _inputConfig.CycleGamepadProfile(1);
            _inputConfig.Save();
            _assetMgr.PlaySound("coin.wav");
        }
        else if (gamepadTab && selection == rowCount + 1)
        {
            _inputConfig.AdjustGamepadDeadzone(1);
            _inputConfig.Save();
            _assetMgr.PlaySound("coin.wav");
        }
    }

    private void AssignGamepadBinding(JoyButton button)
    {
        if (button == JoyButton.Invalid || _rebindingActionIndex < 0 || _rebindingActionIndex >= ControlsActions.Length)
        {
            return;
        }

        RemapAction action = ControlsActions[_rebindingActionIndex];
        JoyButton previous = _inputConfig.GetButtonForAction(action);

        if (_inputConfig.TryGetActionForButton(button, out RemapAction owner) && owner != action)
        {
            _inputConfig.SetButtonForAction(owner, previous);
        }

        _inputConfig.SetButtonForAction(action, button);
        _inputConfig.Save();
        _rebindingActionIndex = -1;
        _assetMgr.PlaySound("coin.wav");
    }

    private void HandleControlsPointer(Vector2 point)
    {
        if (_rebindingActionIndex >= 0)
        {
            _rebindingActionIndex = -1;
            return;
        }

        if (_controlsBackBtnRect.HasPoint(point))
        {
            ReturnToSettings();
            return;
        }

        if (_controlsKeyboardTabRect.HasPoint(point))
        {
            _controlsTabIndex = ControlsTabKeyboard;
            _rebindingActionIndex = -1;
            _assetMgr.PlaySound("coin.wav");
            return;
        }

        if (_controlsGamepadTabRect.HasPoint(point))
        {
            _controlsTabIndex = ControlsTabGamepad;
            _rebindingActionIndex = -1;
            _assetMgr.PlaySound("coin.wav");
            return;
        }

        if (_controlsResetBtnRect.HasPoint(point))
        {
            ResetActiveControlsTab();
            return;
        }

        for (int i = 0; i < ControlsActions.Length; i++)
        {
            bool hit = _controlsTabIndex == ControlsTabGamepad
                ? _controlsGamepadBtnRects[i].HasPoint(point) || _controlsGamepadRowRects[i].HasPoint(point)
                : _controlsKeyBtnRects[i].HasPoint(point) || _controlsRowRects[i].HasPoint(point);

            if (hit)
            {
                SetControlsSelection(i);
                _rebindingActionIndex = i;
                _assetMgr.PlaySound("coin.wav");
                return;
            }
        }

        if (_controlsTabIndex != ControlsTabGamepad)
        {
            return;
        }

        int rowCount = ControlsActions.Length;
        if (_controlsProfileRect.HasPoint(point))
        {
            SetControlsSelection(rowCount);
            _inputConfig.CycleGamepadProfile(1);
            _inputConfig.Save();
            _assetMgr.PlaySound("coin.wav");
        }
        else if (_controlsDeadzoneRect.HasPoint(point))
        {
            SetControlsSelection(rowCount + 1);
            _inputConfig.AdjustGamepadDeadzone(1);
            _inputConfig.Save();
            _assetMgr.PlaySound("coin.wav");
        }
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
        _authModalMode = AccountModalMode.None;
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

    private void OpenAuthModal(AccountModalMode mode)
    {
        _authModalMode = mode;
        _authFocusedField = 0;
        _authFieldEmail = "";
        _authFieldPassword = "";
        _authFieldName = mode == AccountModalMode.EditRiderName ? (_accountMgr.CurrentUser?.DisplayName ?? "Rider") : "";
        _authFieldSyncCode = "";
        _authCursorTimer = 0.0f;
    }

    private void SubmitAuthModal()
    {
        string err;
        switch (_authModalMode)
        {
            case AccountModalMode.EditRiderName:
                if (string.IsNullOrEmpty(_authFieldName?.Trim()))
                {
                    SetAccountFeedback("Rider display name cannot be empty.", Colors.OrangeRed);
                    _assetMgr.PlaySound("splat8.wav");
                    return;
                }
                if (_accountMgr.UpdateDisplayName(_authFieldName, out err))
                {
                    SaveGameData();
                    _authModalMode = AccountModalMode.None;
                    SetAccountFeedback($"Rider name updated to {_accountMgr.CurrentUser.DisplayName}!", new Color(0.3f, 1.0f, 0.4f));
                    _assetMgr.PlaySound("coin.wav");
                }
                else
                {
                    SetAccountFeedback(err, Colors.OrangeRed);
                    _assetMgr.PlaySound("splat8.wav");
                }
                break;

            case AccountModalMode.EmailLogin:
                if (string.IsNullOrEmpty(_authFieldEmail) || string.IsNullOrEmpty(_authFieldPassword))
                {
                    SetAccountFeedback("Email and password required.", Colors.OrangeRed);
                    _assetMgr.PlaySound("splat8.wav");
                    return;
                }
                if (_accountMgr.Login(_authFieldEmail, _authFieldPassword, out err))
                {
                    _accountMgr.ApplyToSession(_session);
                    SaveGameData();
                    _authModalMode = AccountModalMode.None;
                    SetAccountFeedback($"Signed in as {_accountMgr.CurrentUser.DisplayName}! Cloud synced.", new Color(0.3f, 1.0f, 0.4f));
                    _assetMgr.PlaySound("coin.wav");
                }
                else
                {
                    SetAccountFeedback(err, Colors.OrangeRed);
                    _assetMgr.PlaySound("splat8.wav");
                }
                break;

            case AccountModalMode.EmailRegister:
                if (string.IsNullOrEmpty(_authFieldEmail) || string.IsNullOrEmpty(_authFieldPassword))
                {
                    SetAccountFeedback("Email and password required.", Colors.OrangeRed);
                    _assetMgr.PlaySound("splat8.wav");
                    return;
                }
                if (_accountMgr.Register(_authFieldEmail, _authFieldPassword, _authFieldName, out err))
                {
                    _accountMgr.ApplyToSession(_session);
                    SaveGameData();
                    _authModalMode = AccountModalMode.None;
                    SetAccountFeedback($"Account registered! Welcome, {_accountMgr.CurrentUser.DisplayName}!", new Color(0.3f, 1.0f, 0.4f));
                    _assetMgr.PlaySound("coin.wav");
                }
                else
                {
                    SetAccountFeedback(err, Colors.OrangeRed);
                    _assetMgr.PlaySound("splat8.wav");
                }
                break;

            case AccountModalMode.GoogleLogin:
                if (string.IsNullOrEmpty(_authFieldEmail))
                {
                    SetAccountFeedback("Google account email required.", Colors.OrangeRed);
                    _assetMgr.PlaySound("splat8.wav");
                    return;
                }
                if (_accountMgr.LoginWithOAuth(AuthProvider.Google, _authFieldEmail, _authFieldEmail.Split('@')[0], out err))
                {
                    _accountMgr.ApplyToSession(_session);
                    SaveGameData();
                    _authModalMode = AccountModalMode.None;
                    SetAccountFeedback($"Linked with Google! Welcome, {_accountMgr.CurrentUser.DisplayName}!", new Color(0.3f, 1.0f, 0.4f));
                    _assetMgr.PlaySound("coin.wav");
                }
                else
                {
                    SetAccountFeedback(err, Colors.OrangeRed);
                    _assetMgr.PlaySound("splat8.wav");
                }
                break;

            case AccountModalMode.AppleLogin:
                if (string.IsNullOrEmpty(_authFieldEmail))
                {
                    SetAccountFeedback("Apple ID email required.", Colors.OrangeRed);
                    _assetMgr.PlaySound("splat8.wav");
                    return;
                }
                if (_accountMgr.LoginWithOAuth(AuthProvider.Apple, _authFieldEmail, _authFieldEmail.Split('@')[0], out err))
                {
                    _accountMgr.ApplyToSession(_session);
                    SaveGameData();
                    _authModalMode = AccountModalMode.None;
                    SetAccountFeedback($"Linked with Apple ID! Welcome, {_accountMgr.CurrentUser.DisplayName}!", new Color(0.3f, 1.0f, 0.4f));
                    _assetMgr.PlaySound("coin.wav");
                }
                else
                {
                    SetAccountFeedback(err, Colors.OrangeRed);
                    _assetMgr.PlaySound("splat8.wav");
                }
                break;

            case AccountModalMode.ImportSyncCode:
                if (string.IsNullOrEmpty(_authFieldSyncCode))
                {
                    SetAccountFeedback("Sync code cannot be empty.", Colors.OrangeRed);
                    _assetMgr.PlaySound("splat8.wav");
                    return;
                }
                if (_accountMgr.ImportSyncCode(_authFieldSyncCode, out err))
                {
                    _accountMgr.ApplyToSession(_session);
                    SaveGameData();
                    _authModalMode = AccountModalMode.None;
                    SetAccountFeedback($"Save restored from cloud sync code! Welcome {_accountMgr.CurrentUser.DisplayName}", new Color(0.3f, 1.0f, 0.4f));
                    _assetMgr.PlaySound("coin.wav");
                }
                else
                {
                    SetAccountFeedback(err, Colors.OrangeRed);
                    _assetMgr.PlaySound("splat8.wav");
                }
                break;
        }
    }

    private void CopySyncCodeToClipboard()
    {
        string code = _accountMgr.ExportSyncCode();
        if (string.IsNullOrEmpty(code))
        {
            SetAccountFeedback("No active account to export sync code.", Colors.Orange);
            _assetMgr.PlaySound("splat8.wav");
            return;
        }

        DisplayServer.ClipboardSet(code);
        SetAccountFeedback("Cloud Sync Code copied to clipboard! Paste on another PC.", new Color(0.3f, 1.0f, 0.4f));
        _assetMgr.PlaySound("coin.wav");
    }

    private void AppendAuthText(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        switch (_authModalMode)
        {
            case AccountModalMode.EditRiderName:
                if (_authFieldName.Length < 20) _authFieldName += text;
                break;
            case AccountModalMode.EmailLogin:
                if (_authFocusedField == 0 && _authFieldEmail.Length < 64) _authFieldEmail += text;
                else if (_authFocusedField == 1 && _authFieldPassword.Length < 32) _authFieldPassword += text;
                break;
            case AccountModalMode.EmailRegister:
                if (_authFocusedField == 0 && _authFieldEmail.Length < 64) _authFieldEmail += text;
                else if (_authFocusedField == 1 && _authFieldPassword.Length < 32) _authFieldPassword += text;
                else if (_authFocusedField == 2 && _authFieldName.Length < 20) _authFieldName += text;
                break;
            case AccountModalMode.GoogleLogin:
            case AccountModalMode.AppleLogin:
                if (_authFocusedField == 0 && _authFieldEmail.Length < 64) _authFieldEmail += text;
                break;
            case AccountModalMode.ImportSyncCode:
                if (_authFieldSyncCode.Length < 1024) _authFieldSyncCode += text;
                break;
        }
    }

    private void BackspaceAuthText()
    {
        switch (_authModalMode)
        {
            case AccountModalMode.EditRiderName:
                if (_authFieldName.Length > 0) _authFieldName = _authFieldName[..^1];
                break;
            case AccountModalMode.EmailLogin:
                if (_authFocusedField == 0 && _authFieldEmail.Length > 0) _authFieldEmail = _authFieldEmail[..^1];
                else if (_authFocusedField == 1 && _authFieldPassword.Length > 0) _authFieldPassword = _authFieldPassword[..^1];
                break;
            case AccountModalMode.EmailRegister:
                if (_authFocusedField == 0 && _authFieldEmail.Length > 0) _authFieldEmail = _authFieldEmail[..^1];
                else if (_authFocusedField == 1 && _authFieldPassword.Length > 0) _authFieldPassword = _authFieldPassword[..^1];
                else if (_authFocusedField == 2 && _authFieldName.Length > 0) _authFieldName = _authFieldName[..^1];
                break;
            case AccountModalMode.GoogleLogin:
            case AccountModalMode.AppleLogin:
                if (_authFocusedField == 0 && _authFieldEmail.Length > 0) _authFieldEmail = _authFieldEmail[..^1];
                break;
            case AccountModalMode.ImportSyncCode:
                if (_authFieldSyncCode.Length > 0) _authFieldSyncCode = _authFieldSyncCode[..^1];
                break;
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
                OpenControls();
                break;
            case 4:
                OpenGraphicsSettings(GameState.Settings);
                break;
            case 5:
                ReturnFromSettings();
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

    private static bool IsIntroSkipEvent(InputEvent @event)
    {
        if (@event is InputEventKey keyEvent)
        {
            return keyEvent.Pressed && !keyEvent.Echo;
        }

        if (@event is InputEventMouseButton mouseButton)
        {
            return mouseButton.Pressed;
        }

        if (@event is InputEventScreenTouch touch)
        {
            return touch.Pressed;
        }

        if (@event is InputEventJoypadButton joypadButton)
        {
            return joypadButton.Pressed;
        }

        return false;
    }

    public override void _Input(InputEvent @event)
    {
        if (!_dispatchingSyntheticInput)
        {
            _deviceTracker.EvaluateHardwareEvent(@event);
            _activeInputDevice = _deviceTracker.CurrentDeviceName;
        }

        if (_state == GameState.Loading)
        {
            if (IsIntroSkipEvent(@event))
            {
                _intro.Skip();
            }
            return;
        }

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
            _activeInputDevice = _deviceTracker.CurrentDeviceName;
            _mousePos = GetLocalMousePosition();
            _isMouseDown = mouseBtn.Pressed;
            _mouseInactiveTimer = 0.0f;
            SetMouseState(true);
        }
        if (@event is InputEventKey keyEvent && keyEvent.Pressed && !keyEvent.Echo)
        {
            if (!_dispatchingSyntheticInput)
            {
                _activeInputDevice = _deviceTracker.CurrentDeviceName;
            }

            if (_state == GameState.Account && _authModalMode != AccountModalMode.None)
            {
                if (keyEvent.Keycode == Key.Escape)
                {
                    _authModalMode = AccountModalMode.None;
                    _assetMgr.PlaySound("splat8.wav");
                }
                else if (keyEvent.Keycode == Key.Enter || keyEvent.Keycode == Key.KpEnter)
                {
                    SubmitAuthModal();
                }
                else if (keyEvent.Keycode == Key.Tab || keyEvent.Keycode == Key.Down)
                {
                    int fieldCount = (_authModalMode == AccountModalMode.EmailRegister) ? 3 : ((_authModalMode == AccountModalMode.EmailLogin) ? 2 : 1);
                    _authFocusedField = (_authFocusedField + 1) % fieldCount;
                }
                else if (keyEvent.Keycode == Key.Up)
                {
                    int fieldCount = (_authModalMode == AccountModalMode.EmailRegister) ? 3 : ((_authModalMode == AccountModalMode.EmailLogin) ? 2 : 1);
                    _authFocusedField = (_authFocusedField + fieldCount - 1) % fieldCount;
                }
                else if (keyEvent.CtrlPressed && keyEvent.Keycode == Key.V)
                {
                    string clip = DisplayServer.ClipboardGet()?.Trim() ?? "";
                    AppendAuthText(clip);
                }
                else if (keyEvent.Keycode == Key.Backspace)
                {
                    BackspaceAuthText();
                }
                else if (keyEvent.Unicode > 0 && !char.IsControl((char)keyEvent.Unicode))
                {
                    AppendAuthText(((char)keyEvent.Unicode).ToString());
                }
                return;
            }

            if (_state == GameState.Playing)
            {
                _mouseInactiveTimer += 0.8f;
            }

            if (_state == GameState.Controls && _rebindingActionIndex >= 0)
            {
                if (_dispatchingSyntheticInput)
                {
                    return;
                }

                bool gamepadCapture = _controlsTabIndex == ControlsTabGamepad;

                if (keyEvent.Keycode == Key.Escape && (gamepadCapture || ControlsActions[_rebindingActionIndex] != RemapAction.Pause))
                {
                    _rebindingActionIndex = -1;
                    _assetMgr.PlaySound("splat8.wav");
                }
                else if (!gamepadCapture && keyEvent.Keycode != Key.None && !_inputConfig.IsStartKey(keyEvent.Keycode) && keyEvent.Keycode != Key.F1 && keyEvent.Keycode != Key.F2 && keyEvent.Keycode != Key.F3 && keyEvent.Keycode != Key.F11)
                {
                    _inputConfig.SetKeyForAction(ControlsActions[_rebindingActionIndex], keyEvent.Keycode);
                    _inputConfig.Save();
                    _rebindingActionIndex = -1;
                    _assetMgr.PlaySound("coin.wav");
                }
                return;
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
            else if (keyEvent.CtrlPressed && keyEvent.AltPressed && keyEvent.Keycode == Key.Key1)
            {
                SetWindowResolutionPreset(1280, 720);
            }
            else if (keyEvent.CtrlPressed && keyEvent.AltPressed && keyEvent.Keycode == Key.Key2)
            {
                SetWindowResolutionPreset(1920, 1080);
            }
            else if (keyEvent.CtrlPressed && keyEvent.AltPressed && keyEvent.Keycode == Key.Key3)
            {
                SetWindowResolutionPreset(2560, 1440);
            }
            else if (keyEvent.CtrlPressed && keyEvent.AltPressed && keyEvent.Keycode == Key.Key4)
            {
                SetWindowResolutionPreset(3840, 2160);
            }
            else if (_state == GameState.Playing && _inputConfig.IsStartKey(keyEvent.Keycode))
            {
                OpenSettings(GameState.Paused);
                PauseSessionAudio();
            }
            else if (_state == GameState.Playing && (keyEvent.Keycode == Key.Escape || _inputConfig.IsPauseKey(keyEvent.Keycode)))
            {
                _state = GameState.Paused;
                _pauseMenuIndex = 0;
                _inputRouter.Reset();
                PauseSessionAudio();
                FreezeParallaxForPause();
            }
            else if (_state == GameState.Paused && (keyEvent.Keycode == Key.Escape || _inputConfig.IsPauseKey(keyEvent.Keycode)))
            {
                _state = GameState.Playing;
                _inputRouter.Reset();
                ResumeSessionAudio();
            }
            else if (keyEvent.Keycode == Key.Escape)
            {
                if (_state == GameState.Store)
                {
                    StartMenu();
                }
                else if (_state == GameState.Settings)
                {
                    ReturnFromSettings();
                }
                else if (_state == GameState.GraphicsSettings)
                {
                    if (_graphicsReturnState == GameState.Settings)
                    {
                        ReturnToSettings();
                    }
                    else
                    {
                        StartMenu();
                    }
                }
                else if (_state == GameState.Help || _state == GameState.Credits || _state == GameState.Controls)
                {
                    ReturnToSettings();
                }
                else if (_state == GameState.GameOver)
                {
                    StartMenu();
                }
                else if (_state == GameState.Leaderboard)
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
                else if (_state == GameState.Menu)
                {
                    QuitApplication();
                }
            }
        else if (_state == GameState.Paused)
            {
                if (keyEvent.Keycode == Key.Up || keyEvent.Keycode == Key.W)
                {
                    _pauseMenuIndex = (_pauseMenuIndex + 3) % 4;
                }
                else if (keyEvent.Keycode == Key.Down || keyEvent.Keycode == Key.S)
                {
                    _pauseMenuIndex = (_pauseMenuIndex + 1) % 4;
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
                else if (keyEvent.Keycode == Key.Enter)
                {
                    StartGame();
                }
            }
            else if (_state == GameState.Settings)
            {
                if (keyEvent.Keycode == Key.Escape || keyEvent.Keycode == Key.B)
                {
                    ReturnFromSettings();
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
                else if (keyEvent.Keycode == Key.Left || keyEvent.Keycode == Key.A)
                {
                    _origSettingsSelectedIndex = (_origSettingsSelectedIndex + 5) % 6;
                }
                else if (keyEvent.Keycode == Key.Right || keyEvent.Keycode == Key.D)
                {
                    _origSettingsSelectedIndex = (_origSettingsSelectedIndex + 1) % 6;
                }
                else if (keyEvent.Keycode == Key.Up || keyEvent.Keycode == Key.W)
                {
                    _origSettingsSelectedIndex = (_origSettingsSelectedIndex + 5) % 6;
                }
                else if (keyEvent.Keycode == Key.Down || keyEvent.Keycode == Key.S)
                {
                    _origSettingsSelectedIndex = (_origSettingsSelectedIndex + 1) % 6;
                }
                else if (keyEvent.Keycode == Key.Enter)
                {
                    ExecuteOrigSettingsSelection();
                }
            }
            else if (_state == GameState.Controls)
            {
                int itemCount = ControlsItemCount();

                if (keyEvent.Keycode == Key.Q || keyEvent.Keycode == Key.Tab)
                {
                    SwitchControlsTab(-1);
                }
                else if (keyEvent.Keycode == Key.E)
                {
                    SwitchControlsTab(1);
                }
                else if (keyEvent.Keycode == Key.Up || keyEvent.Keycode == Key.W)
                {
                    SetControlsSelection((ControlsSelection() + itemCount - 1) % itemCount);
                }
                else if (keyEvent.Keycode == Key.Down || keyEvent.Keycode == Key.S)
                {
                    SetControlsSelection((ControlsSelection() + 1) % itemCount);
                }
                else if (keyEvent.Keycode == Key.Left || keyEvent.Keycode == Key.A)
                {
                    AdjustControlsOption(-1);
                }
                else if (keyEvent.Keycode == Key.Right || keyEvent.Keycode == Key.D)
                {
                    AdjustControlsOption(1);
                }
                else if (keyEvent.Keycode == Key.R)
                {
                    ResetActiveControlsTab();
                }
                else if (keyEvent.Keycode == Key.Enter)
                {
                    ActivateControlsSelection();
                }
            }
            else if (_state == GameState.GraphicsSettings)
            {
                if (keyEvent.Keycode == Key.Escape || keyEvent.Keycode == Key.M || keyEvent.Keycode == Key.B)
                {
                    if (_graphicsReturnState == GameState.Settings)
                    {
                        ReturnToSettings();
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
                else if (keyEvent.Keycode == Key.Right || keyEvent.Keycode == Key.D || keyEvent.Keycode == Key.Enter)
                {
                    AdjustSettingRow(_settingsSelectedIndex, 1);
                }
            }
            else if (_state == GameState.Help)
            {
                if (keyEvent.Keycode == Key.Escape || keyEvent.Keycode == Key.B || keyEvent.Keycode == Key.Enter)
                {
                    ReturnToSettings();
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
                if (keyEvent.Keycode == Key.Escape || keyEvent.Keycode == Key.B || keyEvent.Keycode == Key.Enter)
                {
                    ReturnToSettings();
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
                else if (keyEvent.Keycode == Key.Enter)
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
                if (keyEvent.Keycode == Key.R)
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
                else if (_accountMgr.IsLoggedIn)
                {
                    if (keyEvent.Keycode == Key.Key1 || keyEvent.Keycode == Key.N)
                    {
                        OpenAuthModal(AccountModalMode.EditRiderName);
                    }
                    else if (keyEvent.Keycode == Key.Key2 || keyEvent.Keycode == Key.S)
                    {
                        _accountMgr.SyncFromSession(_session);
                        SaveGameData();
                        SetAccountFeedback("Cloud save synchronized successfully!", new Color(0.3f, 1.0f, 0.4f));
                        _assetMgr.PlaySound("coin.wav");
                    }
                    else if (keyEvent.Keycode == Key.Key3 || keyEvent.Keycode == Key.C)
                    {
                        CopySyncCodeToClipboard();
                    }
                    else if (keyEvent.Keycode == Key.Key4 || keyEvent.Keycode == Key.O)
                    {
                        ExecuteLogout();
                    }
                }
                else
                {
                    if (keyEvent.Keycode == Key.Key1 || keyEvent.Keycode == Key.N)
                    {
                        OpenAuthModal(AccountModalMode.EditRiderName);
                    }
                    else if (keyEvent.Keycode == Key.Key2 || keyEvent.Keycode == Key.E)
                    {
                        OpenAuthModal(AccountModalMode.EmailLogin);
                    }
                    else if (keyEvent.Keycode == Key.Key3 || keyEvent.Keycode == Key.G)
                    {
                        OpenAuthModal(AccountModalMode.GoogleLogin);
                    }
                    else if (keyEvent.Keycode == Key.Key4 || keyEvent.Keycode == Key.P)
                    {
                        OpenAuthModal(AccountModalMode.AppleLogin);
                    }
                    else if (keyEvent.Keycode == Key.Key5 || keyEvent.Keycode == Key.I)
                    {
                        OpenAuthModal(AccountModalMode.ImportSyncCode);
                    }
                }
            }
        }
        else if (@event is InputEventJoypadButton joypadEvent)
        {
            HandleGamepadButton(joypadEvent.ButtonIndex, joypadEvent.Pressed);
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
                    }
                    else if (_state == GameState.Settings)
                    {
                        if (_origSettingsBackRect.HasPoint(m))
                        {
                            ReturnFromSettings();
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
                        HandleControlsPointer(m);
                    }
                    else if (_state == GameState.GraphicsSettings)
                    {
                        if (_settingsExitBtnRect.HasPoint(m))
                        {
                            if (_graphicsReturnState == GameState.Settings)
                            {
                                ReturnToSettings();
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
                            ReturnToSettings();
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
                            ReturnToSettings();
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
                            PauseSessionAudio();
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
                            ResumeSessionAudio();
                        }
                        else if (_restartPauseBtnRect.HasPoint(m))
                        {
                            StartGame();
                        }
                        else if (_settingsPauseBtnRect.HasPoint(m))
                        {
                            OpenSettings(GameState.Paused);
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
                        if (_authModalMode != AccountModalMode.None)
                        {
                            if (_authCancelBtnRect.HasPoint(m))
                            {
                                _authModalMode = AccountModalMode.None;
                                _assetMgr.PlaySound("splat8.wav");
                            }
                            else if (_authSubmitBtnRect.HasPoint(m))
                            {
                                SubmitAuthModal();
                            }
                            else if (_authSwitchBtnRect.HasPoint(m))
                            {
                                if (_authModalMode == AccountModalMode.EmailLogin)
                                {
                                    OpenAuthModal(AccountModalMode.EmailRegister);
                                }
                                else if (_authModalMode == AccountModalMode.EmailRegister)
                                {
                                    OpenAuthModal(AccountModalMode.EmailLogin);
                                }
                                _assetMgr.PlaySound("coin.wav");
                            }
                            else if (_authAuxBtnRect.HasPoint(m))
                            {
                                string clip = DisplayServer.ClipboardGet()?.Trim() ?? "";
                                AppendAuthText(clip);
                            }
                            else if (_authField0Rect.HasPoint(m))
                            {
                                _authFocusedField = 0;
                            }
                            else if (_authField1Rect.HasPoint(m))
                            {
                                _authFocusedField = 1;
                            }
                            else if (_authField2Rect.HasPoint(m))
                            {
                                _authFocusedField = 2;
                            }
                        }
                        else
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
                            else if (_accountMgr.IsLoggedIn)
                            {
                                if (_accountEditNameBtnRect.HasPoint(m))
                                {
                                    OpenAuthModal(AccountModalMode.EditRiderName);
                                }
                                else if (_accountGuestBtnRect.HasPoint(m))
                                {
                                    _accountMgr.SyncFromSession(_session);
                                    SaveGameData();
                                    SetAccountFeedback("Cloud save synchronized successfully!", new Color(0.3f, 1.0f, 0.4f));
                                    _assetMgr.PlaySound("coin.wav");
                                }
                                else if (_accountExportSyncBtnRect.HasPoint(m))
                                {
                                    CopySyncCodeToClipboard();
                                }
                                else if (_accountLogoutBtnRect.HasPoint(m))
                                {
                                    ExecuteLogout();
                                }
                            }
                            else
                            {
                                if (_accountEditNameBtnRect.HasPoint(m))
                                {
                                    OpenAuthModal(AccountModalMode.EditRiderName);
                                }
                                else if (_accountEmailBtnRect.HasPoint(m))
                                {
                                    OpenAuthModal(AccountModalMode.EmailLogin);
                                }
                                else if (_accountRegisterBtnRect.HasPoint(m))
                                {
                                    OpenAuthModal(AccountModalMode.EmailRegister);
                                }
                                else if (_accountImportSyncBtnRect.HasPoint(m))
                                {
                                    OpenAuthModal(AccountModalMode.ImportSyncCode);
                                }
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
                    PauseSessionAudio();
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
                        ReturnFromSettings();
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
                    HandleControlsPointer(tPos);
                }
                else if (_state == GameState.GraphicsSettings)
                {
                    if (_settingsExitBtnRect.HasPoint(tPos))
                    {
                        if (_graphicsReturnState == GameState.Settings)
                        {
                            ReturnToSettings();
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
                        ReturnToSettings();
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
                        ReturnToSettings();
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
                        ResumeSessionAudio();
                    }
                    else if (_restartPauseBtnRect.HasPoint(tPos))
                    {
                        StartGame();
                    }
                    else if (_settingsPauseBtnRect.HasPoint(tPos))
                    {
                        OpenSettings(GameState.Paused);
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
            ResumeSessionAudio();
        }
        else if (_pauseMenuIndex == 1)
        {
            StartGame();
        }
        else if (_pauseMenuIndex == 2)
        {
            OpenSettings(GameState.Paused);
        }
        else if (_pauseMenuIndex == 3)
        {
            StartMenu();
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

    private void HandleGamepadButton(JoyButton button, bool pressed)
    {
        if (button == JoyButton.Invalid)
        {
            return;
        }

        if (_state == GameState.Controls && _rebindingActionIndex >= 0)
        {
            if (_controlsTabIndex == ControlsTabGamepad && pressed)
            {
                if (button == JoyButton.Back)
                {
                    _rebindingActionIndex = -1;
                    _assetMgr.PlaySound("splat8.wav");
                }
                else
                {
                    AssignGamepadBinding(button);
                }
            }

            return;
        }

        bool gameplay = _state == GameState.Playing;

        if (gameplay && _inputConfig.TryGetActionForButton(button, out RemapAction action))
        {
            Key actionKey = _inputConfig.GetKeyForAction(action);
            DispatchSyntheticKey(actionKey, pressed);
            return;
        }

        Key uiKey = ResolveGamepadSystemKey(button);
        if (uiKey == Key.None && _inputConfig.TryGetActionForButton(button, out RemapAction command))
        {
            uiKey = command switch
            {
                RemapAction.Store => _inputConfig.StoreKey,
                RemapAction.Settings => _inputConfig.SettingsKey,
                RemapAction.Pause => _inputConfig.PauseKey,
                _ => Key.None
            };
        }

        DispatchSyntheticKey(uiKey, pressed);
    }

    private Key ResolveGamepadSystemKey(JoyButton button)
    {
        bool menuLike = _state == GameState.Menu || _state == GameState.Loading;

        if (_state == GameState.GameOver)
        {
            if (button == JoyButton.A)
            {
                return Key.R;
            }

            if (button == JoyButton.Y)
            {
                return Key.M;
            }
        }

        if (_state == GameState.Leaderboard && button == JoyButton.RightShoulder)
        {
            return Key.F;
        }

        if (_state == GameState.Help && button == JoyButton.Y)
        {
            return Key.T;
        }

        return button switch
        {
            JoyButton.DpadUp => Key.Up,
            JoyButton.DpadDown => Key.Down,
            JoyButton.DpadLeft => Key.Left,
            JoyButton.DpadRight => Key.Right,
            JoyButton.A => Key.Enter,
            JoyButton.B => menuLike ? Key.None : Key.Escape,
            JoyButton.Start => menuLike ? _inputConfig.SettingsKey : Key.Escape,
            JoyButton.Back => Key.Escape,
            JoyButton.RightShoulder => Key.Tab,
            _ => Key.None
        };
    }

    private void DispatchSyntheticKey(Key key, bool pressed)
    {
        if (key == Key.None || _dispatchingSyntheticInput)
        {
            return;
        }

        InputEventKey synthetic = new InputEventKey
        {
            Keycode = key,
            PhysicalKeycode = key,
            Pressed = pressed,
            Echo = false
        };

        _dispatchingSyntheticInput = true;
        try
        {
            _Input(synthetic);
        }
        finally
        {
            _dispatchingSyntheticInput = false;
        }
    }

    private void PollGamepadStickNavigation(float delta)
    {
        if (_state == GameState.Playing || _state == GameState.Loading)
        {
            _stickNavDirection = 0;
            return;
        }

        if (_state == GameState.Controls && _rebindingActionIndex >= 0)
        {
            _stickNavDirection = 0;
            return;
        }

        float deadzone = _inputConfig.GamepadDeadzone;
        int direction = 0;
        int sourceDevice = 0;

        for (int device = 0; device < InputBindingConfig.MaxGamepadProbe && direction == 0; device++)
        {
            float x = Input.GetJoyAxis(device, JoyAxis.LeftX);
            float y = Input.GetJoyAxis(device, JoyAxis.LeftY);

            if (Mathf.Abs(x) <= deadzone && Mathf.Abs(y) <= deadzone)
            {
                continue;
            }

            sourceDevice = device;
            if (Mathf.Abs(x) >= Mathf.Abs(y))
            {
                direction = x > 0.0f ? 4 : 3;
            }
            else
            {
                direction = y > 0.0f ? 2 : 1;
            }
        }

        if (direction == 0)
        {
            _stickNavDirection = 0;
            _stickNavRepeatTimer = 0.0f;
            return;
        }

        if (direction != _stickNavDirection)
        {
            _stickNavDirection = direction;
            _stickNavRepeatTimer = StickNavInitialDelay;
            FireStickNavigation(direction, sourceDevice);
            return;
        }

        _stickNavRepeatTimer -= delta;
        if (_stickNavRepeatTimer <= 0.0f)
        {
            _stickNavRepeatTimer = StickNavRepeatDelay;
            FireStickNavigation(direction, sourceDevice);
        }
    }

    private void FireStickNavigation(int direction, int sourceDevice)
    {
        if (_deviceTracker.SetGamepad(sourceDevice))
        {
            _activeInputDevice = _deviceTracker.CurrentDeviceName;
        }

        Key key = direction switch
        {
            1 => Key.Up,
            2 => Key.Down,
            3 => Key.Left,
            _ => Key.Right
        };

        DispatchSyntheticKey(key, true);
        DispatchSyntheticKey(key, false);
    }

    private void PollGamepadTriggers()
    {
        if (_state != GameState.GameOver)
        {
            _gamepadTriggerHeld = false;
            return;
        }

        float threshold = Mathf.Max(0.5f, _inputConfig.GamepadDeadzone);
        bool held = false;
        int sourceDevice = 0;
        for (int device = 0; device < InputBindingConfig.MaxGamepadProbe; device++)
        {
            if (Input.GetJoyAxis(device, JoyAxis.TriggerRight) > threshold)
            {
                held = true;
                sourceDevice = device;
                break;
            }
        }

        if (held && !_gamepadTriggerHeld)
        {
            if (_deviceTracker.SetGamepad(sourceDevice))
            {
                _activeInputDevice = _deviceTracker.CurrentDeviceName;
            }

            HandleGameOverWingsAction();
        }

        _gamepadTriggerHeld = held;
    }

    private void SyncGamepadPresentation()
    {
        _deviceTracker.RefreshConnectedGamepad();

        GamepadFamily family = _deviceTracker.ResolveGamepadFamily(_inputConfig);
        string name = _deviceTracker.GamepadName ?? string.Empty;

        if (family == _lastResolvedGamepadFamily && string.Equals(name, _lastGamepadName, StringComparison.Ordinal))
        {
            return;
        }

        _lastResolvedGamepadFamily = family;
        _lastGamepadName = name;
        GlyphDictionary.ActiveGamepadFamily = family;
        GlyphDictionary.ClearCache();
    }

    public override void _Process(double delta)
    {
        float dt = Mathf.Min(0.05f, (float)delta);
        _lastFrameDt = dt;
        _uiClock += dt;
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
        SyncGamepadPresentation();
        PollGamepadStickNavigation(dt);
        PollGamepadTriggers();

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

        if (_authModalMode != AccountModalMode.None)
        {
            _authCursorTimer = (_authCursorTimer + dt * 2.0f) % 2.0f;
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
        else if (_deviceTracker.CurrentDevice == InputDeviceType.Gamepad)
        {
            _mouseInactiveTimer = 0.0f;
            SetMouseState(false);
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
            _intro.Update(dt);
            if (_intro.IsFinished)
            {
                StartMenu();
            }
        }
        else if (!IsGameSceneBackground() && (_state == GameState.Menu || _state == GameState.Store || _state == GameState.Settings || _state == GameState.GraphicsSettings || _state == GameState.Help || _state == GameState.Credits || _state == GameState.Controls))
        {
            bool fromPause = (_state == GameState.Settings || _state == GameState.GraphicsSettings || _state == GameState.Controls) && (_settingsReturnState == GameState.Paused || _graphicsReturnState == GameState.Paused);
            if (!fromPause)
            {
                _prevBgXMountains = _bgXMountains;
                _prevBgXHills = _bgXHills;
                _prevBgXTrees = _bgXTrees;
                _prevBgXGrass = _bgXGrass;
                UpdateParallax(dt, 150.0f);
            }
            _menuAnimTimer += dt;
            if (_menuAnimTimer >= 0.08f)
            {
                _menuAnimTimer = 0.0f;
                _menuAnimFrame = (_menuAnimFrame + 1) % 7;
            }
        }
        else if (_state == GameState.Playing)
        {
            _clock.Step(dt, _fixedTickDelegate);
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

    private void DrawParallax(CanvasItem canvas, float viewW, float viewH, float alpha,
        float? frozenMountains = null, float? frozenHills = null, float? frozenTrees = null, float? frozenGrass = null)
    {
        float groundY = _currentGroundY;
        float skyTopY = groundY - BaseGroundY;

        canvas.DrawRect(new Rect2(0.0f, 0.0f, viewW, groundY + 4.0f), new Color(119.0f / 255.0f, 166.0f / 255.0f, 184.0f / 255.0f));
        canvas.DrawRect(new Rect2(0.0f, groundY, viewW, Mathf.Max(0.0f, viewH - groundY)), new Color(51.0f / 255.0f, 82.0f / 255.0f, 31.0f / 255.0f));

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
            float bgM = frozenMountains.HasValue ? frozenMountains.Value : LerpWrapped(_prevBgXMountains, _bgXMountains, alpha, 480.0f);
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

            float bgH = frozenHills.HasValue ? frozenHills.Value : LerpWrapped(_prevBgXHills, _bgXHills, alpha, 480.0f);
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

            float bgT = frozenTrees.HasValue ? frozenTrees.Value : LerpWrapped(_prevBgXTrees, _bgXTrees, alpha, 480.0f);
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

        float bgG;
        if (IsGameSceneBackground())
        {
            bgG = (Mathf.Lerp(_levelMgr.PrevWorldX, _levelMgr.CurrentWorldX, alpha) % 480.0f + 480.0f) % 480.0f;
        }
        else if (frozenGrass.HasValue)
        {
            bgG = frozenGrass.Value;
        }
        else
        {
            bgG = LerpWrapped(_prevBgXGrass, _bgXGrass, alpha, 480.0f);
        }
        SpriteFrameData terrain = _assetMgr.GetFrame("grass_terrain.png", "map_images.kss");
        if (terrain?.Texture != null)
        {
            float gx = -bgG;
            float gy = groundY - 16.0f;
            Vector2 gSz = terrain.DrawSize;
            while (gx < viewW)
            {
                canvas.DrawTextureRect(terrain.Texture, new Rect2(new Vector2(gx, gy), new Vector2(gSz.X + 1.0f, gSz.Y)), false);
                gx += gSz.X;
            }
        }
    }

    private void DrawForegroundGrass(CanvasItem canvas, float viewW, float alpha, float? frozenGrass = null)
    {
        float groundY = _currentGroundY;
        float bgG;
        if (IsGameSceneBackground())
        {
            bgG = (Mathf.Lerp(_levelMgr.PrevWorldX, _levelMgr.CurrentWorldX, alpha) % 480.0f + 480.0f) % 480.0f;
        }
        else if (frozenGrass.HasValue)
        {
            bgG = frozenGrass.Value;
        }
        else
        {
            bgG = LerpWrapped(_prevBgXGrass, _bgXGrass, alpha, 480.0f);
        }

        SpriteFrameData fgGrass = _assetMgr.GetFrame("grass_texture.png", "map_images.kss");
        if (fgGrass?.Texture != null)
        {
            float gx = -bgG;
            float gy = groundY - 16.0f;
            Vector2 fgSz = fgGrass.DrawSize;

            while (gx < viewW)
            {
                canvas.DrawTextureRect(fgGrass.Texture, new Rect2(new Vector2(gx, gy), new Vector2(fgSz.X + 1.0f, fgSz.Y)), false);
                gx += fgSz.X;
            }

            float bottomEdge = gy + fgSz.Y;
            if (bottomEdge < _currentLogicalH + 4.0f)
            {
                canvas.DrawRect(new Rect2(0.0f, bottomEdge - 1.0f, viewW, Mathf.Max(0.0f, _currentLogicalH + 8.0f - bottomEdge)), new Color(51.0f / 255.0f, 82.0f / 255.0f, 31.0f / 255.0f), true);
            }
        }
    }

    private bool IsGameSceneBackground()
    {
        if (_state == GameState.Playing || _state == GameState.GameOver || _state == GameState.Paused)
        {
            return true;
        }
        return (_state == GameState.Settings || _state == GameState.GraphicsSettings)
            && (_settingsReturnState == GameState.Paused || _graphicsReturnState == GameState.Paused);
    }

    private void DrawWorldLayer(CanvasItem canvas)
    {
        if (_state == GameState.Loading)
        {
            return;
        }

        float alpha = _state == GameState.Playing ? _clock.SubFrameInterpolation : 1.0f;

        bool settingsFromPause = (_state == GameState.Settings || _state == GameState.GraphicsSettings || _state == GameState.Controls) && (_settingsReturnState == GameState.Paused || _graphicsReturnState == GameState.Paused);
        if (settingsFromPause)
        {
            DrawParallax(canvas, _currentLogicalW, _currentLogicalH, 1.0f, _frozenBgXMountains, _frozenBgXHills, _frozenBgXTrees, _frozenBgXGrass);
        }
        else
        {
            DrawParallax(canvas, _currentLogicalW, _currentLogicalH, alpha);
        }

        if (!settingsFromPause && (_state == GameState.Menu || _state == GameState.Store || _state == GameState.Settings || _state == GameState.GraphicsSettings || _state == GameState.Help || _state == GameState.Credits || _state == GameState.Controls))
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

            DrawForegroundGrass(canvas, _currentLogicalW, 1.0f, settingsFromPause ? _frozenBgXGrass : null);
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
        _deviceTracker.PollActiveDevices();
        _activeInputDevice = _deviceTracker.CurrentDeviceName;

        float vpW = _currentVpW;
        float vpH = _currentVpH;
        float uiScale = Mathf.Min(vpW / 1920.0f, vpH / 1080.0f);
        Rect2 safe = _currentSafeRect;

        if (_state == GameState.Menu)
        {
            float cx = vpW * 0.5f;
            float actionBtnW = 148.0f * uiScale;
            float actionBtnH = 150.0f * uiScale;
            float playW = 340.0f * uiScale;
            float playH = 190.0f * uiScale;
            float rowGap = 32.0f * uiScale;
            float totalRowW = actionBtnW * 2.0f + rowGap * 2.0f + playW;
            float rowStartX = cx - totalRowW * 0.5f;
            float playY = safe.Position.Y + 200.0f * uiScale;
            float actionBtnY = playY + (playH - actionBtnH) * 0.5f;

            _settingsBtnRect = new Rect2(rowStartX, actionBtnY, actionBtnW, actionBtnH);
            _playBtnRect = new Rect2(_settingsBtnRect.End.X + rowGap, playY, playW, playH);
            _storeBtnRect = new Rect2(_playBtnRect.End.X + rowGap, actionBtnY, actionBtnW, actionBtnH);
            _menuAccountBtnRect = default;
            _menuLeaderboardBtnRect = default;

            bool settingsHov = _settingsBtnRect.HasPoint(_mousePos);
            Rect2 drawSettingsRect = settingsHov
                ? new Rect2(_settingsBtnRect.Position - new Vector2(5.0f, 5.0f) * uiScale, _settingsBtnRect.Size + new Vector2(10.0f, 10.0f) * uiScale)
                : _settingsBtnRect;
            Texture2D settingsSpr = _assetMgr.GetTexture("options_btn.png", "menus/ui_sprite_sheet.kss");
            if (settingsSpr != null)
            {
                canvas.DrawTextureRect(settingsSpr, drawSettingsRect, false, settingsHov ? new Color(1.1f, 1.1f, 1.1f) : Colors.White);
            }

            bool playHov = _playBtnRect.HasPoint(_mousePos);
            Rect2 drawPlayRect = playHov
                ? new Rect2(_playBtnRect.Position - new Vector2(8.0f, 4.0f) * uiScale, _playBtnRect.Size + new Vector2(16.0f, 8.0f) * uiScale)
                : _playBtnRect;
            Texture2D playSpr = _assetMgr.GetTexture("play_btn.png", "menus/ui_sprite_sheet.kss");
            if (playSpr != null)
            {
                canvas.DrawTextureRect(playSpr, drawPlayRect, false, playHov ? new Color(1.08f, 1.08f, 1.08f) : Colors.White);
            }

            bool storeHov = _storeBtnRect.HasPoint(_mousePos);
            Rect2 drawStoreRect = storeHov
                ? new Rect2(_storeBtnRect.Position - new Vector2(5.0f, 5.0f) * uiScale, _storeBtnRect.Size + new Vector2(10.0f, 10.0f) * uiScale)
                : _storeBtnRect;
            Texture2D storeSpr = _assetMgr.GetTexture("store_btn.png", "menus/ui_sprite_sheet.kss");
            if (storeSpr != null)
            {
                canvas.DrawTextureRect(storeSpr, drawStoreRect, false, storeHov ? new Color(1.1f, 1.1f, 1.1f) : Colors.White);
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

            if (_state == GameState.Playing)
            {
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
            }
            else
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

            _gameOverLeaderboardBtnRect = default;
            _gameOverAccountBtnRect = default;
        }
    }

    private void DrawHudTextLayer(CanvasItem canvas)
    {
        _deviceTracker.PollActiveDevices();
        _activeInputDevice = _deviceTracker.CurrentDeviceName;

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
            string skipHint = GlyphDictionary.GetIntroPrompt(_deviceTracker.CurrentDevice, _inputConfig);
            _intro.Draw(canvas, vpW, vpH, uiScale, skipHint);
        }
        else if (_state == GameState.Menu)
        {
            float cx = vpW * 0.5f;
            int titleSz = Mathf.Max(24, Mathf.RoundToInt(88.0f * uiScale));
            string title = GlyphDictionary.GetTitle("MAIN_TITLE");
            Vector2 t1Sz = hvdBig.GetStringSize(title, HorizontalAlignment.Left, -1.0f, titleSz);
            float titleY = safe.Position.Y + 84.0f * uiScale;
            canvas.DrawString(hvdBig, new Vector2(cx - t1Sz.X * 0.5f + 3.0f * uiScale, titleY + 3.0f * uiScale), title, HorizontalAlignment.Left, -1.0f, titleSz, new Color(0.0f, 0.0f, 0.0f, 0.55f));
            canvas.DrawString(hvdBig, new Vector2(cx - t1Sz.X * 0.5f, titleY), title, HorizontalAlignment.Left, -1.0f, titleSz, Colors.White);

            int subSz = Mathf.Max(16, Mathf.RoundToInt(40.0f * uiScale));
            string sub = GlyphDictionary.GetTitle("MAIN_SUBTITLE");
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
                    _cachedHighScoreStr = $"{GlyphDictionary.GetStatLabel("BEST")}{_cachedHighScore}";
                    _cachedHighScoreSz = hvdMed.GetStringSize(_cachedHighScoreStr, HorizontalAlignment.Left, -1.0f, hsFontSz);
                }
                canvas.DrawString(hvdMed, new Vector2(safe.End.X - _cachedHighScoreSz.X, safe.Position.Y + 38.0f * uiScale), _cachedHighScoreStr, HorizontalAlignment.Left, -1.0f, hsFontSz, Colors.White);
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
            string settingsTitle = GlyphDictionary.GetTitle("SETTINGS");
            Vector2 optSz = hvdBig.GetStringSize(settingsTitle, HorizontalAlignment.Left, -1.0f, storeLblSz);
            DrawShadowedString(canvas, hvdBig, new Vector2(_settingsBtnRect.Position.X + (_settingsBtnRect.Size.X - optSz.X) * 0.5f, _settingsBtnRect.End.Y + 30.0f * uiScale), settingsTitle, storeLblSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale, 0.65f);

            string storeTitle = GlyphDictionary.GetTitle("STORE");
            Vector2 stSz = hvdBig.GetStringSize(storeTitle, HorizontalAlignment.Left, -1.0f, storeLblSz);
            DrawShadowedString(canvas, hvdBig, new Vector2(_storeBtnRect.Position.X + (_storeBtnRect.Size.X - stSz.X) * 0.5f, _storeBtnRect.End.Y + 30.0f * uiScale), storeTitle, storeLblSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale, 0.65f);

            int cleanHintSz = Mathf.Max(14, Mathf.RoundToInt(24.0f * uiScale));
            string cleanHint = GlyphDictionary.GetMenuPrompt(_deviceTracker.CurrentDevice, _inputConfig);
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
            if (_state == GameState.Paused)
            {
                DrawPausedText(canvas, vpW, vpH, uiScale, hvdBig, hvdBig);
            }
            else
            {
                DrawHudText(canvas, safe, uiScale, hvdBig, hvdSmall);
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
            _cachedScoreStr = $"{GlyphDictionary.GetStatLabel("SCORE_UPPER")}{_cachedScore}";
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
            if (_combo.ComboCount != _cachedComboCount || _combo.Multiplier != _cachedComboMultiplier || comboFontSz != _cachedComboFontSz)
            {
                _cachedComboCount = _combo.ComboCount;
                _cachedComboMultiplier = _combo.Multiplier;
                _cachedComboFontSz = comboFontSz;
                _cachedComboStr = $"COMBO {ComboTracker.GetTierName(ComboTracker.GetTierIndex(_cachedComboCount))} {_cachedComboMultiplier:0.0}x";
                _cachedComboSz = hvdSmall.GetStringSize(_cachedComboStr, HorizontalAlignment.Left, -1.0f, comboFontSz);
            }

            float maxComboW = safe.Size.X * 0.6f;
            int fitComboFontSz = _cachedComboSz.X > maxComboW && _cachedComboSz.X > 1.0f
                ? Mathf.Max(16, Mathf.FloorToInt(comboFontSz * (maxComboW / _cachedComboSz.X)))
                : comboFontSz;
            Vector2 cSz = fitComboFontSz == comboFontSz
                ? _cachedComboSz
                : hvdSmall.GetStringSize(_cachedComboStr, HorizontalAlignment.Left, -1.0f, fitComboFontSz);
            float comboX = safe.Position.X + (safe.Size.X - cSz.X) * 0.5f;
            canvas.DrawString(hvdSmall, new Vector2(comboX + 2.0f, comboY + 2.0f), _cachedComboStr, HorizontalAlignment.Left, -1.0f, fitComboFontSz, new Color(0.0f, 0.0f, 0.0f, 0.5f));
            canvas.DrawString(hvdSmall, new Vector2(comboX, comboY), _cachedComboStr, HorizontalAlignment.Left, -1.0f, fitComboFontSz, Colors.Gold);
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
            string boostLabel = GlyphDictionary.GetTitle("BOOST");
            Vector2 bSz = hvdSmall.GetStringSize(boostLabel, HorizontalAlignment.Left, -1.0f, boostFontSz);
            canvas.DrawString(hvdSmall, new Vector2(safe.Position.X + (safe.Size.X - bSz.X) * 0.5f, barY + barH + 28.0f * uiScale), boostLabel, HorizontalAlignment.Left, -1.0f, boostFontSz, Colors.White);
        }

        if (_missions.ActiveMissions.Count > 0)
        {
            Mission activeMission = _missions.ActiveMissions[0];
            int mFontSz = Mathf.Max(12, Mathf.RoundToInt(22.0f * uiScale));
            if (activeMission.CurrentProgress != _cachedGoalProgress
                || activeMission.TargetValue != _cachedGoalTarget
                || mFontSz != _cachedGoalFontSz
                || !string.Equals(activeMission.Description, _cachedGoalDesc, StringComparison.Ordinal))
            {
                _cachedGoalDesc = activeMission.Description;
                _cachedGoalProgress = activeMission.CurrentProgress;
                _cachedGoalTarget = activeMission.TargetValue;
                _cachedGoalFontSz = mFontSz;
                _cachedGoalStr = $"GOAL: {_cachedGoalDesc} ({_cachedGoalProgress}/{_cachedGoalTarget})";
            }

            float maxGoalW = safe.Size.X * 0.5f - 24.0f * uiScale;
            int fitGoalFontSz = FitFontSize(hvdSmall, _cachedGoalStr, mFontSz, maxGoalW, 12);
            canvas.DrawString(hvdSmall, new Vector2(safe.Position.X + 24.0f * uiScale, safe.End.Y - 24.0f * uiScale), _cachedGoalStr, HorizontalAlignment.Left, -1.0f, fitGoalFontSz, new Color(1.0f, 1.0f, 1.0f, 0.75f));
        }
    }

    private void DrawPausedText(CanvasItem canvas, float vpW, float vpH, float uiScale, Font hvdBig, Font hvdMed)
    {
        float cx = vpW * 0.5f;
        float cy = vpH * 0.5f;

        int titleSz = Mathf.Max(24, Mathf.RoundToInt(88.0f * uiScale));
        string pTitle = GlyphDictionary.GetTitle("PAUSED");
        Vector2 pSz = hvdBig.GetStringSize(pTitle, HorizontalAlignment.Left, -1.0f, titleSz);
        canvas.DrawString(hvdBig, new Vector2(cx - pSz.X * 0.5f, cy - 170.0f * uiScale), pTitle, HorizontalAlignment.Left, -1.0f, titleSz, Colors.Gold);

        float btnW = 380.0f * uiScale;
        float btnH = 84.0f * uiScale;
        float gap = 28.0f * uiScale;
        float startY = cy - 90.0f * uiScale;

        _resumeBtnRect = new Rect2(cx - btnW * 0.5f, startY, btnW, btnH);
        _restartPauseBtnRect = new Rect2(cx - btnW * 0.5f, startY + btnH + gap, btnW, btnH);
        _settingsPauseBtnRect = new Rect2(cx - btnW * 0.5f, startY + (btnH + gap) * 2.0f, btnW, btnH);
        _quitPauseBtnRect = new Rect2(cx - btnW * 0.5f, startY + (btnH + gap) * 3.0f, btnW, btnH);

        bool resumeHov = _resumeBtnRect.HasPoint(_mousePos) || _pauseMenuIndex == 0;
        bool restartHov = _restartPauseBtnRect.HasPoint(_mousePos) || _pauseMenuIndex == 1;
        bool settingsHov = _settingsPauseBtnRect.HasPoint(_mousePos) || _pauseMenuIndex == 2;
        bool quitHov = _quitPauseBtnRect.HasPoint(_mousePos) || _pauseMenuIndex == 3;

        int btnFontSz = Mathf.Max(18, Mathf.RoundToInt(42.0f * uiScale));
        string resumeLbl = "RESUME";
        string restartLbl = "RESTART";
        string settingsLbl = "SETTINGS";
        string quitLbl = "MAIN MENU";
        Rect2 pauseSelRect = _pauseMenuIndex switch
        {
            0 => _resumeBtnRect,
            1 => _restartPauseBtnRect,
            2 => _settingsPauseBtnRect,
            _ => _quitPauseBtnRect,
        };

        DrawPauseButton(canvas, _resumeBtnRect, resumeLbl, resumeHov, hvdMed, btnFontSz, uiScale);
        DrawPauseButton(canvas, _restartPauseBtnRect, restartLbl, restartHov, hvdMed, btnFontSz, uiScale);
        DrawPauseButton(canvas, _settingsPauseBtnRect, settingsLbl, settingsHov, hvdMed, btnFontSz, uiScale);
        DrawPauseButton(canvas, _quitPauseBtnRect, quitLbl, quitHov, hvdMed, btnFontSz, uiScale);

        DrawPauseSelectionAccent(canvas, pauseSelRect, uiScale);

        string pHint = GlyphDictionary.GetPausedPrompt(_deviceTracker.CurrentDevice, _inputConfig);
        int pHintSz = Mathf.Max(12, Mathf.RoundToInt(20.0f * uiScale));
        Vector2 phSz = hvdMed.GetStringSize(pHint, HorizontalAlignment.Left, -1.0f, pHintSz);
        DrawShadowedString(canvas, hvdMed, new Vector2(cx - phSz.X * 0.5f, _currentSafeRect.End.Y - 18.0f * uiScale), pHint, pHintSz, Colors.White, new Vector2(1.5f, 1.5f) * uiScale, 0.75f);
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

    private static void DrawRoundedRect(CanvasItem canvas, Rect2 rect, float radius, Color color)
    {
        if (rect.Size.X <= 0.0f || rect.Size.Y <= 0.0f)
        {
            return;
        }

        float r = Mathf.Clamp(radius, 0.0f, Mathf.Min(rect.Size.X, rect.Size.Y) * 0.5f);
        if (r <= 0.5f)
        {
            canvas.DrawRect(rect, color, true);
            return;
        }

        float x = rect.Position.X;
        float y = rect.Position.Y;
        float w = rect.Size.X;
        float h = rect.Size.Y;

        canvas.DrawRect(new Rect2(x + r, y, w - 2.0f * r, h), color, true);
        canvas.DrawRect(new Rect2(x, y + r, r, h - 2.0f * r), color, true);
        canvas.DrawRect(new Rect2(x + w - r, y + r, r, h - 2.0f * r), color, true);

        DrawCornerFan(canvas, new Vector2(x + r, y + r), r, Mathf.Pi, Mathf.Pi * 1.5f, color);
        DrawCornerFan(canvas, new Vector2(x + w - r, y + r), r, Mathf.Pi * 1.5f, Mathf.Pi * 2.0f, color);
        DrawCornerFan(canvas, new Vector2(x + w - r, y + h - r), r, 0.0f, Mathf.Pi * 0.5f, color);
        DrawCornerFan(canvas, new Vector2(x + r, y + h - r), r, Mathf.Pi * 0.5f, Mathf.Pi, color);
    }

    private static void DrawCornerFan(CanvasItem canvas, Vector2 center, float radius, float startAngle, float endAngle, Color color)
    {
        const int segments = 6;
        Vector2[] pts = new Vector2[segments + 2];
        pts[0] = center;
        for (int i = 0; i <= segments; i++)
        {
            float a = startAngle + (endAngle - startAngle) * (i / (float)segments);
            pts[i + 1] = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
        }

        Color[] cols = new Color[pts.Length];
        for (int i = 0; i < cols.Length; i++)
        {
            cols[i] = color;
        }

        canvas.DrawPolygon(pts, cols);
    }

    private static void DrawRoundedRectOutline(CanvasItem canvas, Rect2 rect, float radius, Color color, float width)
    {
        float r = Mathf.Clamp(radius, 0.0f, Mathf.Min(rect.Size.X, rect.Size.Y) * 0.5f);
        float x = rect.Position.X;
        float y = rect.Position.Y;
        float w = rect.Size.X;
        float h = rect.Size.Y;

        canvas.DrawLine(new Vector2(x + r, y), new Vector2(x + w - r, y), color, width, true);
        canvas.DrawLine(new Vector2(x + r, y + h), new Vector2(x + w - r, y + h), color, width, true);
        canvas.DrawLine(new Vector2(x, y + r), new Vector2(x, y + h - r), color, width, true);
        canvas.DrawLine(new Vector2(x + w, y + r), new Vector2(x + w, y + h - r), color, width, true);

        DrawArcStroke(canvas, new Vector2(x + r, y + r), r, Mathf.Pi, Mathf.Pi * 1.5f, color, width);
        DrawArcStroke(canvas, new Vector2(x + w - r, y + r), r, Mathf.Pi * 1.5f, Mathf.Pi * 2.0f, color, width);
        DrawArcStroke(canvas, new Vector2(x + w - r, y + h - r), r, 0.0f, Mathf.Pi * 0.5f, color, width);
        DrawArcStroke(canvas, new Vector2(x + r, y + h - r), r, Mathf.Pi * 0.5f, Mathf.Pi, color, width);
    }

    private static void DrawArcStroke(CanvasItem canvas, Vector2 center, float radius, float startAngle, float endAngle, Color color, float width)
    {
        canvas.DrawArc(center, radius, startAngle, endAngle, 6, color, width, true);
    }

    private void DrawSelectorRing(CanvasItem canvas, Rect2 rect, float uiScale)
    {
        float radius = Mathf.Min(rect.Size.X, rect.Size.Y) * 0.32f;
        DrawRoundedRectOutline(canvas, rect, radius, new Color(0.18f, 0.09f, 0.02f, 0.9f), 3.4f * uiScale);
        DrawRoundedRectOutline(canvas, rect, radius, Colors.Yellow, 2.0f * uiScale);
    }

    private void DrawSelectorCircle(CanvasItem canvas, Rect2 rect, float uiScale)
    {
        Vector2 center = rect.Position + rect.Size * 0.5f;
        float r = Mathf.Min(rect.Size.X, rect.Size.Y) * 0.5f + 2.0f * uiScale;
        canvas.DrawArc(center, r, 0.0f, Mathf.Pi * 2.0f, 12, new Color(0.18f, 0.09f, 0.02f, 0.9f), 3.4f * uiScale, true);
        canvas.DrawArc(center, r, 0.0f, Mathf.Pi * 2.0f, 12, Colors.Yellow, 2.0f * uiScale, true);
    }

    private void DrawPauseSelectionAccent(CanvasItem canvas, Rect2 rect, float uiScale)
    {
        float barW = 4.0f * uiScale;
        float inset = 6.0f * uiScale;
        float pulse = 0.5f + 0.5f * Mathf.Sin(_uiClock * 4.5f);
        Color accent = new Color(1.0f, 0.88f, 0.25f, 0.7f + pulse * 0.25f);
        Color glow = new Color(1.0f, 0.95f, 0.55f, 0.25f + pulse * 0.15f);

        Rect2 bar = new Rect2(rect.Position.X - barW - 2.0f * uiScale, rect.Position.Y + inset, barW, rect.Size.Y - inset * 2.0f);
        canvas.DrawRect(bar, accent, true);

        Rect2 glowRect = new Rect2(bar.Position.X - 3.0f * uiScale, bar.Position.Y - 3.0f * uiScale, bar.Size.X + 6.0f * uiScale, bar.Size.Y + 6.0f * uiScale);
        canvas.DrawRect(glowRect, glow, true);
    }

    private void DrawCartoonButton(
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
        float radius = Mathf.Min(rect.Size.Y * 0.32f, 10.0f * uiScale);

        float dropOff = 3.0f * uiScale;
        Rect2 dropRect = new Rect2(rect.Position + new Vector2(0.0f, dropOff), rect.Size);
        DrawRoundedRect(canvas, dropRect, radius, new Color(0.0f, 0.0f, 0.0f, 0.38f));

        if (highlighted)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(_uiClock * 5.5f);
            float glow = (2.0f + pulse * 2.2f) * uiScale;
            Rect2 glowRect = new Rect2(rect.Position - new Vector2(glow, glow), rect.Size + new Vector2(glow * 2.0f, glow * 2.0f));
            DrawRoundedRect(canvas, glowRect, radius + glow, new Color(1.0f, 0.86f, 0.30f, 0.12f + pulse * 0.10f));
        }

        Color topFill = new Color(fillColor.R * 1.14f, fillColor.G * 1.14f, fillColor.B * 1.14f, fillColor.A);
        Color botFill = new Color(fillColor.R * 0.80f, fillColor.G * 0.80f, fillColor.B * 0.80f, fillColor.A);
        DrawRoundedRect(canvas, rect, radius, botFill);
        Rect2 topHalf = new Rect2(rect.Position, new Vector2(rect.Size.X, rect.Size.Y * 0.52f));
        DrawRoundedRect(canvas, topHalf, radius, topFill);

        Rect2 glossRect = new Rect2(rect.Position.X + 3.0f * uiScale, rect.Position.Y + 2.5f * uiScale, Mathf.Max(0.0f, rect.Size.X - 6.0f * uiScale), rect.Size.Y * 0.30f);
        DrawRoundedRect(canvas, glossRect, radius * 0.7f, new Color(1.0f, 0.96f, 0.74f, highlighted ? 0.24f : 0.15f));

        DrawRoundedRectOutline(canvas, rect, radius, new Color(0.18f, 0.09f, 0.02f, 0.95f), (highlighted ? 4.6f : 3.6f) * uiScale);
        DrawRoundedRectOutline(canvas, rect, radius, borderColor, (highlighted ? 2.6f : 1.8f) * uiScale);

        int fitSz = FitFontSize(font, label, baseFontSize, rect.Size.X - 24.0f * uiScale, 12);
        Vector2 sz = font.GetStringSize(label, HorizontalAlignment.Left, -1.0f, fitSz);
        Vector2 textPos = new Vector2(rect.Position.X + (rect.Size.X - sz.X) * 0.5f, rect.Position.Y + (rect.Size.Y + sz.Y * 0.56f) * 0.5f);
        DrawShadowedString(canvas, font, textPos, label, fitSz, textColor, new Vector2(1.6f, 1.6f) * uiScale, 0.70f);
    }

    private void DrawPauseButton(CanvasItem canvas, Rect2 rect, string label, bool highlighted, Font font, int fontSize, float uiScale)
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

        canvas.DrawRect(new Rect2(boardX + 16.0f * boardScale, boardY + 34.0f * boardScale, 222.0f * boardScale, 26.0f * boardScale), new Color(93.0f / 255.0f, 37.0f / 255.0f, 0.0f), true);
        string scoreLbl = GlyphDictionary.GetStatLabel("SCORE");
        string scoreVal = _cachedGoScoreStr;
        Vector2 lblSz = hvdMed.GetStringSize(scoreLbl, HorizontalAlignment.Left, -1.0f, scoreFontSz);
        Vector2 valSz = hvdMed.GetStringSize(scoreVal, HorizontalAlignment.Left, -1.0f, scoreFontSz);
        float totalScoreW = lblSz.X + valSz.X;
        float scoreStartX = boardX + (126.0f * boardScale) - (totalScoreW * 0.5f);
        float scoreTextY = boardY + 53.0f * boardScale;

        DrawShadowedString(canvas, hvdMed, new Vector2(scoreStartX, scoreTextY), scoreLbl, scoreFontSz, new Color(1.0f, 0.85f, 0.2f), new Vector2(1.8f, 1.8f) * uiScale, 0.70f);
        DrawShadowedString(canvas, hvdMed, new Vector2(scoreStartX + lblSz.X, scoreTextY), scoreVal, scoreFontSz, Colors.White, new Vector2(1.8f, 1.8f) * uiScale, 0.70f);
        canvas.DrawString(hvdMed, new Vector2(boardX + 135.0f * boardScale, boardY + 91.0f * boardScale), _session.RankText, HorizontalAlignment.Left, -1.0f, statFontSz, Colors.White);
        canvas.DrawString(hvdMed, new Vector2(boardX + 135.0f * boardScale, boardY + 133.0f * boardScale), _cachedGoCoinsStr, HorizontalAlignment.Left, -1.0f, statFontSz, Colors.White);
        canvas.DrawString(hvdMed, new Vector2(boardX + 135.0f * boardScale, boardY + 175.0f * boardScale), _cachedGoStreakStr, HorizontalAlignment.Left, -1.0f, statFontSz, Colors.White);
        canvas.DrawString(hvdMed, new Vector2(boardX + 312.0f * boardScale, boardY + 168.0f * boardScale), _cachedGoWingsStr, HorizontalAlignment.Left, -1.0f, statFontSz, Colors.White);

        int walletStatSz = Mathf.Max(14, Mathf.RoundToInt(30.0f * uiScale));
        canvas.DrawString(hvdMed, new Vector2(safe.Position.X + 56.0f * uiScale, safe.Position.Y + 38.0f * uiScale), _cachedGoWalletStr, HorizontalAlignment.Left, -1.0f, walletStatSz, Colors.White);

        string goHint = GlyphDictionary.GetGameOverPrompt(_deviceTracker.CurrentDevice, _inputConfig, _session.WingsCount, _session.TotalCoins, _session.HighScore);
        int footerFontSz = Mathf.Max(12, Mathf.RoundToInt(18.0f * uiScale));
        float footerY = Mathf.Min(safe.End.Y - 10.0f * uiScale, boardY + 322.0f * boardScale);
        int fittedFooterSz = FitFontSize(hvdMed, goHint, footerFontSz, vpW - safe.Position.X * 2.0f, 10);
        Vector2 goHintSz = hvdMed.GetStringSize(goHint, HorizontalAlignment.Left, -1.0f, fittedFooterSz);
        DrawShadowedString(canvas, hvdMed, new Vector2(cx - goHintSz.X * 0.5f, footerY), goHint, fittedFooterSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale, 0.75f);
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

        int footerFontSz = Mathf.Max(12, Mathf.RoundToInt(18.0f * uiScale));
        float footerY = safe.End.Y - 10.0f * uiScale;
        string storeHint = GlyphDictionary.GetStorePrompt(_deviceTracker.CurrentDevice, _inputConfig);
        int fittedFooterSz = FitFontSize(hvdMed, storeHint, footerFontSz, vpW - safe.Position.X * 2.0f, 10);
        Vector2 shSz = hvdMed.GetStringSize(storeHint, HorizontalAlignment.Left, -1.0f, fittedFooterSz);
        DrawShadowedString(canvas, hvdMed, new Vector2(centerX - shSz.X * 0.5f, footerY), storeHint, fittedFooterSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale, 0.75f);
    }

    private void ComputeOriginalSettingsLayout(float vpW, float vpH, float uiScale, Rect2 safe, out float panelScale, out float panelX, out float panelY, out float panelW, out float panelH)
    {
        panelScale = Mathf.Min(vpW / 1920.0f, vpH / 1080.0f) * 3.5f;
        panelW = 324.0f * panelScale;
        panelH = 262.0f * panelScale;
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

        float btnW = 232.0f * panelScale;
        float btnH = 30.0f * panelScale;
        _origSettingsLeaderboardRect = default;
        _origSettingsControlsRect = new Rect2(centerX - btnW * 0.5f, panelY + 124.0f * panelScale, btnW, btnH);
        _origSettingsGraphicsRect = new Rect2(centerX - btnW * 0.5f, panelY + 162.0f * panelScale, btnW, btnH);

        float backSz = 36.0f * panelScale;
        _origSettingsBackRect = new Rect2(panelX + 14.0f * panelScale, panelY + panelH - backSz - 12.0f * panelScale, backSz, backSz);
        bool backKeySelected = _origSettingsSelectedIndex == 5;
        bool backActive = _origSettingsBackRect.HasPoint(_mousePos) || backKeySelected;
        Texture2D backSpr = _assetMgr.GetTexture("back_btn.png", "menus/ui_sprite_sheet.kss");
        if (backSpr != null)
        {
            Rect2 r = backActive ? new Rect2(_origSettingsBackRect.Position - new Vector2(2.0f, 2.0f) * uiScale, _origSettingsBackRect.Size + new Vector2(4.0f, 4.0f) * uiScale) : _origSettingsBackRect;
            canvas.DrawTextureRect(backSpr, r, false, backActive ? new Color(1.12f, 1.12f, 1.12f) : Colors.White);
        }
        if (backKeySelected)
        {
            DrawSelectorCircle(canvas, _origSettingsBackRect, uiScale);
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

        int btnFontSz = Mathf.Max(12, Mathf.RoundToInt(10.5f * panelScale));

        bool ctrlActive = _origSettingsControlsRect.HasPoint(_mousePos) || _origSettingsSelectedIndex == 3;
        Color ctrlFill = ctrlActive ? new Color(0.52f, 0.28f, 0.06f, 0.96f) : new Color(0.40f, 0.21f, 0.05f, 0.94f);
        Color ctrlBorder = ctrlActive ? Colors.Yellow : Colors.Gold;
        Color ctrlTextCol = ctrlActive ? new Color(1.15f, 1.15f, 0.88f) : Colors.White;
        DrawCartoonButton(canvas, _origSettingsControlsRect, "CONTROLS & INPUT MAPPING", ctrlActive, hvdBig, btnFontSz, uiScale, ctrlFill, ctrlBorder, ctrlTextCol);

        bool gfxActive = _origSettingsGraphicsRect.HasPoint(_mousePos) || _origSettingsSelectedIndex == 4;
        Color gfxFill = gfxActive ? new Color(0.52f, 0.28f, 0.06f, 0.96f) : new Color(0.40f, 0.21f, 0.05f, 0.94f);
        Color gfxBorder = gfxActive ? Colors.Yellow : Colors.Gold;
        Color gfxTextCol = gfxActive ? new Color(1.15f, 1.15f, 0.88f) : Colors.White;
        DrawCartoonButton(canvas, _origSettingsGraphicsRect, "GRAPHICS & HARDWARE", gfxActive, hvdBig, btnFontSz, uiScale, gfxFill, gfxBorder, gfxTextCol);

        int baseHintSz = Mathf.Max(14, Mathf.RoundToInt(22.0f * uiScale));
        string hint = GlyphDictionary.GetSettingsPrompt(_deviceTracker.CurrentDevice, _inputConfig);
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

        float backSz = 28.0f * panelScale;
        _controlsBackBtnRect = new Rect2(panelX + 10.0f * panelScale, panelY + 8.0f * panelScale, backSz, backSz);
        int backRowCount = ControlsActions.Length;
        int backResetIndex = backRowCount + (_controlsTabIndex == ControlsTabGamepad ? ControlsGamepadOptionRows : 0);
        bool backSelected = _rebindingActionIndex == -1 && ControlsSelection() == backResetIndex + 1;
        bool backActive = _controlsBackBtnRect.HasPoint(_mousePos) || backSelected;
        Texture2D backSpr = _assetMgr.GetTexture("back_btn.png", "menus/ui_sprite_sheet.kss");
        if (backSpr != null)
        {
            Rect2 r = backActive ? new Rect2(_controlsBackBtnRect.Position - new Vector2(2.0f, 2.0f) * uiScale, _controlsBackBtnRect.Size + new Vector2(4.0f, 4.0f) * uiScale) : _controlsBackBtnRect;
            canvas.DrawTextureRect(backSpr, r, false, backActive ? new Color(1.12f, 1.12f, 1.12f) : Colors.White);
        }
        if (backSelected)
        {
            DrawSelectorCircle(canvas, _controlsBackBtnRect, uiScale);
        }
    }

    private void DrawControlsText(CanvasItem canvas, float vpW, float vpH, float uiScale, Rect2 safe, Font hvdBig, Font hvdSmall, Font tektonFont)
    {
        ComputeOriginalSettingsLayout(vpW, vpH, uiScale, safe, out float panelScale, out float panelX, out float panelY, out float panelW, out float panelH);
        float centerX = panelX + panelW * 0.5f;

        bool gamepadTab = _controlsTabIndex == ControlsTabGamepad;
        GamepadFamily family = _deviceTracker.ResolveGamepadFamily(_inputConfig);
        int selection = ControlsSelection();

        int titleSz = Mathf.Max(15, Mathf.RoundToInt(13.5f * panelScale));
        string title = "CONTROLS & INPUT MAPPING";
        Vector2 tSz = hvdBig.GetStringSize(title, HorizontalAlignment.Left, -1.0f, titleSz);
        DrawShadowedString(canvas, hvdBig, new Vector2(centerX - tSz.X * 0.5f, panelY + 34.0f * panelScale), title, titleSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale);

        float rowX = panelX + 16.0f * panelScale;
        float rowW = panelW - 32.0f * panelScale;

        float tabY = panelY + 54.0f * panelScale;
        float tabH = 20.0f * panelScale;
        float tabW = 84.0f * panelScale;
        float tabGap = 8.0f * panelScale;
        _controlsKeyboardTabRect = new Rect2(rowX, tabY, tabW, tabH);
        _controlsGamepadTabRect = new Rect2(rowX + tabW + tabGap, tabY, tabW, tabH);

        float resetW = 74.0f * panelScale;
        _controlsResetBtnRect = new Rect2(rowX + rowW - resetW, tabY, resetW, tabH);

        int tabFontSz = Mathf.Max(10, Mathf.RoundToInt(9.0f * panelScale));
        DrawControlsTabButton(canvas, _controlsKeyboardTabRect, "KEYBOARD", !gamepadTab, hvdBig, tabFontSz, uiScale);
        DrawControlsTabButton(canvas, _controlsGamepadTabRect, "GAMEPAD", gamepadTab, hvdBig, tabFontSz, uiScale);

        int resetSelIndex = ControlsActions.Length + (gamepadTab ? ControlsGamepadOptionRows : 0);
        bool resetSelected = _rebindingActionIndex == -1 && selection == resetSelIndex;
        bool resetHover = _controlsResetBtnRect.HasPoint(_mousePos) || resetSelected;
        DrawCartoonButton(canvas, _controlsResetBtnRect, "RESET", resetHover, hvdBig, tabFontSz, uiScale,
            resetHover ? new Color(0.50f, 0.22f, 0.06f, 0.96f) : new Color(0.38f, 0.18f, 0.05f, 0.94f),
            resetSelected ? Colors.Yellow : (resetHover ? Colors.Yellow : Colors.Gold), Colors.White);

        float rowStartY = panelY + 80.0f * panelScale;
        float rowStep = 20.0f * panelScale;
        float rowH = 18.0f * panelScale;
        float keyBtnW = 112.0f * panelScale;
        float keyBtnH = 17.0f * panelScale;
        float keyBtnX = rowX + rowW - keyBtnW;

        int labelFontSz = Mathf.Max(11, Mathf.RoundToInt(9.5f * panelScale));
        int btnFontSz = Mathf.Max(9, Mathf.RoundToInt(8.5f * panelScale));

        for (int i = 0; i < ControlsActions.Length; i++)
        {
            float ry = rowStartY + i * rowStep;
            Rect2 rowRect = new Rect2(rowX, ry, rowW, rowH);
            Rect2 btnRect = new Rect2(keyBtnX, ry + (rowH - keyBtnH) * 0.5f, keyBtnW, keyBtnH);
            if (gamepadTab)
            {
                _controlsGamepadRowRects[i] = rowRect;
                _controlsGamepadBtnRects[i] = btnRect;
            }
            else
            {
                _controlsRowRects[i] = rowRect;
                _controlsKeyBtnRects[i] = btnRect;
            }

            bool isRebinding = _rebindingActionIndex == i;
            bool isHovered = rowRect.HasPoint(_mousePos);
            bool isSelected = _rebindingActionIndex == -1 && selection == i;
            bool highlight = isRebinding || isHovered || isSelected;

            if (highlight)
            {
                Color highlightFill = isRebinding
                    ? new Color(0.70f, 0.30f, 0.05f, 0.40f)
                    : new Color(0.55f, 0.30f, 0.06f, 0.28f);
                float rr = 6.0f * uiScale;
                DrawRoundedRect(canvas, rowRect, rr, highlightFill);
                DrawRoundedRectOutline(canvas, rowRect, rr, isRebinding ? Colors.Yellow : Colors.Gold, 1.4f * uiScale);
            }

            string actionName = _inputConfig.GetActionName(ControlsActions[i]);
            Color labelCol = isRebinding ? Colors.Yellow : (highlight ? Colors.White : Colors.Gold);
            float labelY = ry + (rowH + 6.0f * panelScale) * 0.5f;
            DrawShadowedString(canvas, hvdSmall, new Vector2(rowX + 8.0f * panelScale, labelY), actionName, labelFontSz, labelCol, new Vector2(1.5f, 1.5f) * uiScale, 0.6f);

            string keyText = gamepadTab
                ? GlyphDictionary.GetGamepadBindingLabel(ControlsActions[i], _inputConfig, isRebinding)
                : GlyphDictionary.GetKeyboardBindingLabel(ControlsActions[i], _inputConfig, isRebinding);
            Color btnFill = isRebinding
                ? new Color(0.68f, 0.24f, 0.05f, 0.98f)
                : (highlight ? new Color(0.52f, 0.28f, 0.06f, 0.96f) : new Color(0.38f, 0.20f, 0.05f, 0.92f));
            Color btnBorder = isRebinding ? Colors.Yellow : (highlight ? Colors.Yellow : Colors.Gold);
            Color btnTextCol = isRebinding ? Colors.Yellow : (highlight ? new Color(1.15f, 1.15f, 0.88f) : Colors.White);

            DrawCartoonButton(canvas, btnRect, keyText, highlight, hvdBig, btnFontSz, uiScale, btnFill, btnBorder, btnTextCol);
        }

        _controlsProfileRect = default;
        _controlsDeadzoneRect = default;
        if (gamepadTab)
        {
            int rowCount = ControlsActions.Length;
            bool optionsSelectable = _rebindingActionIndex == -1;
            DrawControlsOptionRow(canvas, rowX, rowStartY + rowCount * rowStep, rowW, rowH, panelScale, uiScale,
                hvdSmall, hvdBig, "GAMEPAD PROFILE", GetGamepadProfileValue(family),
                optionsSelectable && selection == rowCount, labelFontSz, btnFontSz, out _controlsProfileRect);
            DrawControlsOptionRow(canvas, rowX, rowStartY + (rowCount + 1) * rowStep, rowW, rowH, panelScale, uiScale,
                hvdSmall, hvdBig, "STICK DEADZONE", _inputConfig.GetGamepadDeadzoneLabel(),
                optionsSelectable && selection == rowCount + 1, labelFontSz, btnFontSz, out _controlsDeadzoneRect);
        }

        string padLine = string.IsNullOrEmpty(_deviceTracker.GamepadName)
            ? "NO GAMEPAD DETECTED"
            : $"CONNECTED: {_deviceTracker.GamepadName}";
        int padFontSz = Mathf.Max(9, Mathf.RoundToInt(8.5f * panelScale));
        Vector2 padSz = hvdSmall.GetStringSize(padLine, HorizontalAlignment.Left, -1.0f, padFontSz);
        DrawShadowedString(canvas, hvdSmall, new Vector2(centerX - padSz.X * 0.5f, panelY + panelH - 16.0f * panelScale), padLine, padFontSz, new Color(1.0f, 1.0f, 1.0f, 0.72f), new Vector2(1.4f, 1.4f) * uiScale, 0.6f);

        string hint = GlyphDictionary.GetControlsPrompt(_deviceTracker.CurrentDevice, _inputConfig, _rebindingActionIndex >= 0, _controlsTabIndex);
        int hintSz = Mathf.Max(13, Mathf.RoundToInt(20.0f * uiScale));
        Vector2 hintVec = hvdBig.GetStringSize(hint, HorizontalAlignment.Left, -1.0f, hintSz);
        float footerY = Mathf.Min(safe.End.Y - 12.0f * uiScale, panelY + panelH + 34.0f * uiScale);
        DrawShadowedString(canvas, hvdBig, new Vector2(centerX - hintVec.X * 0.5f, footerY), hint, hintSz, _rebindingActionIndex >= 0 ? Colors.Yellow : Colors.White, new Vector2(2.0f, 2.0f) * uiScale, 0.72f);
    }

    private void DrawControlsTabButton(CanvasItem canvas, Rect2 rect, string label, bool active, Font font, int fontSize, float uiScale)
    {
        bool hovered = rect.HasPoint(_mousePos);
        Color fill = active
            ? new Color(0.62f, 0.32f, 0.07f, 0.98f)
            : (hovered ? new Color(0.48f, 0.25f, 0.06f, 0.96f) : new Color(0.34f, 0.18f, 0.05f, 0.92f));
        Color border = active ? Colors.Yellow : Colors.Gold;
        Color textCol = active ? new Color(1.15f, 1.15f, 0.86f) : Colors.White;
        DrawCartoonButton(canvas, rect, label, active || hovered, font, fontSize, uiScale, fill, border, textCol);
        if (active)
        {
            float underlineY = rect.End.Y + 2.0f * uiScale;
            float inset = rect.Size.X * 0.14f;
            canvas.DrawLine(new Vector2(rect.Position.X + inset, underlineY), new Vector2(rect.End.X - inset, underlineY), Colors.Yellow, 2.4f * uiScale, true);
        }
    }

    private string GetGamepadProfileValue(GamepadFamily resolvedFamily)
    {
        if (_inputConfig.GamepadProfile != GamepadFamily.Auto)
        {
            return GamepadProfiles.GetFamilyLabel(_inputConfig.GamepadProfile);
        }

        return $"AUTO ({GamepadProfiles.GetFamilyLabel(resolvedFamily)})";
    }

    private void DrawControlsOptionRow(
        CanvasItem canvas,
        float rowX,
        float ry,
        float rowW,
        float rowH,
        float panelScale,
        float uiScale,
        Font smallFont,
        Font bigFont,
        string label,
        string value,
        bool selected,
        int labelFontSz,
        int valueFontSz,
        out Rect2 rowRect)
    {
        rowRect = new Rect2(rowX, ry, rowW, rowH);
        bool hovered = rowRect.HasPoint(_mousePos);
        bool highlight = hovered || selected;

        if (highlight)
        {
            float rr = 6.0f * uiScale;
            DrawRoundedRect(canvas, rowRect, rr, new Color(0.55f, 0.30f, 0.06f, 0.28f));
            DrawRoundedRectOutline(canvas, rowRect, rr, Colors.Gold, 1.4f * uiScale);
        }

        Color labelCol = highlight ? Colors.White : Colors.Gold;
        float labelY = ry + (rowH + 6.0f * panelScale) * 0.5f;
        DrawShadowedString(canvas, smallFont, new Vector2(rowX + 8.0f * panelScale, labelY), label, labelFontSz, labelCol, new Vector2(1.5f, 1.5f) * uiScale, 0.6f);

        int fitSz = FitFontSize(bigFont, value, valueFontSz, rowW * 0.48f, 8);
        Vector2 sz = bigFont.GetStringSize(value, HorizontalAlignment.Left, -1.0f, fitSz);
        Vector2 pos = new Vector2(rowX + rowW - sz.X - 10.0f * panelScale, labelY);
        DrawShadowedString(canvas, bigFont, pos, value, fitSz, highlight ? new Color(1.15f, 1.15f, 0.88f) : Colors.White, new Vector2(1.5f, 1.5f) * uiScale, 0.6f);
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
        ComputeOriginalSettingsLayout(vpW, vpH, uiScale, safe, out float panelScale, out float panelX, out float panelY, out float panelW, out _);
        float centerX = panelX + panelW * 0.5f;

        int pageFontSz = Mathf.Max(14, Mathf.RoundToInt(13.0f * panelScale));
        string pageTxt = $"HELP ({_helpPageIndex + 1} / {HelpPageFrames.Length})";
        Vector2 pSz = hvdBig.GetStringSize(pageTxt, HorizontalAlignment.Left, -1.0f, pageFontSz);
        DrawShadowedString(canvas, hvdBig, new Vector2(centerX - pSz.X * 0.5f, panelY + 14.0f * panelScale), pageTxt, pageFontSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale);

        int baseHintSz = Mathf.Max(14, Mathf.RoundToInt(22.0f * uiScale));
        string hint = GlyphDictionary.GetHelpPrompt(_deviceTracker.CurrentDevice, _inputConfig);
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
        string hint = GlyphDictionary.GetCreditsPrompt(_deviceTracker.CurrentDevice, _inputConfig);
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
        string settingsHint = GlyphDictionary.GetGraphicsPrompt(_deviceTracker.CurrentDevice, _inputConfig);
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

        int headSz = Mathf.Max(10, Mathf.RoundToInt(9.0f * panelScale));
        float headY = panelY + 50.0f * panelScale;
        DrawShadowedString(canvas, hvdSmall, new Vector2(panelX + 20.0f * panelScale, headY), "RANK", headSz, Colors.Gold, new Vector2(1.5f, 1.5f) * uiScale);
        DrawShadowedString(canvas, hvdSmall, new Vector2(panelX + 58.0f * panelScale, headY), "RIDER", headSz, Colors.Gold, new Vector2(1.5f, 1.5f) * uiScale);
        DrawShadowedString(canvas, hvdSmall, new Vector2(panelX + 164.0f * panelScale, headY), "SCORE", headSz, Colors.Gold, new Vector2(1.5f, 1.5f) * uiScale);
        DrawShadowedString(canvas, hvdSmall, new Vector2(panelX + 226.0f * panelScale, headY), "BANANAS", headSz, Colors.Gold, new Vector2(1.5f, 1.5f) * uiScale);
        DrawShadowedString(canvas, hvdSmall, new Vector2(panelX + 282.0f * panelScale, headY), "SUIT", headSz, Colors.Gold, new Vector2(1.5f, 1.5f) * uiScale);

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

        int hintSz = Mathf.Max(11, Mathf.RoundToInt(9.0f * panelScale));
        int fromNum = totalEntries > 0 ? _leaderboardScrollOffset + 1 : 0;
        int toNum = Math.Min(_leaderboardScrollOffset + 6, totalEntries);
        string hint = GlyphDictionary.GetLeaderboardPrompt(_deviceTracker.CurrentDevice, _inputConfig, fromNum, toNum, totalEntries);
        int fittedHintSz = FitFontSize(hvdSmall, hint, hintSz, panelW - 40.0f * panelScale, 8);
        Vector2 hintDim = hvdSmall.GetStringSize(hint, HorizontalAlignment.Left, -1.0f, fittedHintSz);
        DrawShadowedString(canvas, hvdSmall, new Vector2(centerX - hintDim.X * 0.5f, panelY + panelH - 12.0f * panelScale), hint, fittedHintSz, Colors.White, new Vector2(1.2f, 1.2f) * uiScale, 0.70f);
    }

    private void ComputeAccountLayout(float vpW, float vpH, float uiScale, Rect2 safe, out float panelScale, out float panelX, out float panelY, out float panelW, out float panelH)
    {
        panelScale = Mathf.Min(vpW / 1920.0f, vpH / 1080.0f) * 3.4f;
        panelW = 370.0f * panelScale;
        panelH = 254.0f * panelScale;
        panelX = (vpW - panelW) * 0.5f;
        panelY = Mathf.Max(safe.Position.Y + 14.0f * uiScale, (vpH - panelH) * 0.5f);
    }

    private void DrawAccountSprites(CanvasItem canvas, float vpW, float vpH, float uiScale, Rect2 safe)
    {
        canvas.DrawRect(new Rect2(0.0f, 0.0f, vpW, vpH), new Color(0.0f, 0.0f, 0.0f, 0.75f));

        ComputeAccountLayout(vpW, vpH, uiScale, safe, out float panelScale, out float panelX, out float panelY, out float panelW, out float panelH);

        if (_authModalMode == AccountModalMode.None)
        {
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
        else
        {
            _accountBackBtnRect = default;
            canvas.DrawRect(new Rect2(0.0f, 0.0f, vpW, vpH), new Color(0.0f, 0.0f, 0.0f, 0.85f));
            float modalW = 310.0f * panelScale;
            float modalH = (_authModalMode == AccountModalMode.EmailRegister) ? 204.0f * panelScale : ((_authModalMode == AccountModalMode.EmailLogin) ? 174.0f * panelScale : 142.0f * panelScale);
            float modalX = (vpW - modalW) * 0.5f;
            float modalY = (vpH - modalH) * 0.5f;
            Rect2 modalBox = new Rect2(modalX, modalY, modalW, modalH);
            canvas.DrawRect(modalBox, new Color(0.12f, 0.08f, 0.04f, 0.98f), true);
            canvas.DrawRect(modalBox, Colors.Gold, false, 2.5f * uiScale);
        }
    }

    private void DrawAccountText(CanvasItem canvas, float vpW, float vpH, float uiScale, Rect2 safe, Font hvdBig, Font hvdMed, Font hvdSmall, Font tektonFont)
    {
        ComputeAccountLayout(vpW, vpH, uiScale, safe, out float panelScale, out float panelX, out float panelY, out float panelW, out float panelH);
        float centerX = panelX + panelW * 0.5f;

        if (_authModalMode == AccountModalMode.None)
        {
            int titleSz = Mathf.Max(18, Mathf.RoundToInt(18.0f * panelScale));
            string title = "PLAYER ACCOUNT";
            Vector2 tSz = hvdBig.GetStringSize(title, HorizontalAlignment.Left, -1.0f, titleSz);
            DrawShadowedString(canvas, hvdBig, new Vector2(centerX - tSz.X * 0.5f, panelY + 34.0f * panelScale), title, titleSz, Colors.White, new Vector2(2.5f, 2.5f) * uiScale);

            Rect2 infoBox = new Rect2(panelX + 14.0f * panelScale, panelY + 44.0f * panelScale, panelW - 28.0f * panelScale, 56.0f * panelScale);
            canvas.DrawRect(infoBox, new Color(0.18f, 0.10f, 0.04f, 0.90f), true);
            canvas.DrawRect(infoBox, Colors.Gold, false, 2.0f * uiScale);

            float maxTextW = infoBox.Size.X - 20.0f * panelScale;
            int baseHeaderSz = Mathf.Max(12, Mathf.RoundToInt(11.0f * panelScale));
            int baseBodySz = Mathf.Max(10, Mathf.RoundToInt(9.0f * panelScale));

            UserAccount user = _accountMgr.CurrentUser;
            bool isLoggedIn = _accountMgr.IsLoggedIn;

            if (isLoggedIn)
            {
                string statusLine = $"STATUS: ONLINE ({user.Provider.ToString().ToUpperInvariant()})";
                int cardHeaderSz = FitFontSize(hvdMed, statusLine, baseHeaderSz, maxTextW, 9);
                DrawShadowedString(canvas, hvdMed, new Vector2(infoBox.Position.X + 10.0f * panelScale, infoBox.Position.Y + 18.0f * panelScale), statusLine, cardHeaderSz, Colors.LightGreen, new Vector2(1.2f, 1.2f) * uiScale);

                string userLine = $"Rider: {user.DisplayName}   |   {user.Email}";
                int cardUserSz = FitFontSize(hvdMed, userLine, baseBodySz, maxTextW, 8);
                DrawShadowedString(canvas, hvdMed, new Vector2(infoBox.Position.X + 10.0f * panelScale, infoBox.Position.Y + 34.0f * panelScale), userLine, cardUserSz, Colors.White, new Vector2(1.2f, 1.2f) * uiScale);

                string statLine = $"BEST: {user.HighScore:N0}   COINS: {user.TotalCoins:N0}   BANANAS: {user.TotalBananas:N0}   WINGS: {user.WingsCount}";
                int cardStatSz = FitFontSize(hvdMed, statLine, baseBodySz, maxTextW, 8);
                DrawShadowedString(canvas, hvdMed, new Vector2(infoBox.Position.X + 10.0f * panelScale, infoBox.Position.Y + 48.0f * panelScale), statLine, cardStatSz, Colors.Gold, new Vector2(1.2f, 1.2f) * uiScale);
            }
            else
            {
                string statusLine = "STATUS: GUEST RIDER (LOCAL SAVE)";
                int cardHeaderSz = FitFontSize(hvdMed, statusLine, baseHeaderSz, maxTextW, 9);
                DrawShadowedString(canvas, hvdMed, new Vector2(infoBox.Position.X + 10.0f * panelScale, infoBox.Position.Y + 18.0f * panelScale), statusLine, cardHeaderSz, Colors.Orange, new Vector2(1.2f, 1.2f) * uiScale);

                string info1 = "Sign in to backup progress and rank on global leaderboards!";
                int info1Sz = FitFontSize(hvdMed, info1, baseBodySz, maxTextW, 8);
                DrawShadowedString(canvas, hvdMed, new Vector2(infoBox.Position.X + 10.0f * panelScale, infoBox.Position.Y + 34.0f * panelScale), info1, info1Sz, Colors.White, new Vector2(1.2f, 1.2f) * uiScale);

                string info2 = "Supports Google, Apple, and Email authentication + Cloud Sync.";
                int info2Sz = FitFontSize(hvdMed, info2, baseBodySz, maxTextW, 8);
                DrawShadowedString(canvas, hvdMed, new Vector2(infoBox.Position.X + 10.0f * panelScale, infoBox.Position.Y + 48.0f * panelScale), info2, info2Sz, new Color(0.9f, 0.9f, 0.9f), new Vector2(1.2f, 1.2f) * uiScale);
            }

            float btnW = 240.0f * panelScale;
            float btnH = 22.0f * panelScale;
            float btnX = panelX + (panelW - btnW) * 0.5f;
            int btnSz = Mathf.Max(11, Mathf.RoundToInt(9.5f * panelScale));

            if (isLoggedIn)
            {
                _accountEditNameBtnRect = new Rect2(btnX, panelY + 110.0f * panelScale, btnW, btnH);
                _accountGuestBtnRect = new Rect2(btnX, panelY + 138.0f * panelScale, btnW, btnH);
                _accountExportSyncBtnRect = new Rect2(btnX, panelY + 166.0f * panelScale, btnW, btnH);
                _accountLogoutBtnRect = new Rect2(btnX, panelY + 194.0f * panelScale, btnW, btnH);
                _accountEmailBtnRect = default;
                _accountRegisterBtnRect = default;
                _accountImportSyncBtnRect = default;

                bool nameHov = _accountEditNameBtnRect.HasPoint(_mousePos);
                DrawCartoonButton(canvas, _accountEditNameBtnRect, "EDIT RIDER NAME", nameHov, hvdMed, btnSz, uiScale, nameHov ? new Color(0.2f, 0.45f, 0.65f, 0.95f) : new Color(0.12f, 0.32f, 0.50f, 0.92f), nameHov ? Colors.SkyBlue : Colors.DodgerBlue, Colors.White);

                bool syncHov = _accountGuestBtnRect.HasPoint(_mousePos);
                DrawCartoonButton(canvas, _accountGuestBtnRect, "SYNC CLOUD SAVE NOW", syncHov, hvdMed, btnSz, uiScale, syncHov ? new Color(0.15f, 0.5f, 0.15f, 0.95f) : new Color(0.1f, 0.38f, 0.1f, 0.92f), syncHov ? Colors.LightGreen : Colors.Green, Colors.White);

                bool expHov = _accountExportSyncBtnRect.HasPoint(_mousePos);
                DrawCartoonButton(canvas, _accountExportSyncBtnRect, "COPY CLOUD SYNC CODE", expHov, hvdMed, btnSz, uiScale, expHov ? new Color(0.55f, 0.32f, 0.08f, 0.95f) : new Color(0.42f, 0.22f, 0.05f, 0.92f), expHov ? Colors.Yellow : Colors.Gold, Colors.White);

                bool loHov = _accountLogoutBtnRect.HasPoint(_mousePos);
                DrawCartoonButton(canvas, _accountLogoutBtnRect, "LOGOUT / SWITCH ACCOUNT", loHov, hvdMed, btnSz, uiScale, loHov ? new Color(0.6f, 0.15f, 0.15f, 0.95f) : new Color(0.45f, 0.1f, 0.1f, 0.92f), loHov ? Colors.Red : new Color(0.9f, 0.3f, 0.3f), Colors.White);
            }
            else
            {
                float btnStep = 22.0f * panelScale;
                float startBtnY = panelY + 104.0f * panelScale;
                _accountEditNameBtnRect = new Rect2(btnX, startBtnY, btnW, btnH);
                _accountEmailBtnRect = new Rect2(btnX, startBtnY + btnStep, btnW, btnH);
                _accountGoogleBtnRect = new Rect2(btnX, startBtnY + btnStep * 2.0f, btnW, btnH);
                _accountAppleBtnRect = new Rect2(btnX, startBtnY + btnStep * 3.0f, btnW, btnH);
                _accountImportSyncBtnRect = new Rect2(btnX, startBtnY + btnStep * 4.0f, btnW, btnH);
                _accountGuestBtnRect = default;
                _accountRegisterBtnRect = default;
                _accountExportSyncBtnRect = default;
                _accountLogoutBtnRect = default;

                bool nameHov = _accountEditNameBtnRect.HasPoint(_mousePos);
                DrawCartoonButton(canvas, _accountEditNameBtnRect, "EDIT RIDER NAME", nameHov, hvdMed, btnSz, uiScale, nameHov ? new Color(0.2f, 0.45f, 0.65f, 0.95f) : new Color(0.12f, 0.32f, 0.50f, 0.92f), nameHov ? Colors.SkyBlue : Colors.DodgerBlue, Colors.White);

                bool eHov = _accountEmailBtnRect.HasPoint(_mousePos);
                DrawCartoonButton(canvas, _accountEmailBtnRect, "SIGN IN WITH EMAIL / REGISTER", eHov, hvdMed, btnSz, uiScale, eHov ? new Color(0.55f, 0.32f, 0.08f, 0.95f) : new Color(0.42f, 0.22f, 0.05f, 0.92f), eHov ? Colors.Yellow : Colors.Gold, Colors.White);

                bool gHov = _accountGoogleBtnRect.HasPoint(_mousePos);
                DrawCartoonButton(canvas, _accountGoogleBtnRect, "SIGN IN WITH GOOGLE", gHov, hvdMed, btnSz, uiScale, gHov ? new Color(0.2f, 0.35f, 0.75f, 0.95f) : new Color(0.15f, 0.25f, 0.60f, 0.92f), gHov ? Colors.SkyBlue : Colors.DodgerBlue, Colors.White);

                bool aHov = _accountAppleBtnRect.HasPoint(_mousePos);
                DrawCartoonButton(canvas, _accountAppleBtnRect, "SIGN IN WITH APPLE", aHov, hvdMed, btnSz, uiScale, aHov ? new Color(0.35f, 0.35f, 0.38f, 0.95f) : new Color(0.22f, 0.22f, 0.25f, 0.92f), aHov ? Colors.White : Colors.LightGray, Colors.White);

                bool impHov = _accountImportSyncBtnRect.HasPoint(_mousePos);
                DrawCartoonButton(canvas, _accountImportSyncBtnRect, "RESTORE FROM SYNC CODE", impHov, hvdMed, btnSz, uiScale, impHov ? new Color(0.15f, 0.45f, 0.2f, 0.95f) : new Color(0.1f, 0.32f, 0.12f, 0.92f), impHov ? Colors.LightGreen : Colors.Green, Colors.White);
            }

            if (_accountFeedbackTimer > 0.0f && !string.IsNullOrEmpty(_accountFeedbackText))
            {
                int fbSz = Mathf.Max(11, Mathf.RoundToInt(10.0f * panelScale));
                int fittedFbSz = FitFontSize(hvdMed, _accountFeedbackText, fbSz, panelW - 20.0f * panelScale, 8);
                Vector2 fbDim = hvdMed.GetStringSize(_accountFeedbackText, HorizontalAlignment.Left, -1.0f, fittedFbSz);
                DrawShadowedString(canvas, hvdMed, new Vector2(centerX - fbDim.X * 0.5f, panelY + panelH - 14.0f * panelScale), _accountFeedbackText, fittedFbSz, _accountFeedbackColor, new Vector2(1.5f, 1.5f) * uiScale);
            }

            int hintSz = Mathf.Max(13, Mathf.RoundToInt(20.0f * uiScale));
            float footerY = Mathf.Min(safe.End.Y - 10.0f * uiScale, panelY + panelH + 34.0f * uiScale);
            string hint = GlyphDictionary.GetAccountPrompt(_deviceTracker.CurrentDevice, _inputConfig, isLoggedIn);
            int fittedHintSz = FitFontSize(hvdBig, hint, hintSz, vpW - safe.Position.X * 2.0f, 10);
            Vector2 hSz = hvdBig.GetStringSize(hint, HorizontalAlignment.Left, -1.0f, fittedHintSz);
            DrawShadowedString(canvas, hvdBig, new Vector2(centerX - hSz.X * 0.5f, footerY), hint, fittedHintSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale, 0.70f);
        }
        else
        {
            _accountEditNameBtnRect = default;
            _accountEmailBtnRect = default;
            _accountRegisterBtnRect = default;
            _accountImportSyncBtnRect = default;
            _accountGuestBtnRect = default;
            _accountExportSyncBtnRect = default;
            _accountLogoutBtnRect = default;

            float modalW = 310.0f * panelScale;
            float modalH = (_authModalMode == AccountModalMode.EmailRegister) ? 204.0f * panelScale : ((_authModalMode == AccountModalMode.EmailLogin) ? 174.0f * panelScale : 142.0f * panelScale);
            float modalX = (vpW - modalW) * 0.5f;
            float modalY = (vpH - modalH) * 0.5f;
            float mCenterX = modalX + modalW * 0.5f;

            string mTitle = _authModalMode switch
            {
                AccountModalMode.EditRiderName => "EDIT RIDER NAME",
                AccountModalMode.EmailLogin => "SIGN IN WITH EMAIL",
                AccountModalMode.EmailRegister => "REGISTER NEW ACCOUNT",
                AccountModalMode.GoogleLogin => "SIGN IN WITH GOOGLE",
                AccountModalMode.AppleLogin => "SIGN IN WITH APPLE",
                AccountModalMode.ImportSyncCode => "RESTORE CLOUD SAVE",
                _ => "AUTHENTICATION"
            };

            int mTitleSz = Mathf.Max(13, Mathf.RoundToInt(13.0f * panelScale));
            Vector2 mtSz = hvdBig.GetStringSize(mTitle, HorizontalAlignment.Left, -1.0f, mTitleSz);
            DrawShadowedString(canvas, hvdBig, new Vector2(mCenterX - mtSz.X * 0.5f, modalY + 22.0f * panelScale), mTitle, mTitleSz, Colors.Gold, new Vector2(2.0f, 2.0f) * uiScale);

            bool showCursor = (_authCursorTimer < 1.0f);
            float fieldW = modalW - 40.0f * panelScale;
            float fieldH = 22.0f * panelScale;
            float fieldX = modalX + 20.0f * panelScale;
            int fLabelSz = Mathf.Max(9, Mathf.RoundToInt(8.0f * panelScale));
            int fTextSz = Mathf.Max(10, Mathf.RoundToInt(9.0f * panelScale));

            float subW = 120.0f * panelScale;
            float subH = 22.0f * panelScale;
            int subSz = Mathf.Max(10, Mathf.RoundToInt(9.0f * panelScale));

            if (_authModalMode == AccountModalMode.EmailLogin)
            {
                float f0Y = modalY + 44.0f * panelScale;
                DrawShadowedString(canvas, hvdMed, new Vector2(fieldX, f0Y - 3.0f * panelScale), "EMAIL ADDRESS:", fLabelSz, Colors.White, new Vector2(1.0f, 1.0f) * uiScale);
                _authField0Rect = new Rect2(fieldX, f0Y, fieldW, fieldH);
                bool f0Active = (_authFocusedField == 0);
                canvas.DrawRect(_authField0Rect, new Color(0.07f, 0.04f, 0.02f, 0.95f), true);
                canvas.DrawRect(_authField0Rect, f0Active ? Colors.Gold : new Color(0.4f, 0.35f, 0.25f), false, f0Active ? 2.0f * uiScale : 1.0f * uiScale);
                string f0Display = string.IsNullOrEmpty(_authFieldEmail) ? (f0Active ? (showCursor ? "|" : "") : GlyphDictionary.GetFieldPlaceholder("EMAIL", _deviceTracker.CurrentDevice)) : (_authFieldEmail + (f0Active && showCursor ? "|" : ""));
                Color f0Color = string.IsNullOrEmpty(_authFieldEmail) && !f0Active ? Colors.Gray : Colors.White;
                canvas.DrawString(hvdMed, new Vector2(fieldX + 8.0f * panelScale, f0Y + 15.0f * panelScale), f0Display, HorizontalAlignment.Left, -1.0f, fTextSz, f0Color);

                float f1Y = modalY + 82.0f * panelScale;
                DrawShadowedString(canvas, hvdMed, new Vector2(fieldX, f1Y - 3.0f * panelScale), "PASSWORD:", fLabelSz, Colors.White, new Vector2(1.0f, 1.0f) * uiScale);
                _authField1Rect = new Rect2(fieldX, f1Y, fieldW, fieldH);
                bool f1Active = (_authFocusedField == 1);
                canvas.DrawRect(_authField1Rect, new Color(0.07f, 0.04f, 0.02f, 0.95f), true);
                canvas.DrawRect(_authField1Rect, f1Active ? Colors.Gold : new Color(0.4f, 0.35f, 0.25f), false, f1Active ? 2.0f * uiScale : 1.0f * uiScale);
                string maskedPass = new string('*', _authFieldPassword.Length);
                string f1Display = string.IsNullOrEmpty(_authFieldPassword) ? (f1Active ? (showCursor ? "|" : "") : GlyphDictionary.GetFieldPlaceholder("PASSWORD", _deviceTracker.CurrentDevice)) : (maskedPass + (f1Active && showCursor ? "|" : ""));
                Color f1Color = string.IsNullOrEmpty(_authFieldPassword) && !f1Active ? Colors.Gray : Colors.White;
                canvas.DrawString(hvdMed, new Vector2(fieldX + 8.0f * panelScale, f1Y + 15.0f * panelScale), f1Display, HorizontalAlignment.Left, -1.0f, fTextSz, f1Color);

                _authField2Rect = default;

                float btnY = modalY + 116.0f * panelScale;
                _authSubmitBtnRect = new Rect2(modalX + 20.0f * panelScale, btnY, subW, subH);
                _authCancelBtnRect = new Rect2(modalX + modalW - subW - 20.0f * panelScale, btnY, subW, subH);

                bool sHov = _authSubmitBtnRect.HasPoint(_mousePos);
                DrawCartoonButton(canvas, _authSubmitBtnRect, "LOG IN", sHov, hvdMed, subSz, uiScale, sHov ? new Color(0.15f, 0.5f, 0.15f, 0.95f) : new Color(0.1f, 0.38f, 0.1f, 0.92f), sHov ? Colors.LightGreen : Colors.Green, Colors.White);

                bool cHov = _authCancelBtnRect.HasPoint(_mousePos);
                DrawCartoonButton(canvas, _authCancelBtnRect, "CANCEL", cHov, hvdMed, subSz, uiScale, cHov ? new Color(0.5f, 0.18f, 0.18f, 0.95f) : new Color(0.35f, 0.12f, 0.12f, 0.92f), cHov ? Colors.Red : Colors.LightPink, Colors.White);

                _authSwitchBtnRect = new Rect2(fieldX, modalY + 144.0f * panelScale, fieldW, 18.0f * panelScale);
                bool swHov = _authSwitchBtnRect.HasPoint(_mousePos);
                DrawCartoonButton(canvas, _authSwitchBtnRect, "NEED AN ACCOUNT? REGISTER HERE", swHov, hvdMed, Mathf.Max(9, Mathf.RoundToInt(8.0f * panelScale)), uiScale, swHov ? new Color(0.3f, 0.3f, 0.35f, 0.95f) : new Color(0.18f, 0.18f, 0.22f, 0.92f), swHov ? Colors.Yellow : Colors.LightGray, Colors.White);

                _authAuxBtnRect = default;
            }
            else if (_authModalMode == AccountModalMode.EmailRegister)
            {
                float f0Y = modalY + 40.0f * panelScale;
                DrawShadowedString(canvas, hvdMed, new Vector2(fieldX, f0Y - 3.0f * panelScale), "EMAIL ADDRESS:", fLabelSz, Colors.White, new Vector2(1.0f, 1.0f) * uiScale);
                _authField0Rect = new Rect2(fieldX, f0Y, fieldW, fieldH);
                bool f0Active = (_authFocusedField == 0);
                canvas.DrawRect(_authField0Rect, new Color(0.07f, 0.04f, 0.02f, 0.95f), true);
                canvas.DrawRect(_authField0Rect, f0Active ? Colors.Gold : new Color(0.4f, 0.35f, 0.25f), false, f0Active ? 2.0f * uiScale : 1.0f * uiScale);
                string f0Display = string.IsNullOrEmpty(_authFieldEmail) ? (f0Active ? (showCursor ? "|" : "") : GlyphDictionary.GetFieldPlaceholder("EMAIL", _deviceTracker.CurrentDevice)) : (_authFieldEmail + (f0Active && showCursor ? "|" : ""));
                Color f0Color = string.IsNullOrEmpty(_authFieldEmail) && !f0Active ? Colors.Gray : Colors.White;
                canvas.DrawString(hvdMed, new Vector2(fieldX + 8.0f * panelScale, f0Y + 15.0f * panelScale), f0Display, HorizontalAlignment.Left, -1.0f, fTextSz, f0Color);

                float f1Y = modalY + 76.0f * panelScale;
                DrawShadowedString(canvas, hvdMed, new Vector2(fieldX, f1Y - 3.0f * panelScale), "PASSWORD:", fLabelSz, Colors.White, new Vector2(1.0f, 1.0f) * uiScale);
                _authField1Rect = new Rect2(fieldX, f1Y, fieldW, fieldH);
                bool f1Active = (_authFocusedField == 1);
                canvas.DrawRect(_authField1Rect, new Color(0.07f, 0.04f, 0.02f, 0.95f), true);
                canvas.DrawRect(_authField1Rect, f1Active ? Colors.Gold : new Color(0.4f, 0.35f, 0.25f), false, f1Active ? 2.0f * uiScale : 1.0f * uiScale);
                string maskedPass = new string('*', _authFieldPassword.Length);
                string f1Display = string.IsNullOrEmpty(_authFieldPassword) ? (f1Active ? (showCursor ? "|" : "") : GlyphDictionary.GetFieldPlaceholder("PASSWORD", _deviceTracker.CurrentDevice)) : (maskedPass + (f1Active && showCursor ? "|" : ""));
                Color f1Color = string.IsNullOrEmpty(_authFieldPassword) && !f1Active ? Colors.Gray : Colors.White;
                canvas.DrawString(hvdMed, new Vector2(fieldX + 8.0f * panelScale, f1Y + 15.0f * panelScale), f1Display, HorizontalAlignment.Left, -1.0f, fTextSz, f1Color);

                float f2Y = modalY + 112.0f * panelScale;
                DrawShadowedString(canvas, hvdMed, new Vector2(fieldX, f2Y - 3.0f * panelScale), "RIDER DISPLAY NAME:", fLabelSz, Colors.White, new Vector2(1.0f, 1.0f) * uiScale);
                _authField2Rect = new Rect2(fieldX, f2Y, fieldW, fieldH);
                bool f2Active = (_authFocusedField == 2);
                canvas.DrawRect(_authField2Rect, new Color(0.07f, 0.04f, 0.02f, 0.95f), true);
                canvas.DrawRect(_authField2Rect, f2Active ? Colors.Gold : new Color(0.4f, 0.35f, 0.25f), false, f2Active ? 2.0f * uiScale : 1.0f * uiScale);
                string f2Display = string.IsNullOrEmpty(_authFieldName) ? (f2Active ? (showCursor ? "|" : "") : GlyphDictionary.GetFieldPlaceholder("RIDER_NAME", _deviceTracker.CurrentDevice)) : (_authFieldName + (f2Active && showCursor ? "|" : ""));
                Color f2Color = string.IsNullOrEmpty(_authFieldName) && !f2Active ? Colors.Gray : Colors.White;
                canvas.DrawString(hvdMed, new Vector2(fieldX + 8.0f * panelScale, f2Y + 15.0f * panelScale), f2Display, HorizontalAlignment.Left, -1.0f, fTextSz, f2Color);

                float btnY = modalY + 146.0f * panelScale;
                _authSubmitBtnRect = new Rect2(modalX + 20.0f * panelScale, btnY, subW, subH);
                _authCancelBtnRect = new Rect2(modalX + modalW - subW - 20.0f * panelScale, btnY, subW, subH);

                bool sHov = _authSubmitBtnRect.HasPoint(_mousePos);
                DrawCartoonButton(canvas, _authSubmitBtnRect, "CREATE ACCOUNT", sHov, hvdMed, subSz, uiScale, sHov ? new Color(0.15f, 0.5f, 0.15f, 0.95f) : new Color(0.1f, 0.38f, 0.1f, 0.92f), sHov ? Colors.LightGreen : Colors.Green, Colors.White);

                bool cHov = _authCancelBtnRect.HasPoint(_mousePos);
                DrawCartoonButton(canvas, _authCancelBtnRect, "CANCEL", cHov, hvdMed, subSz, uiScale, cHov ? new Color(0.5f, 0.18f, 0.18f, 0.95f) : new Color(0.35f, 0.12f, 0.12f, 0.92f), cHov ? Colors.Red : Colors.LightPink, Colors.White);

                _authSwitchBtnRect = new Rect2(fieldX, modalY + 174.0f * panelScale, fieldW, 18.0f * panelScale);
                bool swHov = _authSwitchBtnRect.HasPoint(_mousePos);
                DrawCartoonButton(canvas, _authSwitchBtnRect, "ALREADY REGISTERED? LOG IN", swHov, hvdMed, Mathf.Max(9, Mathf.RoundToInt(8.0f * panelScale)), uiScale, swHov ? new Color(0.3f, 0.3f, 0.35f, 0.95f) : new Color(0.18f, 0.18f, 0.22f, 0.92f), swHov ? Colors.Yellow : Colors.LightGray, Colors.White);

                _authAuxBtnRect = default;
            }
            else if (_authModalMode == AccountModalMode.EditRiderName)
            {
                float f0Y = modalY + 48.0f * panelScale;
                DrawShadowedString(canvas, hvdMed, new Vector2(fieldX, f0Y - 3.0f * panelScale), "RIDER DISPLAY NAME:", fLabelSz, Colors.White, new Vector2(1.0f, 1.0f) * uiScale);
                _authField0Rect = new Rect2(fieldX, f0Y, fieldW, fieldH);
                bool f0Active = (_authFocusedField == 0);
                canvas.DrawRect(_authField0Rect, new Color(0.07f, 0.04f, 0.02f, 0.95f), true);
                canvas.DrawRect(_authField0Rect, f0Active ? Colors.Gold : new Color(0.4f, 0.35f, 0.25f), false, f0Active ? 2.0f * uiScale : 1.0f * uiScale);
                string f0Display = string.IsNullOrEmpty(_authFieldName) ? (f0Active ? (showCursor ? "|" : "") : GlyphDictionary.GetFieldPlaceholder("RIDER_NAME", _deviceTracker.CurrentDevice)) : (_authFieldName + (f0Active && showCursor ? "|" : ""));
                Color f0Color = string.IsNullOrEmpty(_authFieldName) && !f0Active ? Colors.Gray : Colors.White;
                canvas.DrawString(hvdMed, new Vector2(fieldX + 8.0f * panelScale, f0Y + 15.0f * panelScale), f0Display, HorizontalAlignment.Left, -1.0f, fTextSz, f0Color);

                _authField1Rect = default;
                _authField2Rect = default;

                float btnY = modalY + 98.0f * panelScale;
                _authSubmitBtnRect = new Rect2(modalX + 20.0f * panelScale, btnY, subW, subH);
                _authCancelBtnRect = new Rect2(modalX + modalW - subW - 20.0f * panelScale, btnY, subW, subH);

                bool sHov = _authSubmitBtnRect.HasPoint(_mousePos);
                DrawCartoonButton(canvas, _authSubmitBtnRect, "SAVE NAME", sHov, hvdMed, subSz, uiScale, sHov ? new Color(0.15f, 0.5f, 0.15f, 0.95f) : new Color(0.1f, 0.38f, 0.1f, 0.92f), sHov ? Colors.LightGreen : Colors.Green, Colors.White);

                bool cHov = _authCancelBtnRect.HasPoint(_mousePos);
                DrawCartoonButton(canvas, _authCancelBtnRect, "CANCEL", cHov, hvdMed, subSz, uiScale, cHov ? new Color(0.5f, 0.18f, 0.18f, 0.95f) : new Color(0.35f, 0.12f, 0.12f, 0.92f), cHov ? Colors.Red : Colors.LightPink, Colors.White);

                _authSwitchBtnRect = default;
                _authAuxBtnRect = default;
            }
                        else if (_authModalMode == AccountModalMode.GoogleLogin || _authModalMode == AccountModalMode.AppleLogin)
            {
                string idLabel = (_authModalMode == AccountModalMode.GoogleLogin) ? "GOOGLE ACCOUNT EMAIL:" : "APPLE ID EMAIL:";
                float f0Y = modalY + 48.0f * panelScale;
                DrawShadowedString(canvas, hvdMed, new Vector2(fieldX, f0Y - 3.0f * panelScale), idLabel, fLabelSz, Colors.White, new Vector2(1.0f, 1.0f) * uiScale);
                _authField0Rect = new Rect2(fieldX, f0Y, fieldW, fieldH);
                bool f0Active = (_authFocusedField == 0);
                canvas.DrawRect(_authField0Rect, new Color(0.07f, 0.04f, 0.02f, 0.95f), true);
                canvas.DrawRect(_authField0Rect, f0Active ? Colors.Gold : new Color(0.4f, 0.35f, 0.25f), false, f0Active ? 2.0f * uiScale : 1.0f * uiScale);
                string placeholder = (_authModalMode == AccountModalMode.GoogleLogin) ? "user@gmail.com" : "user@icloud.com";
                string f0Display = string.IsNullOrEmpty(_authFieldEmail) ? (f0Active ? (showCursor ? "|" : "") : placeholder) : (_authFieldEmail + (f0Active && showCursor ? "|" : ""));
                Color f0Color = string.IsNullOrEmpty(_authFieldEmail) && !f0Active ? Colors.Gray : Colors.White;
                canvas.DrawString(hvdMed, new Vector2(fieldX + 8.0f * panelScale, f0Y + 15.0f * panelScale), f0Display, HorizontalAlignment.Left, -1.0f, fTextSz, f0Color);

                _authField1Rect = default;
                _authField2Rect = default;

                string note = "Syncs high scores, coins, costumes and wings across any device.";
                int noteSz = FitFontSize(hvdMed, note, Mathf.Max(9, Mathf.RoundToInt(8.0f * panelScale)), fieldW, 8);
                DrawShadowedString(canvas, hvdMed, new Vector2(fieldX, modalY + 84.0f * panelScale), note, noteSz, Colors.Gold, new Vector2(1.0f, 1.0f) * uiScale);

                float btnY = modalY + 104.0f * panelScale;
                _authSubmitBtnRect = new Rect2(modalX + 20.0f * panelScale, btnY, subW, subH);
                _authCancelBtnRect = new Rect2(modalX + modalW - subW - 20.0f * panelScale, btnY, subW, subH);

                bool sHov = _authSubmitBtnRect.HasPoint(_mousePos);
                string btnLabel = (_authModalMode == AccountModalMode.GoogleLogin) ? "LINK GOOGLE" : "LINK APPLE ID";
                DrawCartoonButton(canvas, _authSubmitBtnRect, btnLabel, sHov, hvdMed, subSz, uiScale, sHov ? new Color(0.15f, 0.5f, 0.15f, 0.95f) : new Color(0.1f, 0.38f, 0.1f, 0.92f), sHov ? Colors.LightGreen : Colors.Green, Colors.White);

                bool cHov = _authCancelBtnRect.HasPoint(_mousePos);
                DrawCartoonButton(canvas, _authCancelBtnRect, "CANCEL", cHov, hvdMed, subSz, uiScale, cHov ? new Color(0.5f, 0.18f, 0.18f, 0.95f) : new Color(0.35f, 0.12f, 0.12f, 0.92f), cHov ? Colors.Red : Colors.LightPink, Colors.White);

                _authSwitchBtnRect = default;
                _authAuxBtnRect = default;
            }
            else if (_authModalMode == AccountModalMode.ImportSyncCode)
            {
                float f0Y = modalY + 46.0f * panelScale;
                DrawShadowedString(canvas, hvdMed, new Vector2(fieldX, f0Y - 3.0f * panelScale), "PASTE CLOUD SYNC CODE (BM-...):", fLabelSz, Colors.White, new Vector2(1.0f, 1.0f) * uiScale);
                _authField0Rect = new Rect2(fieldX, f0Y, fieldW, fieldH);
                bool f0Active = (_authFocusedField == 0);
                canvas.DrawRect(_authField0Rect, new Color(0.07f, 0.04f, 0.02f, 0.95f), true);
                canvas.DrawRect(_authField0Rect, f0Active ? Colors.Gold : new Color(0.4f, 0.35f, 0.25f), false, f0Active ? 2.0f * uiScale : 1.0f * uiScale);
                string clipPreview = _authFieldSyncCode.Length > 36 ? _authFieldSyncCode[..36] + "..." : _authFieldSyncCode;
                string f0Display = string.IsNullOrEmpty(_authFieldSyncCode) ? (f0Active ? (showCursor ? "|" : "") : GlyphDictionary.GetFieldPlaceholder("SYNC_CODE", _deviceTracker.CurrentDevice)) : (clipPreview + (f0Active && showCursor ? "|" : ""));
                Color f0Color = string.IsNullOrEmpty(_authFieldSyncCode) && !f0Active ? Colors.Gray : Colors.White;
                canvas.DrawString(hvdMed, new Vector2(fieldX + 8.0f * panelScale, f0Y + 15.0f * panelScale), f0Display, HorizontalAlignment.Left, -1.0f, fTextSz, f0Color);

                _authField1Rect = default;
                _authField2Rect = default;

                _authAuxBtnRect = new Rect2(fieldX, modalY + 76.0f * panelScale, fieldW, 18.0f * panelScale);
                bool auxHov = _authAuxBtnRect.HasPoint(_mousePos);
                DrawCartoonButton(canvas, _authAuxBtnRect, "PASTE FROM CLIPBOARD [CTRL+V]", auxHov, hvdMed, Mathf.Max(9, Mathf.RoundToInt(8.0f * panelScale)), uiScale, auxHov ? new Color(0.2f, 0.4f, 0.7f, 0.95f) : new Color(0.12f, 0.25f, 0.5f, 0.92f), auxHov ? Colors.SkyBlue : Colors.DodgerBlue, Colors.White);

                float btnY = modalY + 104.0f * panelScale;
                _authSubmitBtnRect = new Rect2(modalX + 20.0f * panelScale, btnY, subW, subH);
                _authCancelBtnRect = new Rect2(modalX + modalW - subW - 20.0f * panelScale, btnY, subW, subH);

                bool sHov = _authSubmitBtnRect.HasPoint(_mousePos);
                DrawCartoonButton(canvas, _authSubmitBtnRect, "RESTORE PROGRESS", sHov, hvdMed, subSz, uiScale, sHov ? new Color(0.15f, 0.5f, 0.15f, 0.95f) : new Color(0.1f, 0.38f, 0.1f, 0.92f), sHov ? Colors.LightGreen : Colors.Green, Colors.White);

                bool cHov = _authCancelBtnRect.HasPoint(_mousePos);
                DrawCartoonButton(canvas, _authCancelBtnRect, "CANCEL", cHov, hvdMed, subSz, uiScale, cHov ? new Color(0.5f, 0.18f, 0.18f, 0.95f) : new Color(0.35f, 0.12f, 0.12f, 0.92f), cHov ? Colors.Red : Colors.LightPink, Colors.White);

                _authSwitchBtnRect = default;
            }

            int modalHintSz = Mathf.Max(12, Mathf.RoundToInt(18.0f * uiScale));
            float modalFooterY = safe.End.Y - 10.0f * uiScale;
            string mHint = GlyphDictionary.GetAccountModalPrompt(_deviceTracker.CurrentDevice, _inputConfig);
            Vector2 mhSz = hvdBig.GetStringSize(mHint, HorizontalAlignment.Left, -1.0f, modalHintSz);
            DrawShadowedString(canvas, hvdBig, new Vector2(mCenterX - mhSz.X * 0.5f, modalFooterY), mHint, modalHintSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale, 0.70f);

            if (_accountFeedbackTimer > 0.0f && !string.IsNullOrEmpty(_accountFeedbackText))
            {
                int fbSz = Mathf.Max(11, Mathf.RoundToInt(10.0f * panelScale));
                int fittedFbSz = FitFontSize(hvdMed, _accountFeedbackText, fbSz, modalW, 8);
                Vector2 fbDim = hvdMed.GetStringSize(_accountFeedbackText, HorizontalAlignment.Left, -1.0f, fittedFbSz);
                DrawShadowedString(canvas, hvdMed, new Vector2(mCenterX - fbDim.X * 0.5f, modalY - 14.0f * panelScale), _accountFeedbackText, fittedFbSz, _accountFeedbackColor, new Vector2(1.5f, 1.5f) * uiScale);
            }
        }
    }
}
