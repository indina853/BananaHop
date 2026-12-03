using Godot;

namespace BabyMonkey;

public enum PauseGameOverMode
{
    Paused,
    GameOver
}

public sealed class PauseGameOverScreen : IUiScreen
{
    private PauseGameOverMode _mode = PauseGameOverMode.Paused;
    private int _pauseMenuIndex;

    private Rect2 _resumeBtnRect;
    private Rect2 _restartPauseBtnRect;
    private Rect2 _settingsPauseBtnRect;
    private Rect2 _quitPauseBtnRect;

    private Rect2 _replayBtnRect;
    private Rect2 _mainMenuBtnRect;
    private Rect2 _buyWingsBtnRect;

    private int _cachedGoScore = -1;
    private string _cachedGoScoreStr = string.Empty;
    private int _cachedGoCoins = -1;
    private string _cachedGoCoinsStr = string.Empty;
    private int _cachedGoStreak = -1;
    private string _cachedGoStreakStr = string.Empty;
    private int _cachedGoWings = -1;
    private string _cachedGoWingsStr = string.Empty;
    private int _cachedGoWallet = -1;
    private string _cachedGoWalletStr = string.Empty;

    public void SetMode(PauseGameOverMode mode)
    {
        _mode = mode;
        _pauseMenuIndex = 0;
    }

    public void Enter(UiContext context)
    {
        _pauseMenuIndex = 0;
    }

    public void Exit(UiContext context)
    {
    }

    public void Update(float delta, UiContext context)
    {
    }

    public void HandleInput(VirtualInputManager input, UiContext context)
    {
        if (_mode == PauseGameOverMode.Paused)
        {
            if (input.JustPressed(VirtualAction.Start))
            {
                context.OpenSettings?.Invoke();
                return;
            }

            if (input.JustPressed(VirtualAction.Pause))
            {
                context.ResumeGame?.Invoke();
                return;
            }

            if (input.JustPressed(VirtualAction.NavigateUp))
            {
                _pauseMenuIndex = (_pauseMenuIndex + 3) % 4;
            }
            else if (input.JustPressed(VirtualAction.NavigateDown))
            {
                _pauseMenuIndex = (_pauseMenuIndex + 1) % 4;
            }
            else if (input.JustPressed(VirtualAction.Confirm))
            {
                ExecutePauseSelection(context);
            }

            if (input.Pointer.JustPressed)
            {
                Vector2 m = input.Pointer.Position;
                if (_resumeBtnRect.HasPoint(m))
                {
                    context.ResumeGame?.Invoke();
                }
                else if (_restartPauseBtnRect.HasPoint(m))
                {
                    context.StartGame?.Invoke();
                }
                else if (_settingsPauseBtnRect.HasPoint(m))
                {
                    context.OpenSettings?.Invoke();
                }
                else if (_quitPauseBtnRect.HasPoint(m))
                {
                    context.OpenMenu?.Invoke();
                }
            }
        }
        else
        {
            if (input.JustPressed(VirtualAction.Start))
            {
                context.OpenSettings?.Invoke();
                return;
            }

            if (input.JustPressed(VirtualAction.Confirm))
            {
                context.StartGame?.Invoke();
                return;
            }

            if (input.JustPressed(VirtualAction.Cancel))
            {
                context.OpenMenu?.Invoke();
                return;
            }

            if (input.JustPressed(VirtualAction.ActionAuxiliary))
            {
                context.HandleWingsAction?.Invoke();
                return;
            }

            if (input.Pointer.JustPressed)
            {
                Vector2 m = input.Pointer.Position;
                if (_replayBtnRect.HasPoint(m))
                {
                    context.StartGame?.Invoke();
                }
                else if (_mainMenuBtnRect.HasPoint(m))
                {
                    context.OpenMenu?.Invoke();
                }
                else if (_buyWingsBtnRect.HasPoint(m))
                {
                    context.HandleWingsAction?.Invoke();
                }
            }
        }
    }

    private void ExecutePauseSelection(UiContext context)
    {
        switch (_pauseMenuIndex)
        {
            case 0:
                context.ResumeGame?.Invoke();
                break;
            case 1:
                context.StartGame?.Invoke();
                break;
            case 2:
                context.OpenSettings?.Invoke();
                break;
            case 3:
                context.OpenMenu?.Invoke();
                break;
        }
    }

