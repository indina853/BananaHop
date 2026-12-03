using Godot;

namespace BabyMonkey;

public enum IntroStage
{
    StudioIdent,
    Narrative,
    Finished
}

public sealed class IntroSequence
{
    private const string IdentSheet = "intro_anim_sprite_sheet.kss";
    private const string IdentTheme = "BabyMonkeySynth.mp3";
    private const string IdentPlatePath = "res://app_icon.png";

    private static readonly string[] IdentMovieCandidates =
    {
        "res://assets/video/logo_1920_1080_pg.ogv"
    };

    private const float IdentPlateDuration = 1.9f;
    private const float IdentFadeIn = 0.35f;
    private const float IdentFadeOut = 0.30f;
    private const float NarrativeFrameTime = 0.075f;
    private const float TitleHoldDuration = 1.20f;
    private const float FadeOutDuration = 0.45f;
    private const float MovieStartupGrace = 0.20f;
    private const float MovieRevealTimeout = 1.25f;
    private const float MovieAspect = 16.0f / 9.0f;

    private static readonly string[] NarrativeFrames =
    {
        "monkey_flip_01.png",
        "monkey_flip_02.png",
        "monkey_flip_03.png",
        "monkey_flip_04.png",
        "monkey_flip_05.png",
        "monkey_land_backwards.png",
        "pig_buck_01.png",
        "pig_buck_02.png",
        "pig_buck_03.png",
        "pig_buck_04.png",
        "pig_buck_05.png",
        "pig_buck_06.png",
        "pig_buck_07.png",
        "pig_buck_08.png",
        "pig_buck_09.png",
        "pig_buck_10.png",
        "pig_buck_11.png",
        "monkey_ride_11_12_13_14.png",
        "monkey_ride_15.png",
        "monkey_ride_16.png",
        "monkey_ride_17.png",
        "monkey_ride_18.png"
    };

    private readonly SpriteFrameData[] _frameCache = new SpriteFrameData[NarrativeFrames.Length];

    private AssetManager _assets;
    private VideoStreamPlayer _moviePlayer;
    private Font _titleFont;
    private Font _subtitleFont;
    private Texture2D _identPlate;

    private IntroStage _stage = IntroStage.StudioIdent;
    private float _stageTime;
    private bool _movieFinished;
    private bool _finished;

    public IntroStage Stage => _stage;
    public bool IsFinished => _finished;

    private static float NarrativeDuration => NarrativeFrames.Length * NarrativeFrameTime;

    public void Initialize(AssetManager assets, Node host)
    {
        _assets = assets;
        _titleFont = assets.GetFont("hvd_44");
        _subtitleFont = assets.GetFont("hvd_25") ?? _titleFont;
        _identPlate = ResourceLoader.Exists(IdentPlatePath) ? GD.Load<Texture2D>(IdentPlatePath) : null;

        for (int i = 0; i < NarrativeFrames.Length; i++)
        {
            _frameCache[i] = assets.GetFrame(NarrativeFrames[i], IdentSheet);
        }

        if (!TryCreateMoviePlayer(host))
        {
            _assets.PlayMusic(IdentTheme, true);
            GameLog.Info("Intro", "Cinematic stream unavailable, running restored narrative intro");
            return;
        }

        GameLog.Info("Intro", "Studio ident cinematic stream resolved");
    }

    private bool TryCreateMoviePlayer(Node host)
    {
        VideoStream stream = null;
        for (int i = 0; i < IdentMovieCandidates.Length; i++)
        {
            stream = LoadMovieStream(IdentMovieCandidates[i]);
            if (stream != null)
            {
                break;
            }
        }

        if (stream == null)
        {
            return false;
        }

        _moviePlayer = new VideoStreamPlayer
        {
            Name = "IdentMoviePlayer",
            Stream = stream,
            Expand = true,
            Position = Vector2.Zero,
            Size = new Vector2(1280.0f, 720.0f),
            Visible = false
        };
        _moviePlayer.Finished += OnMovieFinished;
        host.AddChild(_moviePlayer);
        _moviePlayer.Play();
        return true;
    }

    private static VideoStream LoadMovieStream(string path)
    {
        if (!ResourceLoader.Exists(path))
        {
            return null;
        }

        return ResourceLoader.Load<VideoStream>(path);
    }

    private void OnMovieFinished()
    {
        _movieFinished = true;
    }

    public void Update(float delta)
    {
        if (_finished)
        {
            return;
        }

        _stageTime += delta;

        if (_stage == IntroStage.StudioIdent)
        {
            if (_moviePlayer != null)
            {
                RevealMoviePlayerWhenReady();

                if (_movieFinished || (_stageTime > MovieStartupGrace && !_moviePlayer.IsPlaying()))
                {
                    Complete();
                }
                return;
            }

            if (_stageTime >= IdentPlateDuration)
            {
                EnterNarrative();
            }
            return;
        }

        if (_stage == IntroStage.Narrative)
        {
            if (_stageTime >= NarrativeDuration + TitleHoldDuration + FadeOutDuration)
            {
                Complete();
            }
        }
    }

