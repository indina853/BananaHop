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
    private const float BaseGroundY = 240.0f;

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

    private float _menuAnimTimer = 0.0f;
    private int _menuAnimFrame = 0;

    private float _baseSpeed = 250.0f;
    private float _currentSpeed = 250.0f;

    private Rect2 _playBtnRect;
    private Rect2 _replayBtnRect;
    private Rect2 _mainMenuBtnRect;
    private Rect2 _pauseBtnRect;
    private Rect2 _resumeBtnRect;
    private Rect2 _restartPauseBtnRect;
    private Rect2 _quitPauseBtnRect;
    private Rect2 _buyWingsBtnRect;

    private float _mouseInactiveTimer = 0.0f;
    private const float MouseHideDelay = 1.8f;
    private Vector2 _mousePos = new Vector2(-1000.0f, -1000.0f);
    private bool _isMouseDown;
    private int _pauseMenuIndex;

    private int _cachedScore = -1;
    private string _cachedScoreStr = "SCORE: 0";
    private Vector2 _cachedScoreSz;
    private int _cachedCoins = -1;
    private string _cachedCoinsStr = "0";
    private int _cachedStreak = -1;
    private string _cachedStreakStr = "";
    private Vector2 _cachedStreakSz;
    private int _cachedHighScore = -1;
    private string _cachedHighScoreStr = "";
    private Vector2 _cachedHighScoreSz;

    private readonly string _saveFilePath = "user://save_data.json";

    public override void _Ready()
    {
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Enabled);
        Engine.MaxFps = 240;
        Engine.PhysicsTicksPerSecond = 60;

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
        _inputRouter.Reset();
        _session.ResetRun();
        _currentSpeed = _baseSpeed;
        _mouseInactiveTimer = 0.0f;
        _clock.Reset();
        _rollback.Clear();
        _hero.Reset();
        _levelMgr.Reset();
        _assetMgr.PlayMusic("BabyMonkeyLoopable.mp3", true);
    }

    private void TriggerGameOver()
    {
        _state = GameState.GameOver;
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

    public override void _Input(InputEvent @event)
    {
        Vector2 viewSize = GetViewportRect().Size;
        float viewW = viewSize.X;
        float viewH = viewSize.Y;

        if (@event is InputEventMouseMotion mouseMotion)
        {
            _mousePos = mouseMotion.Position;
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
            _mousePos = mouseBtn.Position;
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
            else if (keyEvent.Keycode == Key.F11)
            {
                DisplayServer.WindowMode mode = DisplayServer.WindowGetMode();
                if (mode == DisplayServer.WindowMode.Fullscreen)
                {
                    DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
                }
                else
                {
                    DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
                }
            }
            else if (keyEvent.Keycode == Key.Key1)
            {
                DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
                DisplayServer.WindowSetSize(new Vector2I(960, 640));
            }
            else if (keyEvent.Keycode == Key.Key2)
            {
                DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
                DisplayServer.WindowSetSize(new Vector2I(1920, 1080));
            }
            else if (keyEvent.Keycode == Key.Key3)
            {
                DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
                DisplayServer.WindowSetSize(new Vector2I(2560, 1440));
            }
            else if (keyEvent.Keycode == Key.Key4)
            {
                DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
                DisplayServer.WindowSetSize(new Vector2I(3840, 2160));
            }
            else if (keyEvent.Keycode == Key.Escape || keyEvent.Keycode == Key.P)
            {
                if (_state == GameState.Playing)
                {
                    _state = GameState.Paused;
                    _pauseMenuIndex = 0;
                    _assetMgr.StopMusic();
                }
                else if (_state == GameState.Paused)
                {
                    _state = GameState.Playing;
                    _assetMgr.PlayMusic("BabyMonkeyLoopable.mp3", true);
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
                    if (_pauseMenuIndex == 0)
                    {
                        _state = GameState.Playing;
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
            }
            else if (_state == GameState.Menu)
            {
                if (keyEvent.Keycode == Key.Space || keyEvent.Keycode == Key.Enter)
                {
                    StartGame();
                }
            }
            else if (_state == GameState.Playing)
            {
                if (keyEvent.Keycode == Key.A || keyEvent.Keycode == Key.Left || keyEvent.Keycode == Key.W || keyEvent.Keycode == Key.Up)
                {
                    _hero.PressMonkeyJump();
                }
                else if (keyEvent.Keycode == Key.D || keyEvent.Keycode == Key.Right || keyEvent.Keycode == Key.Space || keyEvent.Keycode == Key.Down)
                {
                    _hero.PressPigJump();
                }
            }
            else if (_state == GameState.GameOver)
            {
                if (keyEvent.Keycode == Key.Space || keyEvent.Keycode == Key.Enter || keyEvent.Keycode == Key.R)
                {
                    StartGame();
                }
                else if (keyEvent.Keycode == Key.M || keyEvent.Keycode == Key.Escape)
                {
                    StartMenu();
                }
            }
        }
        else if (@event is InputEventKey keyUpEvent && !keyUpEvent.Pressed)
        {
            if (_state == GameState.Playing)
            {
                if (keyUpEvent.Keycode == Key.A || keyUpEvent.Keycode == Key.Left || keyUpEvent.Keycode == Key.W || keyUpEvent.Keycode == Key.Up)
                {
                    _hero.ReleaseMonkeyJump();
                }
                else if (keyUpEvent.Keycode == Key.D || keyUpEvent.Keycode == Key.Right || keyUpEvent.Keycode == Key.Space || keyUpEvent.Keycode == Key.Down)
                {
                    _hero.ReleasePigJump();
                }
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
                    }
                    else if (_state == GameState.Playing)
                    {
                        if (_pauseBtnRect.HasPoint(m))
                        {
                            _state = GameState.Paused;
                            _assetMgr.StopMusic();
                        }
                        else
                        {
                            if (_hero.PigGrounded)
                            {
                                _hero.PressPigJump();
                            }
                            else
                            {
                                _hero.PressMonkeyJump();
                            }
                        }
                    }
                    else if (_state == GameState.Paused)
                    {
                        if (_resumeBtnRect.HasPoint(m))
                        {
                            _state = GameState.Playing;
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
                        _hero.PressPigJump();
                    }
                }
            }
        }
        else if (@event is InputEventMouseButton mouseUpEvent && !mouseUpEvent.Pressed)
        {
            if (_state == GameState.Playing)
            {
                if (mouseUpEvent.ButtonIndex == MouseButton.Left)
                {
                    _hero.ReleasePigJump();
                    _hero.ReleaseMonkeyJump();
                }
                else if (mouseUpEvent.ButtonIndex == MouseButton.Right)
                {
                    _hero.ReleasePigJump();
                }
            }
        }
    }

    public override void _Process(double delta)
    {
        float dt = Mathf.Min(0.05f, (float)delta);
        _telemetry.RecordFrame(dt);
        _auditor.Update(dt);
        _quality.AutoEvaluate(_telemetry.CurrentFps);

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

        float groundY = BaseGroundY;
        _hero.GroundY = groundY;
        _levelMgr.GroundY = groundY;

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

        QueueRedraw();
    }

    private void FixedTick(float dt)
    {
        if (_state != GameState.Playing)
        {
            return;
        }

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
            _session.AddScore((int)(_currentSpeed * dt * 0.5f));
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
                            _session.AddScore(250);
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
                        string pType = (ent.Prefab ?? "").ToLowerInvariant();
                        if (pType.Contains("banana"))
                        {
                            _session.AddStreak();
                            if (pType.Contains("ripe"))
                            {
                                _session.AddScore(200, true);
                                _assetMgr.PlaySound("score_ring_ripe.wav");
                            }
                            else
                            {
                                _session.AddScore(100, true);
                                _assetMgr.PlaySound("score_ring.wav");
                            }
                        }
                        else if (pType.Contains("coin"))
                        {
                            _session.AddCoin(1);
                            _session.AddScore(50, true);
                            _assetMgr.PlaySound("coin.wav");
                        }
                        else if (pType.Contains("pepper"))
                        {
                            _hero.MakeInvincible(8.0f);
                            _session.AddScore(300);
                            _assetMgr.PlaySound("score_ring_pepper.wav");
                        }
                    }
                }
            }
        }
        else
        {
            _hero.Update(dt);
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

    private void DrawParallax(float viewW, float viewH)
    {
        float groundY = BaseGroundY;
        Texture2D sky = _assetMgr.GetTexture("sky.png", "map_images.kss");
        if (sky != null)
        {
            float sx = 0.0f;
            while (sx < viewW)
            {
                DrawTexture(sky, new Vector2(sx, 0.0f));
                sx += sky.GetWidth();
            }
        }

        if (_quality.EnableFullParallax)
        {
            Texture2D mountains = _assetMgr.GetTexture("mountains.png", "map_images.kss");
            if (mountains != null)
            {
                float mx = -_bgXMountains;
                float my = groundY - 180.0f;
                while (mx < viewW)
                {
                    DrawTexture(mountains, new Vector2(mx, my));
                    mx += mountains.GetWidth();
                }
            }

            Texture2D hills = _assetMgr.GetTexture("hills.png", "map_images.kss");
            if (hills != null)
            {
                float hx = -_bgXHills;
                float hy = groundY - 140.0f;
                while (hx < viewW)
                {
                    DrawTexture(hills, new Vector2(hx, hy));
                    hx += hills.GetWidth();
                }
            }

            Texture2D trees = _assetMgr.GetTexture("trees.png", "map_images.kss");
            if (trees != null)
            {
                float tx = -_bgXTrees;
                float ty = groundY - 140.0f;
                while (tx < viewW)
                {
                    DrawTexture(trees, new Vector2(tx, ty));
                    tx += trees.GetWidth();
                }
            }
        }

        Texture2D terrain = _assetMgr.GetTexture("grass_terrain.png", "map_images.kss");
        if (terrain != null)
        {
            float gx = -_bgXGrass;
            float gy = groundY - 3.0f;
            while (gx < viewW)
            {
                DrawTexture(terrain, new Vector2(gx, gy));
                gx += terrain.GetWidth();
            }
        }
    }

    private void DrawForegroundGrass(float viewW, float viewH)
    {
        float groundY = BaseGroundY;
        Texture2D fgGrass = _assetMgr.GetTexture("grass_texture.png", "map_images.kss");
        if (fgGrass != null)
        {
            float gx = -_bgXGrass;
            float gy = groundY - 2.0f;
            while (gx < viewW)
            {
                DrawTexture(fgGrass, new Vector2(gx, gy));
                gx += fgGrass.GetWidth();
            }
        }
    }

    private void DrawHud(float viewW, float viewH)
    {
        _pauseBtnRect = new Rect2(16.0f, 16.0f, 38.0f, 38.0f);
        Texture2D pauseSpr = _assetMgr.GetTexture("pause_btn.png", "menus/ui_sprite_sheet.kss");
        if (pauseSpr != null)
        {
            DrawTexture(pauseSpr, _pauseBtnRect.Position);
        }

        Texture2D coinSpr = _assetMgr.GetTexture("coins_collected_icon.png", "menus/ui_sprite_sheet.kss") ?? _assetMgr.GetTexture("coin.png", "map_images.kss");
        if (coinSpr != null)
        {
            DrawTexture(coinSpr, new Vector2(62.0f, 20.0f));
            Font tekFont = _assetMgr.GetFont("tekton_17");
            DrawString(tekFont, new Vector2(62.0f + coinSpr.GetWidth() + 6.0f, 36.0f), _session.Coins.ToString(), HorizontalAlignment.Left, -1.0f, 17, Colors.White);
        }

        Font scoreFont = _assetMgr.GetFont("hvd_22");
        string scoreStr = $"SCORE: {_session.Score}";
        Vector2 scoreSz = scoreFont.GetStringSize(scoreStr, HorizontalAlignment.Left, -1.0f, 22);
        DrawString(scoreFont, new Vector2(viewW - scoreSz.X - 16.0f, 28.0f), scoreStr, HorizontalAlignment.Left, -1.0f, 22, Colors.White);

        if (_session.Streak > 1)
        {
            Font comboFont = _assetMgr.GetFont("hvd_20_wht");
            string streakStr = $"x{_session.Streak}";
            Vector2 streakSz = comboFont.GetStringSize(streakStr, HorizontalAlignment.Left, -1.0f, 20);
            Texture2D bananaIcon = _assetMgr.GetTexture("banana_streak_icon.png", "menus/ui_sprite_sheet.kss");
            if (bananaIcon != null)
            {
                DrawTexture(bananaIcon, new Vector2(viewW - streakSz.X - bananaIcon.GetWidth() - 22.0f, 36.0f));
            }
            DrawString(comboFont, new Vector2(viewW - streakSz.X - 16.0f, 52.0f), streakStr, HorizontalAlignment.Left, -1.0f, 20, Colors.White);
        }

        if (_hero.IsInvincible)
        {
            float barW = 100.0f * (_hero.InvincibleTimer / 8.0f);
            float barX = (viewW - 100.0f) * 0.5f;
            DrawRect(new Rect2(barX, 16.0f, barW, 8.0f), new Color(1.0f, 0.2f, 0.0f));
            DrawRect(new Rect2(barX, 16.0f, 100.0f, 8.0f), Colors.White, false, 1.0f);
            Font tekFont = _assetMgr.GetFont("tekton_17");
            Vector2 bSz = tekFont.GetStringSize("BOOST!", HorizontalAlignment.Left, -1.0f, 17);
            DrawString(tekFont, new Vector2((viewW - bSz.X) * 0.5f, 36.0f), "BOOST!", HorizontalAlignment.Left, -1.0f, 17, Colors.Yellow);
        }
    }

    private void DrawLoadingScreen(float viewW, float viewH)
    {
        DrawRect(new Rect2(0.0f, 0.0f, viewW, viewH), new Color(0.12f, 0.08f, 0.05f));

        float cx = viewW * 0.5f;
        Font hvdBig = _assetMgr.GetFont("hvd_44");
        string title = "BABY MONKEY";
        Vector2 tSz = hvdBig.GetStringSize(title, HorizontalAlignment.Left, -1.0f, 44);
        DrawString(hvdBig, new Vector2(cx - tSz.X * 0.5f, 90.0f), title, HorizontalAlignment.Left, -1.0f, 44, Colors.Gold);

        Font hvdMed = _assetMgr.GetFont("hvd_22");
        string sub = "Loading Game...";
        Vector2 sSz = hvdMed.GetStringSize(sub, HorizontalAlignment.Left, -1.0f, 22);
        DrawString(hvdMed, new Vector2(cx - sSz.X * 0.5f, 145.0f), sub, HorizontalAlignment.Left, -1.0f, 22, Colors.White);

        float barProg = Mathf.Clamp(_loadingTimer / 0.8f, 0.0f, 1.0f);
        float barX = cx - 100.0f;
        DrawRect(new Rect2(barX, 180.0f, 200.0f * barProg, 10.0f), Colors.Orange);
        DrawRect(new Rect2(barX, 180.0f, 200.0f, 10.0f), Colors.White, false, 1.5f);
    }

    private void DrawMenu(float viewW, float viewH)
    {
        DrawParallax(viewW, viewH);

        float cx = viewW * 0.5f;
        float groundY = BaseGroundY;
        float pigMenuX = cx;
        float monkeyMenuX = pigMenuX - 23.0f;

        Texture2D pigSpr = _assetMgr.GetTexture($"pig_run_{(_menuAnimFrame % 7) + 1}.png", "pig_frames.kss");
        if (pigSpr != null)
        {
            Vector2 pos = new Vector2(pigMenuX - pigSpr.GetWidth() * 0.5f, groundY - pigSpr.GetHeight());
            DrawTexture(pigSpr, pos);
        }

        string preferredHeroSheet = SeasonalResolver.GetSeasonalHeroSheet(_season);
        Texture2D monkeySpr = _assetMgr.GetTexture($"monkey_ride_{(_menuAnimFrame % 7) + 1}.png", preferredHeroSheet) ?? _assetMgr.GetTexture($"monkey_ride_{(_menuAnimFrame % 7) + 1}.png", "monkey_frames_iphone.kss");
        if (monkeySpr != null)
        {
            Vector2 pos = new Vector2(monkeyMenuX - monkeySpr.GetWidth() * 0.5f, (groundY - 42.0f) - monkeySpr.GetHeight());
            DrawTexture(monkeySpr, pos);
        }

        Font hvdBig = _assetMgr.GetFont("hvd_44");
        string title = "BABY MONKEY";
        Vector2 t1Sz = hvdBig.GetStringSize(title, HorizontalAlignment.Left, -1.0f, 44);
        DrawString(hvdBig, new Vector2(cx - t1Sz.X * 0.5f, 38.0f), title, HorizontalAlignment.Left, -1.0f, 44, Colors.Gold);

        Font hvdMed = _assetMgr.GetFont("hvd_22");
        string sub = "Riding Backwards On A Pig";
        Vector2 t2Sz = hvdMed.GetStringSize(sub, HorizontalAlignment.Left, -1.0f, 22);
        DrawString(hvdMed, new Vector2(cx - t2Sz.X * 0.5f, 72.0f), sub, HorizontalAlignment.Left, -1.0f, 22, Colors.White);

        _playBtnRect = new Rect2(cx - 70.0f, 96.0f, 140.0f, 78.0f);
        Texture2D playSpr = _assetMgr.GetTexture("play_btn.png", "menus/ui_sprite_sheet.kss");
        if (playSpr != null)
        {
            DrawTextureRect(playSpr, _playBtnRect, false);
        }

        Font tek = _assetMgr.GetFont("tekton_17");

        if (_session.HighScore > 0)
        {
            if (_session.HighScore != _cachedHighScore)
            {
                _cachedHighScore = _session.HighScore;
                _cachedHighScoreStr = $"BEST SCORE: {_cachedHighScore}";
                _cachedHighScoreSz = tek.GetStringSize(_cachedHighScoreStr, HorizontalAlignment.Left, -1.0f, 17);
            }
            DrawString(tek, new Vector2(viewW - _cachedHighScoreSz.X - 16.0f, 26.0f), _cachedHighScoreStr, HorizontalAlignment.Left, -1.0f, 17, Colors.Yellow);
        }

        _keybindBtnRect = new Rect2(cx - 100.0f, 248.0f, 200.0f, 28.0f);
        Color btnBg;
        Color btnBorder;
        string bindText;
        Color textCol;

        switch (_captureState)
        {
            case KeyCaptureState.AwaitingKey:
                btnBg = new Color(0.35f, 0.22f, 0.05f);
                btnBorder = Colors.Yellow;
                bindText = "PRESS ANY KEY...";
                textCol = Colors.Yellow;
                break;
            case KeyCaptureState.Confirmed:
                btnBg = new Color(0.08f, 0.28f, 0.10f);
                btnBorder = Colors.LimeGreen;
                bindText = $"SAVED: [{_inputConfig.GetPrimaryJumpKeyName()}]";
                textCol = Colors.LimeGreen;
                break;
            case KeyCaptureState.Cancelled:
                btnBg = new Color(0.32f, 0.10f, 0.10f);
                btnBorder = Colors.IndianRed;
                bindText = "CANCELLED";
                textCol = Colors.LightPink;
                break;
            default:
                btnBg = new Color(0.18f, 0.12f, 0.08f);
                btnBorder = Colors.Gold;
                bindText = $"JUMP KEY: [{_inputConfig.GetPrimaryJumpKeyName()}]";
                textCol = Colors.White;
                break;
        }

        DrawRect(_keybindBtnRect, btnBg, true);
        DrawRect(_keybindBtnRect, btnBorder, false, 2.0f);

        Vector2 bSz = tek.GetStringSize(bindText, HorizontalAlignment.Left, -1.0f, 17);
        DrawString(tek, new Vector2(_keybindBtnRect.Position.X + (_keybindBtnRect.Size.X - bSz.X) * 0.5f, _keybindBtnRect.Position.Y + 20.0f), bindText, HorizontalAlignment.Left, -1.0f, 17, textCol);

        string hint = "[A]/[D]: Monkey/Pig   |   [K] Remap   |   [R] Reset Default";
        Vector2 hSz = tek.GetStringSize(hint, HorizontalAlignment.Left, -1.0f, 17);
        DrawString(tek, new Vector2(cx - hSz.X * 0.5f, 298.0f), hint, HorizontalAlignment.Left, -1.0f, 17, Colors.White);
    }

    private void DrawPaused(float viewW, float viewH)
    {
        DrawRect(new Rect2(0.0f, 0.0f, viewW, viewH), new Color(0.0f, 0.0f, 0.0f, 0.65f));

        float cx = viewW * 0.5f;
        Font hvdBig = _assetMgr.GetFont("hvd_44");
        string pTitle = "PAUSED";
        Vector2 pSz = hvdBig.GetStringSize(pTitle, HorizontalAlignment.Left, -1.0f, 44);
        DrawString(hvdBig, new Vector2(cx - pSz.X * 0.5f, 65.0f), pTitle, HorizontalAlignment.Left, -1.0f, 44, Colors.Gold);

        Font hvdMed = _assetMgr.GetFont("hvd_22");
        string rTxt = "RESUME";
        string rstTxt = "RESTART";
        string qTxt = "MAIN MENU";

        _resumeBtnRect = new Rect2(cx - 70.0f, 110.0f, 140.0f, 36.0f);
        _restartPauseBtnRect = new Rect2(cx - 70.0f, 160.0f, 140.0f, 36.0f);
        _quitPauseBtnRect = new Rect2(cx - 70.0f, 210.0f, 140.0f, 36.0f);

        bool resumeHov = _resumeBtnRect.HasPoint(_mousePos) || _pauseMenuIndex == 0;
        bool restartHov = _restartPauseBtnRect.HasPoint(_mousePos) || _pauseMenuIndex == 1;
        bool quitHov = _quitPauseBtnRect.HasPoint(_mousePos) || _pauseMenuIndex == 2;

        DrawRect(_resumeBtnRect, resumeHov ? new Color(0.38f, 0.25f, 0.12f) : new Color(0.24f, 0.16f, 0.08f), true);
        DrawRect(_resumeBtnRect, resumeHov ? Colors.Yellow : Colors.Gold, false, resumeHov ? 3.0f : 2.0f);
        Vector2 rSz = hvdMed.GetStringSize(rTxt, HorizontalAlignment.Left, -1.0f, 22);
        DrawString(hvdMed, new Vector2(_resumeBtnRect.Position.X + (_resumeBtnRect.Size.X - rSz.X) * 0.5f, _resumeBtnRect.Position.Y + 26.0f), rTxt, HorizontalAlignment.Left, -1.0f, 22, resumeHov ? Colors.Yellow : Colors.White);

        DrawRect(_restartPauseBtnRect, restartHov ? new Color(0.38f, 0.25f, 0.12f) : new Color(0.24f, 0.16f, 0.08f), true);
        DrawRect(_restartPauseBtnRect, restartHov ? Colors.Yellow : Colors.Gold, false, restartHov ? 3.0f : 2.0f);
        Vector2 rstSz = hvdMed.GetStringSize(rstTxt, HorizontalAlignment.Left, -1.0f, 22);
        DrawString(hvdMed, new Vector2(_restartPauseBtnRect.Position.X + (_restartPauseBtnRect.Size.X - rstSz.X) * 0.5f, _restartPauseBtnRect.Position.Y + 26.0f), rstTxt, HorizontalAlignment.Left, -1.0f, 22, restartHov ? Colors.Yellow : Colors.White);

        DrawRect(_quitPauseBtnRect, quitHov ? new Color(0.38f, 0.25f, 0.12f) : new Color(0.24f, 0.16f, 0.08f), true);
        DrawRect(_quitPauseBtnRect, quitHov ? Colors.Yellow : Colors.Gold, false, quitHov ? 3.0f : 2.0f);
        Vector2 qSz = hvdMed.GetStringSize(qTxt, HorizontalAlignment.Left, -1.0f, 22);
        DrawString(hvdMed, new Vector2(_quitPauseBtnRect.Position.X + (_quitPauseBtnRect.Size.X - qSz.X) * 0.5f, _quitPauseBtnRect.Position.Y + 26.0f), qTxt, HorizontalAlignment.Left, -1.0f, 22, quitHov ? Colors.Yellow : Colors.White);
    }

    private void DrawGameOver(float viewW, float viewH)
    {
        DrawRect(new Rect2(0.0f, 0.0f, viewW, viewH), new Color(0.0f, 0.0f, 0.0f, 0.45f));

        float cx = viewW * 0.5f;
        float boardX = (viewW - 480.0f) * 0.5f;
        float boardY = 12.0f;

        Texture2D bgPopup = _assetMgr.GetTexture("game_over_background.png", "menus/ui_sprite_sheet.kss");
        if (bgPopup != null)
        {
            Vector2 pPos = new Vector2(boardX, boardY);
            DrawTexture(bgPopup, pPos);
        }

        Texture2D reasonSpr = _assetMgr.GetTexture("monkey_crashed_game_over_text.png", "menus/ui_sprite_sheet.kss");
        if (reasonSpr != null)
        {
            Vector2 rPos = new Vector2(boardX + 350.0f - reasonSpr.GetWidth() * 0.5f, boardY + 68.0f);
            DrawTexture(reasonSpr, rPos);
        }

        Texture2D contSpr = _assetMgr.GetTexture("continue_your_game_text.png", "menus/ui_sprite_sheet.kss");
        if (contSpr != null)
        {
            Vector2 cPos = new Vector2(boardX + 350.0f - contSpr.GetWidth() * 0.5f, boardY + 110.0f);
            DrawTexture(contSpr, cPos);
        }

        Texture2D buyWingsSpr = _assetMgr.GetTexture("game_over_buy_wings_btn.png", "menus/ui_sprite_sheet.kss");
        if (buyWingsSpr != null)
        {
            float bwW = 110.0f;
            float bwH = 50.0f;
            _buyWingsBtnRect = new Rect2(boardX + 348.0f, boardY + 138.0f, bwW, bwH);
            DrawTextureRect(buyWingsSpr, _buyWingsBtnRect, false);
        }

        Font hvdMed = _assetMgr.GetFont("hvd_22") ?? _assetMgr.GetFont("hvd_20_wht");
        Font hvdWhite = _assetMgr.GetFont("hvd_20_wht") ?? _assetMgr.GetFont("hvd_22");
        Font tek = _assetMgr.GetFont("tekton_17");

        DrawString(hvdMed, new Vector2(boardX + 214.0f, boardY + 53.0f), _session.Score.ToString(), HorizontalAlignment.Left, -1.0f, 22, Colors.White);

        DrawString(hvdWhite, new Vector2(boardX + 135.0f, boardY + 91.0f), _session.RankText, HorizontalAlignment.Left, -1.0f, 20, Colors.White);

        DrawString(hvdWhite, new Vector2(boardX + 135.0f, boardY + 133.0f), _session.Coins.ToString(), HorizontalAlignment.Left, -1.0f, 20, Colors.White);

        DrawString(hvdWhite, new Vector2(boardX + 135.0f, boardY + 175.0f), $"x{_session.LongestStreak}", HorizontalAlignment.Left, -1.0f, 20, Colors.White);

        DrawString(hvdWhite, new Vector2(boardX + 312.0f, boardY + 168.0f), _session.WingsCount.ToString(), HorizontalAlignment.Left, -1.0f, 20, Colors.White);

        float btnW = 146.0f;
        float btnH = 62.0f;
        float btnY = 244.0f;

        _mainMenuBtnRect = new Rect2(boardX + 140.0f - btnW * 0.5f, btnY, btnW, btnH);
        Texture2D menuSpr = _assetMgr.GetTexture("main_menu_btn.png", "menus/ui_sprite_sheet.kss");
        if (menuSpr != null)
        {
            DrawTextureRect(menuSpr, _mainMenuBtnRect, false);
        }

        _replayBtnRect = new Rect2(boardX + 340.0f - btnW * 0.5f, btnY, btnW, btnH);
        Texture2D repSpr = _assetMgr.GetTexture("replay_btn.png", "menus/ui_sprite_sheet.kss");
        if (repSpr != null)
        {
            DrawTextureRect(repSpr, _replayBtnRect, false);
        }

        string kReplay = "[SPACE] Replay   |   [M] Main Menu";
        Vector2 krSz = tek.GetStringSize(kReplay, HorizontalAlignment.Left, -1.0f, 17);
        if (_session.HighScore > 0)
        {
            string kBest = $"   |   BEST: {_session.HighScore}";
            Vector2 kbSz = tek.GetStringSize(kBest, HorizontalAlignment.Left, -1.0f, 17);
            float totalW = krSz.X + kbSz.X;
            float startX = cx - totalW * 0.5f;
            DrawString(tek, new Vector2(startX, 314.0f), kReplay, HorizontalAlignment.Left, -1.0f, 17, Colors.White);
            DrawString(tek, new Vector2(startX + krSz.X, 314.0f), kBest, HorizontalAlignment.Left, -1.0f, 17, Colors.Gold);
        }
        else
        {
            DrawString(tek, new Vector2(cx - krSz.X * 0.5f, 314.0f), kReplay, HorizontalAlignment.Left, -1.0f, 17, Colors.White);
        }
    }

    public override void _Draw()
    {
        Vector2 viewSize = GetViewportRect().Size;
        float viewW = viewSize.X;
        float viewH = viewSize.Y;

        if (_state == GameState.Loading)
        {
            DrawLoadingScreen(viewW, viewH);
        }
        else if (_state == GameState.Menu)
        {
            DrawMenu(viewW, viewH);
        }
        else
        {
            DrawParallax(viewW, viewH);
            _levelMgr.Draw(this);
            _hero.Draw(this);
            DrawForegroundGrass(viewW, viewH);

            if (_state == GameState.Playing)
            {
                DrawHud(viewW, viewH);
            }
            else if (_state == GameState.Paused)
            {
                DrawHud(viewW, viewH);
                DrawPaused(viewW, viewH);
            }
            else if (_state == GameState.GameOver)
            {
                DrawGameOver(viewW, viewH);
            }
        }

        _debugOverlay.Draw(this, _telemetry, _auditor, _quality, _season, _platform, _assetMgr.GetFont("tekton_17"));
    }
}