    public void DrawSprites(CanvasItem canvas, UiContext context)
    {
        float vpW = context.ViewportSize.X;
        float vpH = context.ViewportSize.Y;
        float uiScale = context.UiScale;
        Rect2 safe = context.SafeRect;

        if (_mode == PauseGameOverMode.Paused)
        {
            canvas.DrawRect(new Rect2(0.0f, 0.0f, vpW, vpH), new Color(0.0f, 0.0f, 0.0f, 0.60f));
        }
        else
        {
            canvas.DrawRect(new Rect2(0.0f, 0.0f, vpW, vpH), new Color(0.0f, 0.0f, 0.0f, 0.50f));

            float boardScale = UiMetrics.Scale(vpW, vpH) * 2.85f;
            float boardW = 480.0f * boardScale;
            float boardH = 216.0f * boardScale;
            float boardX = (vpW - boardW) * 0.5f;
            float boardY = Mathf.Max(safe.Position.Y + 16.0f * uiScale, (vpH - (boardH + 110.0f * boardScale)) * 0.5f);

            Texture2D bgPopup = context.Assets.GetTexture("game_over_background.png", "menus/ui_sprite_sheet.kss");
            if (bgPopup != null)
            {
                canvas.DrawTextureRect(bgPopup, new Rect2(boardX, boardY, boardW, boardH), false);
            }

            SpriteFrameData reasonSpr = context.Assets.GetFrame("monkey_crashed_game_over_text.png", "menus/ui_sprite_sheet.kss");
            if (reasonSpr?.Texture != null)
            {
                Vector2 rSz = reasonSpr.DrawSize * boardScale;
                Vector2 rPos = new Vector2(boardX + 350.0f * boardScale - rSz.X * 0.5f, boardY + 68.0f * boardScale);
                canvas.DrawTextureRect(reasonSpr.Texture, new Rect2(rPos, rSz), false);
            }

            SpriteFrameData contSpr = context.Assets.GetFrame("continue_your_game_text.png", "menus/ui_sprite_sheet.kss");
            if (contSpr?.Texture != null)
            {
                Vector2 cSz = contSpr.DrawSize * boardScale;
                Vector2 cPos = new Vector2(boardX + 350.0f * boardScale - cSz.X * 0.5f, boardY + 110.0f * boardScale);
                canvas.DrawTextureRect(contSpr.Texture, new Rect2(cPos, cSz), false);
            }

            string wingsBtnFrame = context.Session.WingsCount > 0 ? "game_over_use_wings_btn.png" : "game_over_buy_wings_btn.png";
            Texture2D wingsActionSpr = context.Assets.GetTexture(wingsBtnFrame, "menus/ui_sprite_sheet.kss");
            if (wingsActionSpr != null)
            {
                float bwW = 110.0f * boardScale;
                float bwH = 50.0f * boardScale;
                _buyWingsBtnRect = new Rect2(boardX + 348.0f * boardScale, boardY + 138.0f * boardScale, bwW, bwH);
                bool canAffordOrUse = context.Session.WingsCount > 0 || context.Session.TotalCoins >= StoreCatalog.AngelWingsPrice;
                bool bwHov = _buyWingsBtnRect.HasPoint(context.PointerPosition);
                Color tint = !canAffordOrUse
                    ? new Color(0.55f, 0.55f, 0.55f, 0.85f)
                    : (bwHov ? new Color(1.15f, 1.15f, 1.15f) : Colors.White);
                canvas.DrawTextureRect(wingsActionSpr, _buyWingsBtnRect, false, tint);
            }

            float btnW = 146.0f * boardScale;
            float btnH = 62.0f * boardScale;
            float btnY = boardY + 232.0f * boardScale;

            _mainMenuBtnRect = new Rect2(boardX + 140.0f * boardScale - btnW * 0.5f, btnY, btnW, btnH);
            Texture2D menuSpr = context.Assets.GetTexture("main_menu_btn.png", "menus/ui_sprite_sheet.kss");
            if (menuSpr != null)
            {
                bool mHov = _mainMenuBtnRect.HasPoint(context.PointerPosition);
                canvas.DrawTextureRect(menuSpr, _mainMenuBtnRect, false, mHov ? new Color(1.15f, 1.15f, 1.15f) : Colors.White);
            }

            _replayBtnRect = new Rect2(boardX + 340.0f * boardScale - btnW * 0.5f, btnY, btnW, btnH);
            Texture2D repSpr = context.Assets.GetTexture("replay_btn.png", "menus/ui_sprite_sheet.kss");
            if (repSpr != null)
            {
                bool rHov = _replayBtnRect.HasPoint(context.PointerPosition);
                canvas.DrawTextureRect(repSpr, _replayBtnRect, false, rHov ? new Color(1.15f, 1.15f, 1.15f) : Colors.White);
            }

            Texture2D goCoinIcon = context.Assets.GetTexture("coin_sm.png", StoreCatalog.StoreSheet);
            if (goCoinIcon != null)
            {
                float iconSz = 42.0f * uiScale;
                canvas.DrawTextureRect(goCoinIcon, new Rect2(safe.Position.X, safe.Position.Y + 8.0f * uiScale, iconSz, iconSz), false);
            }
        }
    }

