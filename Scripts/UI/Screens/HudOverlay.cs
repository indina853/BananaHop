using Godot;

namespace BabyMonkey;

public sealed class HudOverlay : IUiScreen
{
    private Rect2 _pauseBtnRect;

    private int _cachedScore = -1;
    private int _cachedScoreFontSz = -1;
    private string _cachedScoreStr = string.Empty;
    private Vector2 _cachedScoreSz;

    private int _cachedCoins = -1;
    private string _cachedCoinsStr = "0";

    private int _cachedStreak = -1;
    private int _cachedStreakFontSz = -1;
    private string _cachedStreakStr = string.Empty;
    private Vector2 _cachedStreakSz;

    public void Enter(UiContext context)
    {
    }

    public void Exit(UiContext context)
    {
    }

    public void Update(float delta, UiContext context)
    {
    }

    public void HandleInput(VirtualInputManager input, UiContext context)
    {
        if (input.JustPressed(VirtualAction.Pause))
        {
            context.PauseGame?.Invoke();
            return;
        }

        if (input.Pointer.JustPressed && context.HybridTouchOverlay)
        {
            if (_pauseBtnRect.HasPoint(input.Pointer.Position))
            {
                context.PauseGame?.Invoke();
            }
        }
    }

    public void DrawSprites(CanvasItem canvas, UiContext context)
    {
        float uiScale = context.UiScale;
        Rect2 safe = context.SafeRect;

        float pauseSz = 84.0f * uiScale;
        _pauseBtnRect = new Rect2(safe.Position.X, safe.Position.Y, pauseSz, pauseSz);

        if (context.HybridTouchOverlay)
        {
            Texture2D pauseSpr = context.Assets.GetTexture("pause_btn.png", "menus/ui_sprite_sheet.kss");
            if (pauseSpr != null)
            {
                canvas.DrawTextureRect(pauseSpr, _pauseBtnRect, false);
            }
        }

        Texture2D coinSpr = context.Assets.GetTexture("coins_collected_icon.png", "menus/ui_sprite_sheet.kss")
            ?? context.Assets.GetTexture("coin.png", "map_images.kss");
        if (coinSpr != null)
        {
            float coinSz = 72.0f * uiScale;
            float coinX = _pauseBtnRect.Position.X + pauseSz + 24.0f * uiScale;
            float coinY = safe.Position.Y + (pauseSz - coinSz) * 0.5f;
            canvas.DrawTextureRect(coinSpr, new Rect2(coinX, coinY, coinSz, coinSz), false);
        }

        if (context.Session.Streak > 1)
        {
            Texture2D bananaIcon = context.Assets.GetTexture("banana_streak_icon.png", "menus/ui_sprite_sheet.kss");
            if (bananaIcon != null)
            {
                Font comboFont = context.Assets.GetFont("hvd_44") ?? context.Assets.GetFont("hvd_20_wht");
                int streakFontSize = Mathf.Max(16, Mathf.RoundToInt(40.0f * uiScale));
                if (context.Session.Streak != _cachedStreak || streakFontSize != _cachedStreakFontSz)
                {
                    _cachedStreak = context.Session.Streak;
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

    public void DrawText(CanvasItem canvas, UiContext context)
    {
        float uiScale = context.UiScale;
        Rect2 safe = context.SafeRect;

        Font hvdBig = context.Assets.GetFont("hvd_44");
        Font hvdSmall = context.Assets.GetFont("hvd_20") ?? hvdBig;

        float pauseSz = 84.0f * uiScale;
        float coinSz = 72.0f * uiScale;
        float coinTextX = safe.Position.X + pauseSz + 24.0f * uiScale + coinSz + 14.0f * uiScale;
        int coinFontSz = Mathf.Max(16, Mathf.RoundToInt(38.0f * uiScale));

        if (context.Session.Coins != _cachedCoins)
        {
            _cachedCoins = context.Session.Coins;
            _cachedCoinsStr = _cachedCoins.ToString();
        }
        canvas.DrawString(hvdBig, new Vector2(coinTextX, safe.Position.Y + 54.0f * uiScale), _cachedCoinsStr, HorizontalAlignment.Left, -1.0f, coinFontSz, Colors.White);

        int scoreFontSz = Mathf.Max(18, Mathf.RoundToInt(44.0f * uiScale));
        if (context.Session.Score != _cachedScore || scoreFontSz != _cachedScoreFontSz)
        {
            _cachedScore = context.Session.Score;
            _cachedScoreFontSz = scoreFontSz;
            _cachedScoreStr = $"{GlyphDictionary.GetStatLabel("SCORE_UPPER")}{_cachedScore}";
            _cachedScoreSz = hvdBig.GetStringSize(_cachedScoreStr, HorizontalAlignment.Left, -1.0f, scoreFontSz);
        }
        canvas.DrawString(hvdBig, new Vector2(safe.End.X - _cachedScoreSz.X, safe.Position.Y + 46.0f * uiScale), _cachedScoreStr, HorizontalAlignment.Left, -1.0f, scoreFontSz, Colors.White);

        if (context.Session.Streak > 1)
        {
            int streakFontSz = Mathf.Max(16, Mathf.RoundToInt(40.0f * uiScale));
            if (context.Session.Streak != _cachedStreak || streakFontSz != _cachedStreakFontSz)
            {
                _cachedStreak = context.Session.Streak;
                _cachedStreakFontSz = streakFontSz;
                _cachedStreakStr = $"x{_cachedStreak}";
                _cachedStreakSz = hvdBig.GetStringSize(_cachedStreakStr, HorizontalAlignment.Left, -1.0f, streakFontSz);
            }
            canvas.DrawString(hvdBig, new Vector2(safe.End.X - _cachedStreakSz.X, safe.Position.Y + 104.0f * uiScale), _cachedStreakStr, HorizontalAlignment.Left, -1.0f, streakFontSz, Colors.White);
        }

        if (context.Hero != null && context.Hero.IsInvincible)
        {
            float barMaxW = 280.0f * uiScale;
            float barH = 20.0f * uiScale;
            float barW = barMaxW * (context.Hero.InvincibleTimer / 8.0f);
            float barX = safe.Position.X + (safe.Size.X - barMaxW) * 0.5f;
            float barY = safe.Position.Y + 10.0f * uiScale;
            canvas.DrawRect(new Rect2(barX, barY, barW, barH), new Color(1.0f, 0.2f, 0.0f));
            canvas.DrawRect(new Rect2(barX, barY, barMaxW, barH), Colors.White, false, 2.5f * uiScale);

            int boostFontSz = Mathf.Max(14, Mathf.RoundToInt(26.0f * uiScale));
            string boostLabel = GlyphDictionary.GetTitle("BOOST");
            Vector2 bSz = hvdSmall.GetStringSize(boostLabel, HorizontalAlignment.Left, -1.0f, boostFontSz);
            canvas.DrawString(hvdSmall, new Vector2(safe.Position.X + (safe.Size.X - bSz.X) * 0.5f, barY + barH + 28.0f * uiScale), boostLabel, HorizontalAlignment.Left, -1.0f, boostFontSz, Colors.White);
        }
    }
}