    /// <summary>
    /// Keeps the cinematic player hidden while the Theora decoder warms up. Until it produces
    /// its first frame the player paints an opaque white surface, which reads as a flash of
    /// blank screen. The branded ident plate is drawn underneath during that window.
    /// </summary>
    private void RevealMoviePlayerWhenReady()
    {
        if (_moviePlayer.Visible)
        {
            return;
        }

        if (_stageTime > MovieRevealTimeout)
        {
            _moviePlayer.Visible = true;
        }
    }

    private void EnterNarrative()
    {
        _stage = IntroStage.Narrative;
        _stageTime = 0.0f;
        _assets.PlayMusic(IdentTheme, true);
    }

    public void Skip()
    {
        if (_finished)
        {
            return;
        }

        Complete();
    }

    private void Complete()
    {
        if (_finished)
        {
            return;
        }

        _stage = IntroStage.Finished;
        _finished = true;
        ReleaseMoviePlayer();
    }

    /// <summary>
    /// Detaches the cinematic player once the intro is over. It is added as the last child of
    /// the host node, so it is drawn above every canvas; leaving it in the tree after the
    /// stream ends keeps an opaque black surface painted over the whole game.
    /// </summary>
    private void ReleaseMoviePlayer()
    {
        if (_moviePlayer == null)
        {
            return;
        }

        _moviePlayer.Finished -= OnMovieFinished;
        _moviePlayer.Stop();
        _moviePlayer.Visible = false;
        _moviePlayer.QueueFree();
        _moviePlayer = null;
    }

    public void Draw(CanvasItem canvas, float viewportWidth, float viewportHeight, float uiScale, string skipHint)
    {
        if (_moviePlayer != null)
        {
            FitMoviePlayer(viewportWidth, viewportHeight);

            if (_moviePlayer.Visible)
            {
                canvas.DrawRect(new Rect2(0.0f, 0.0f, viewportWidth, viewportHeight), new Color(0.05f, 0.03f, 0.02f, 1.0f));
                return;
            }
        }

        float alpha = _moviePlayer != null
            ? Mathf.Clamp(_stageTime / IdentFadeIn, 0.0f, 1.0f)
            : ComputeAlpha();
        canvas.DrawRect(new Rect2(0.0f, 0.0f, viewportWidth, viewportHeight), new Color(0.12f, 0.08f, 0.05f, alpha));

        if (_stage == IntroStage.StudioIdent)
        {
            DrawStudioIdent(canvas, viewportWidth, viewportHeight, uiScale, alpha);
        }
        else
        {
            DrawNarrative(canvas, viewportWidth, viewportHeight, uiScale, alpha, skipHint);
        }
    }

    private void FitMoviePlayer(float viewportWidth, float viewportHeight)
    {
        float width = viewportWidth;
        float height = viewportWidth / MovieAspect;

        if (height > viewportHeight)
        {
            height = viewportHeight;
            width = viewportHeight * MovieAspect;
        }

        _moviePlayer.Position = new Vector2((viewportWidth - width) * 0.5f, (viewportHeight - height) * 0.5f);
        _moviePlayer.Size = new Vector2(width, height);
    }

    private float ComputeAlpha()
    {
        if (_stage == IntroStage.StudioIdent)
        {
            float fadeIn = Mathf.Clamp(_stageTime / IdentFadeIn, 0.0f, 1.0f);
            float fadeOut = Mathf.Clamp((IdentPlateDuration - _stageTime) / IdentFadeOut, 0.0f, 1.0f);
            return Mathf.Min(fadeIn, fadeOut);
        }

        if (_stage == IntroStage.Narrative)
        {
            float tail = NarrativeDuration + TitleHoldDuration;
            if (_stageTime <= tail)
            {
                return 1.0f;
            }
            return Mathf.Clamp(1.0f - ((_stageTime - tail) / FadeOutDuration), 0.0f, 1.0f);
        }

        return 0.0f;
    }