    public void DrawText(CanvasItem canvas, UiContext context)
    {
        float vpW = context.ViewportSize.X;
        float vpH = context.ViewportSize.Y;
        float uiScale = context.UiScale;
        Rect2 safe = context.SafeRect;

        Font hvdBig = context.Assets.GetFont("hvd_44");
        Font hvdMed = context.Assets.GetFont("hvd_25") ?? hvdBig;
        Font hvdSmall = context.Assets.GetFont("hvd_20") ?? hvdMed;
        Font tektonFont = context.Assets.GetFont("tekton_17") ?? hvdSmall;

        if (_mode == PauseGameOverMode.Paused)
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
            float startY = cy - 130.0f * uiScale;

            _resumeBtnRect = new Rect2(cx - btnW * 0.5f, startY, btnW, btnH);
            _restartPauseBtnRect = new Rect2(cx - btnW * 0.5f, startY + btnH + gap, btnW, btnH);
            _settingsPauseBtnRect = new Rect2(cx - btnW * 0.5f, startY + (btnH + gap) * 2.0f, btnW, btnH);
            _quitPauseBtnRect = new Rect2(cx - btnW * 0.5f, startY + (btnH + gap) * 3.0f, btnW, btnH);

            int btnFontSz = Mathf.Max(18, Mathf.RoundToInt(42.0f * uiScale));
            bool resumeHov = _resumeBtnRect.HasPoint(context.PointerPosition) || _pauseMenuIndex == 0;
            bool restartHov = _restartPauseBtnRect.HasPoint(context.PointerPosition) || _pauseMenuIndex == 1;
            bool settingsHov = _settingsPauseBtnRect.HasPoint(context.PointerPosition) || _pauseMenuIndex == 2;
            bool quitHov = _quitPauseBtnRect.HasPoint(context.PointerPosition) || _pauseMenuIndex == 3;

            string resumeLbl = GlyphDictionary.GetActionInstruction("RESUME", context.ActiveDevice, context.Config);
            string restartLbl = GlyphDictionary.GetActionInstruction("RESTART", context.ActiveDevice, context.Config);
            string settingsLbl = GlyphDictionary.GetActionInstruction("SETTINGS", context.ActiveDevice, context.Config);
            string quitLbl = GlyphDictionary.GetActionInstruction("MAIN_MENU", context.ActiveDevice, context.Config);

            UiDrawingUtils.DrawPauseButton(canvas, _resumeBtnRect, resumeLbl, resumeHov, hvdMed, btnFontSz, uiScale);
            UiDrawingUtils.DrawPauseButton(canvas, _restartPauseBtnRect, restartLbl, restartHov, hvdMed, btnFontSz, uiScale);
            UiDrawingUtils.DrawPauseButton(canvas, _settingsPauseBtnRect, settingsLbl, settingsHov, hvdMed, btnFontSz, uiScale);
            UiDrawingUtils.DrawPauseButton(canvas, _quitPauseBtnRect, quitLbl, quitHov, hvdMed, btnFontSz, uiScale);

            string pausedHint = GlyphDictionary.GetPausedPrompt(context.ActiveDevice, context.Config);
            int pHintFontSz = Mathf.Max(12, Mathf.RoundToInt(20.0f * uiScale));
            Vector2 phSz = tektonFont.GetStringSize(pausedHint, HorizontalAlignment.Left, -1.0f, pHintFontSz);
            float phY = safe.End.Y - 18.0f * uiScale;
            UiDrawingUtils.DrawShadowedString(canvas, tektonFont, new Vector2(cx - phSz.X * 0.5f, phY), pausedHint, pHintFontSz, Colors.White, new Vector2(1.5f, 1.5f) * uiScale, 0.75f);
        }
        else
        {
            float cx = vpW * 0.5f;
            float boardScale = UiMetrics.Scale(vpW, vpH) * 2.85f;
            float boardW = 480.0f * boardScale;
            float boardH = 216.0f * boardScale;
            float boardX = (vpW - boardW) * 0.5f;
            float boardY = Mathf.Max(safe.Position.Y + 16.0f * uiScale, (vpH - (boardH + 110.0f * boardScale)) * 0.5f);

            if (context.Session.Score != _cachedGoScore)
            {
                _cachedGoScore = context.Session.Score;
                _cachedGoScoreStr = _cachedGoScore.ToString();
            }
            if (context.Session.Coins != _cachedGoCoins)
            {
                _cachedGoCoins = context.Session.Coins;
                _cachedGoCoinsStr = _cachedGoCoins.ToString();
            }
            if (context.Session.LongestStreak != _cachedGoStreak)
            {
                _cachedGoStreak = context.Session.LongestStreak;
                _cachedGoStreakStr = $"x{_cachedGoStreak}";
            }
            if (context.Session.WingsCount != _cachedGoWings)
            {
                _cachedGoWings = context.Session.WingsCount;
                _cachedGoWingsStr = _cachedGoWings.ToString();
            }
            if (context.Session.TotalCoins != _cachedGoWallet)
            {
                _cachedGoWallet = context.Session.TotalCoins;
                _cachedGoWalletStr = _cachedGoWallet.ToString();
            }

            int scoreFontSz = Mathf.Max(16, Mathf.RoundToInt(22.0f * boardScale));
            int statFontSz = Mathf.Max(14, Mathf.RoundToInt(20.0f * boardScale));

            canvas.DrawString(hvdMed, new Vector2(boardX + 214.0f * boardScale, boardY + 53.0f * boardScale), _cachedGoScoreStr, HorizontalAlignment.Left, -1.0f, scoreFontSz, Colors.White);
            canvas.DrawString(hvdMed, new Vector2(boardX + 135.0f * boardScale, boardY + 91.0f * boardScale), context.Session.RankText, HorizontalAlignment.Left, -1.0f, statFontSz, Colors.White);
            canvas.DrawString(hvdMed, new Vector2(boardX + 135.0f * boardScale, boardY + 133.0f * boardScale), _cachedGoCoinsStr, HorizontalAlignment.Left, -1.0f, statFontSz, Colors.White);
            canvas.DrawString(hvdMed, new Vector2(boardX + 135.0f * boardScale, boardY + 175.0f * boardScale), _cachedGoStreakStr, HorizontalAlignment.Left, -1.0f, statFontSz, Colors.White);
            canvas.DrawString(hvdMed, new Vector2(boardX + 312.0f * boardScale, boardY + 168.0f * boardScale), _cachedGoWingsStr, HorizontalAlignment.Left, -1.0f, statFontSz, Colors.White);

            int walletStatSz = Mathf.Max(14, Mathf.RoundToInt(30.0f * uiScale));
            canvas.DrawString(hvdMed, new Vector2(safe.Position.X + 56.0f * uiScale, safe.Position.Y + 38.0f * uiScale), _cachedGoWalletStr, HorizontalAlignment.Left, -1.0f, walletStatSz, Colors.White);

            string footerHint = GlyphDictionary.GetGameOverPrompt(context.ActiveDevice, context.Config, context.Session.WingsCount, context.Session.TotalCoins, context.Session.HighScore);

            int footerFontSz = Mathf.Max(14, Mathf.RoundToInt(24.0f * uiScale));
            float footerY = Mathf.Min(safe.End.Y - 10.0f * uiScale, boardY + 322.0f * boardScale);
            Vector2 krSz = tektonFont.GetStringSize(footerHint, HorizontalAlignment.Left, -1.0f, footerFontSz);

            canvas.DrawString(tektonFont, new Vector2(cx - krSz.X * 0.5f + 1.5f * uiScale, footerY + 1.5f * uiScale), footerHint, HorizontalAlignment.Left, -1.0f, footerFontSz, new Color(0.0f, 0.0f, 0.0f, 0.75f));
            canvas.DrawString(tektonFont, new Vector2(cx - krSz.X * 0.5f, footerY), footerHint, HorizontalAlignment.Left, -1.0f, footerFontSz, Colors.White);
        }
    }
}
