using Godot;

namespace BabyMonkey;

public sealed class MainMenuScreen : IUiScreen
{
    private Rect2 _playBtnRect;
    private Rect2 _storeBtnRect;
    private Rect2 _settingsBtnRect;
    private Rect2 _keybindBtnRect;

    private int _cachedHighScore = -1;
    private int _cachedHighScoreFontSz = -1;
    private string _cachedHighScoreStr = string.Empty;
    private Vector2 _cachedHighScoreSz;

    private int _cachedMenuCoins = -1;
    private string _cachedMenuCoinsStr = string.Empty;
    private int _cachedMenuWings = -1;
    private string _cachedMenuWingsStr = string.Empty;

    private string _cachedBindText = string.Empty;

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

        if (input.JustPressed(VirtualAction.OpenSettings))
        {
            context.OpenSettings?.Invoke();
            return;
        }

        if (input.JustPressed(VirtualAction.ActionAuxiliary))
        {
            context.OpenStore?.Invoke();
            return;
        }

        if (input.Pointer.JustPressed)
        {
            Vector2 m = input.Pointer.Position;
            if (_playBtnRect.HasPoint(m))
            {
                context.StartGame?.Invoke();
            }
            else if (_storeBtnRect.HasPoint(m))
            {
                context.OpenStore?.Invoke();
            }
            else if (_settingsBtnRect.HasPoint(m))
            {
                context.OpenSettings?.Invoke();
            }
            else if (_keybindBtnRect.HasPoint(m))
            {
                context.StartKeyCapture?.Invoke();
            }
        }
    }

    public void DrawSprites(CanvasItem canvas, UiContext context)
    {
        float vpW = context.ViewportSize.X;
        float uiScale = context.UiScale;
        Rect2 safe = context.SafeRect;

        float cx = vpW * 0.5f;
        float playW = 360.0f * uiScale;
        float playH = 200.0f * uiScale;
        float playY = safe.Position.Y + 196.0f * uiScale;
        _playBtnRect = new Rect2(cx - playW * 0.5f, playY, playW, playH);

        Vector2 pointerPos = context.PointerPosition;
        bool playHov = _playBtnRect.HasPoint(pointerPos);
        Rect2 drawPlayRect = playHov
            ? new Rect2(_playBtnRect.Position - new Vector2(8.0f, 4.0f) * uiScale, _playBtnRect.Size + new Vector2(16.0f, 8.0f) * uiScale)
            : _playBtnRect;

        Texture2D playSpr = context.Assets.GetTexture("play_btn.png", "menus/ui_sprite_sheet.kss");
        if (playSpr != null)
        {
            canvas.DrawTextureRect(playSpr, drawPlayRect, false, playHov ? new Color(1.08f, 1.08f, 1.08f) : Colors.White);
        }

        float storeW = 148.0f * uiScale;
        float storeH = 150.0f * uiScale;
        float storeX = _playBtnRect.End.X + 36.0f * uiScale;
        float storeY = playY + (playH - storeH) * 0.5f;
        _storeBtnRect = new Rect2(storeX, storeY, storeW, storeH);
        bool storeHov = _storeBtnRect.HasPoint(pointerPos);
        Rect2 drawStoreRect = storeHov
            ? new Rect2(_storeBtnRect.Position - new Vector2(5.0f, 5.0f) * uiScale, _storeBtnRect.Size + new Vector2(10.0f, 10.0f) * uiScale)
            : _storeBtnRect;

        Texture2D storeSpr = context.Assets.GetTexture("store_btn.png", "menus/ui_sprite_sheet.kss");
        if (storeSpr != null)
        {
            canvas.DrawTextureRect(storeSpr, drawStoreRect, false, storeHov ? new Color(1.1f, 1.1f, 1.1f) : Colors.White);
        }

        float settingsX = _playBtnRect.Position.X - storeW - 36.0f * uiScale;
        _settingsBtnRect = new Rect2(settingsX, storeY, storeW, storeH);
        bool settingsHov = _settingsBtnRect.HasPoint(pointerPos);
        Rect2 drawSettingsRect = settingsHov
            ? new Rect2(_settingsBtnRect.Position - new Vector2(5.0f, 5.0f) * uiScale, _settingsBtnRect.Size + new Vector2(10.0f, 10.0f) * uiScale)
            : _settingsBtnRect;

        Texture2D settingsSpr = context.Assets.GetTexture("options_btn.png", "menus/ui_sprite_sheet.kss");
        if (settingsSpr != null)
        {
            canvas.DrawTextureRect(settingsSpr, drawSettingsRect, false, settingsHov ? new Color(1.1f, 1.1f, 1.1f) : Colors.White);
        }

        Texture2D coinIcon = context.Assets.GetTexture("coin_sm.png", StoreCatalog.StoreSheet);
        if (coinIcon != null)
        {
            float iconSz = 42.0f * uiScale;
            canvas.DrawTextureRect(coinIcon, new Rect2(safe.Position.X, safe.Position.Y + 8.0f * uiScale, iconSz, iconSz), false);
        }

        Texture2D wingIcon = context.Assets.GetTexture("angel_wings_inventory_icon.png", StoreCatalog.StoreSheet);
        if (wingIcon != null)
        {
            float wingW = 48.0f * uiScale;
            float wingH = 42.0f * uiScale;
            canvas.DrawTextureRect(wingIcon, new Rect2(safe.Position.X, safe.Position.Y + 58.0f * uiScale, wingW, wingH), false);
        }
    }

    public void DrawText(CanvasItem canvas, UiContext context)
    {
        float vpW = context.ViewportSize.X;
        float uiScale = context.UiScale;
        Rect2 safe = context.SafeRect;

        Font hvdBig = context.Assets.GetFont("hvd_44");
        Font hvdMed = context.Assets.GetFont("hvd_25") ?? hvdBig;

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

        if (context.Session.HighScore > 0)
        {
            int hsFontSz = Mathf.Max(14, Mathf.RoundToInt(30.0f * uiScale));
            if (context.Session.HighScore != _cachedHighScore || hsFontSz != _cachedHighScoreFontSz)
            {
                _cachedHighScore = context.Session.HighScore;
                _cachedHighScoreFontSz = hsFontSz;
                _cachedHighScoreStr = $"{GlyphDictionary.GetStatLabel("BEST")}{_cachedHighScore}";
                _cachedHighScoreSz = hvdMed.GetStringSize(_cachedHighScoreStr, HorizontalAlignment.Left, -1.0f, hsFontSz);
            }
            canvas.DrawString(hvdMed, new Vector2(safe.End.X - _cachedHighScoreSz.X, safe.Position.Y + 36.0f * uiScale), _cachedHighScoreStr, HorizontalAlignment.Left, -1.0f, hsFontSz, Colors.White);
        }

        if (context.Session.TotalCoins != _cachedMenuCoins)
        {
            _cachedMenuCoins = context.Session.TotalCoins;
            _cachedMenuCoinsStr = _cachedMenuCoins.ToString();
        }
        if (context.Session.WingsCount != _cachedMenuWings)
        {
            _cachedMenuWings = context.Session.WingsCount;
            _cachedMenuWingsStr = _cachedMenuWings.ToString();
        }

        int menuStatSz = Mathf.Max(14, Mathf.RoundToInt(30.0f * uiScale));
        canvas.DrawString(hvdMed, new Vector2(safe.Position.X + 56.0f * uiScale, safe.Position.Y + 38.0f * uiScale), _cachedMenuCoinsStr, HorizontalAlignment.Left, -1.0f, menuStatSz, Colors.White);
        canvas.DrawString(hvdMed, new Vector2(safe.Position.X + 56.0f * uiScale, safe.Position.Y + 88.0f * uiScale), _cachedMenuWingsStr, HorizontalAlignment.Left, -1.0f, menuStatSz, Colors.White);

        int storeLblSz = Mathf.Max(14, Mathf.RoundToInt(28.0f * uiScale));
        string storeTitle = GlyphDictionary.GetTitle("STORE");
        Vector2 stSz = hvdBig.GetStringSize(storeTitle, HorizontalAlignment.Left, -1.0f, storeLblSz);
        UiDrawingUtils.DrawShadowedString(canvas, hvdBig, new Vector2(_storeBtnRect.Position.X + (_storeBtnRect.Size.X - stSz.X) * 0.5f, _storeBtnRect.End.Y + 32.0f * uiScale), storeTitle, storeLblSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale, 0.65f);

        string settingsTitle = GlyphDictionary.GetTitle("SETTINGS");
        Vector2 optSz = hvdBig.GetStringSize(settingsTitle, HorizontalAlignment.Left, -1.0f, storeLblSz);
        UiDrawingUtils.DrawShadowedString(canvas, hvdBig, new Vector2(_settingsBtnRect.Position.X + (_settingsBtnRect.Size.X - optSz.X) * 0.5f, _settingsBtnRect.End.Y + 32.0f * uiScale), settingsTitle, storeLblSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale, 0.65f);

        _cachedBindText = GlyphDictionary.GetActionInstruction("JUMP_BIND", context.ActiveDevice, context.Config);

        int bindFontSz = Mathf.Max(16, Mathf.RoundToInt(28.0f * uiScale));
        Vector2 bSz = hvdBig.GetStringSize(_cachedBindText, HorizontalAlignment.Left, -1.0f, bindFontSz);
        float btnW = Mathf.Max(430.0f * uiScale, bSz.X + 76.0f * uiScale);
        float btnH = 62.0f * uiScale;
        float hintY = safe.End.Y - 14.0f * uiScale;
        float btnY = hintY - 46.0f * uiScale - btnH;
        _keybindBtnRect = new Rect2(cx - btnW * 0.5f, btnY, btnW, btnH);

        bool keyHov = _keybindBtnRect.HasPoint(context.PointerPosition);
        Color btnBg = keyHov ? new Color(0.52f, 0.28f, 0.06f, 0.96f) : new Color(0.42f, 0.22f, 0.05f, 0.94f);
        Color btnBorder = keyHov ? Colors.Yellow : Colors.Gold;
        Color textCol = Colors.White;

        UiDrawingUtils.DrawCartoonButton(canvas, _keybindBtnRect, _cachedBindText, keyHov, hvdBig, bindFontSz, uiScale, btnBg, btnBorder, textCol);

        string hintText = GlyphDictionary.GetMenuPrompt(context.ActiveDevice, context.Config);
        int hintFontSz = Mathf.Max(12, Mathf.RoundToInt(17.0f * uiScale));
        Vector2 hSz = hvdBig.GetStringSize(hintText, HorizontalAlignment.Left, -1.0f, hintFontSz);
        UiDrawingUtils.DrawShadowedString(canvas, hvdBig, new Vector2(cx - hSz.X * 0.5f, hintY), hintText, hintFontSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale, 0.72f);
    }
}