    private void DrawStudioIdent(CanvasItem canvas, float viewportWidth, float viewportHeight, float uiScale, float alpha)
    {
        float cx = viewportWidth * 0.5f;
        float cy = viewportHeight * 0.5f;
        float plateSize = Mathf.Min(viewportWidth, viewportHeight) * 0.34f;

        if (_identPlate != null)
        {
            float pulse = 1.0f + (0.02f * Mathf.Sin(_stageTime * 3.2f));
            float size = plateSize * pulse;
            canvas.DrawTextureRect(_identPlate, new Rect2(cx - (size * 0.5f), cy - (size * 0.5f), size, size), false, new Color(1.0f, 1.0f, 1.0f, alpha));
        }

        if (_titleFont == null)
        {
            return;
        }

        int titleSize = Mathf.Max(18, Mathf.RoundToInt(40.0f * uiScale));
        string title = GameIdentity.TitleUpper;
        Vector2 titleExtent = _titleFont.GetStringSize(title, HorizontalAlignment.Left, -1.0f, titleSize);
        float titleY = cy + (plateSize * 0.62f);
        canvas.DrawString(_titleFont, new Vector2(cx - (titleExtent.X * 0.5f), titleY), title, HorizontalAlignment.Left, -1.0f, titleSize, new Color(1.0f, 0.86f, 0.35f, alpha));

        if (_subtitleFont == null)
        {
            return;
        }

        int subtitleSize = Mathf.Max(12, Mathf.RoundToInt(22.0f * uiScale));
        string subtitle = GameIdentity.SubtitleUpper;
        Vector2 subtitleExtent = _subtitleFont.GetStringSize(subtitle, HorizontalAlignment.Left, -1.0f, subtitleSize);
        canvas.DrawString(_subtitleFont, new Vector2(cx - (subtitleExtent.X * 0.5f), titleY + (34.0f * uiScale)), subtitle, HorizontalAlignment.Left, -1.0f, subtitleSize, new Color(1.0f, 1.0f, 1.0f, alpha * 0.85f));
    }

    private void DrawNarrative(CanvasItem canvas, float viewportWidth, float viewportHeight, float uiScale, float alpha, string skipHint)
    {
        float cx = viewportWidth * 0.5f;
        float groundY = viewportHeight * 0.72f;

        int frameIndex = Mathf.Clamp((int)(_stageTime / NarrativeFrameTime), 0, NarrativeFrames.Length - 1);
        SpriteFrameData frame = _frameCache[frameIndex];
        if (frame?.Texture != null)
        {
            float fit = Mathf.Min(viewportWidth / frame.DrawSize.X, (viewportHeight * 0.55f) / frame.DrawSize.Y);
            Vector2 drawSize = frame.DrawSize * fit;
            Vector2 drawPos = new Vector2(cx - (drawSize.X * 0.5f), groundY - drawSize.Y);
            canvas.DrawTextureRect(frame.Texture, new Rect2(drawPos, drawSize), false, new Color(1.0f, 1.0f, 1.0f, alpha));
        }

        float titleStart = NarrativeDuration - (NarrativeFrameTime * 2.0f);
        if (_stageTime >= titleStart && _titleFont != null)
        {
            float titleAlpha = Mathf.Clamp((_stageTime - titleStart) / 0.35f, 0.0f, 1.0f) * alpha;
            int titleSize = Mathf.Max(20, Mathf.RoundToInt(76.0f * uiScale));
            string title = GameIdentity.TitleUpper;
            Vector2 titleExtent = _titleFont.GetStringSize(title, HorizontalAlignment.Left, -1.0f, titleSize);
            float titleY = viewportHeight * 0.26f;
            canvas.DrawString(_titleFont, new Vector2(cx - (titleExtent.X * 0.5f) + (3.0f * uiScale), titleY + (3.0f * uiScale)), title, HorizontalAlignment.Left, -1.0f, titleSize, new Color(0.0f, 0.0f, 0.0f, titleAlpha * 0.55f));
            canvas.DrawString(_titleFont, new Vector2(cx - (titleExtent.X * 0.5f), titleY), title, HorizontalAlignment.Left, -1.0f, titleSize, new Color(1.0f, 1.0f, 1.0f, titleAlpha));

            if (_subtitleFont != null)
            {
                int subtitleSize = Mathf.Max(12, Mathf.RoundToInt(32.0f * uiScale));
                string subtitle = GameIdentity.SubtitleUpper;
                Vector2 subtitleExtent = _subtitleFont.GetStringSize(subtitle, HorizontalAlignment.Left, -1.0f, subtitleSize);
                canvas.DrawString(_subtitleFont, new Vector2(cx - (subtitleExtent.X * 0.5f), titleY + (52.0f * uiScale)), subtitle, HorizontalAlignment.Left, -1.0f, subtitleSize, new Color(1.0f, 0.86f, 0.35f, titleAlpha));
            }
        }

        DrawSkipHint(canvas, viewportWidth, viewportHeight, uiScale, alpha, skipHint);
    }

    private void DrawSkipHint(CanvasItem canvas, float viewportWidth, float viewportHeight, float uiScale, float alpha, string skipHint)
    {
        if (_subtitleFont == null || string.IsNullOrEmpty(skipHint))
        {
            return;
        }

        int hintSize = Mathf.Max(10, Mathf.RoundToInt(18.0f * uiScale));
        Vector2 extent = _subtitleFont.GetStringSize(skipHint, HorizontalAlignment.Left, -1.0f, hintSize);
        float hintY = viewportHeight - (26.0f * uiScale);
        canvas.DrawString(_subtitleFont, new Vector2((viewportWidth * 0.5f) - (extent.X * 0.5f), hintY), skipHint, HorizontalAlignment.Left, -1.0f, hintSize, new Color(1.0f, 1.0f, 1.0f, alpha * 0.65f));
    }
}
