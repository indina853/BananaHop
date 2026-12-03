using Godot;

namespace BabyMonkey;

public enum SettingsView
{
    Original,
    Graphics
}

public sealed class SettingsScreen : IUiScreen
{
    private static readonly string[] SettingsRowLabels =
    {
        "Display Mode",
        "Resolution",
        "Frame Rate Limit",
        "VSync",
        "Graphics Tier",
        "Particles",
        "Parallax Layers",
        "Texture Filter",
        "Telemetry Overlay"
    };

    private SettingsView _view = SettingsView.Original;
    private int _origSettingsSelectedIndex;
    private int _settingsSelectedIndex;

    private Rect2 _origSettingsHelpRect;
    private Rect2 _origSettingsSoundRect;
    private Rect2 _origSettingsCreditsRect;
    private Rect2 _origSettingsGraphicsRect;
    private Rect2 _origSettingsBackRect;

    private Rect2 _settingsExitBtnRect;
    private readonly Rect2[] _settingsRowRects = new Rect2[SettingsRowLabels.Length];
    private readonly Rect2[] _settingsLeftRects = new Rect2[SettingsRowLabels.Length];
    private readonly Rect2[] _settingsRightRects = new Rect2[SettingsRowLabels.Length];

    public void SetView(SettingsView view)
    {
        _view = view;
    }

    public void Enter(UiContext context)
    {
        _origSettingsSelectedIndex = 0;
        _settingsSelectedIndex = 0;
    }

    public void Exit(UiContext context)
    {
        context.Config?.Save();
    }

    public void Update(float delta, UiContext context)
    {
    }

    public void HandleInput(VirtualInputManager input, UiContext context)
    {
        if (_view == SettingsView.Original)
        {
            HandleOriginalInput(input, context);
        }
        else
        {
            HandleGraphicsInput(input, context);
        }
    }

    private void HandleOriginalInput(VirtualInputManager input, UiContext context)
    {
        if (input.JustPressed(VirtualAction.Cancel) || input.JustPressed(VirtualAction.OpenSettings))
        {
            context.OpenMenu?.Invoke();
            return;
        }

        if (input.JustPressed(VirtualAction.NavigateLeft))
        {
            _origSettingsSelectedIndex = (_origSettingsSelectedIndex + 4) % 5;
        }
        else if (input.JustPressed(VirtualAction.NavigateRight))
        {
            _origSettingsSelectedIndex = (_origSettingsSelectedIndex + 1) % 5;
        }
        else if (input.JustPressed(VirtualAction.Confirm))
        {
            ExecuteOriginalSelection(context);
        }

        if (input.Pointer.JustPressed)
        {
            Vector2 m = input.Pointer.Position;
            if (_origSettingsBackRect.HasPoint(m))
            {
                context.OpenMenu?.Invoke();
            }
            else if (_origSettingsHelpRect.HasPoint(m))
            {
                context.OpenHelp?.Invoke();
            }
            else if (_origSettingsSoundRect.HasPoint(m))
            {
                context.ToggleSoundMuted?.Invoke();
            }
            else if (_origSettingsCreditsRect.HasPoint(m))
            {
                context.OpenCredits?.Invoke();
            }
            else if (_origSettingsGraphicsRect.HasPoint(m))
            {
                _view = SettingsView.Graphics;
            }
        }
    }

    private void ExecuteOriginalSelection(UiContext context)
    {
        switch (_origSettingsSelectedIndex)
        {
            case 0:
                context.OpenHelp?.Invoke();
                break;
            case 1:
                context.ToggleSoundMuted?.Invoke();
                break;
            case 2:
                context.OpenCredits?.Invoke();
                break;
            case 3:
                _view = SettingsView.Graphics;
                break;
            case 4:
                context.OpenMenu?.Invoke();
                break;
        }
    }

    private void HandleGraphicsInput(VirtualInputManager input, UiContext context)
    {
        if (input.JustPressed(VirtualAction.Cancel) || input.JustPressed(VirtualAction.OpenSettings))
        {
            _view = SettingsView.Original;
            return;
        }

        if (input.JustPressed(VirtualAction.NavigateUp))
        {
            _settingsSelectedIndex = (_settingsSelectedIndex + SettingsRowLabels.Length - 1) % SettingsRowLabels.Length;
        }
        else if (input.JustPressed(VirtualAction.NavigateDown))
        {
            _settingsSelectedIndex = (_settingsSelectedIndex + 1) % SettingsRowLabels.Length;
        }
        else if (input.JustPressed(VirtualAction.NavigateLeft))
        {
            AdjustRow(context, _settingsSelectedIndex, -1);
        }
        else if (input.JustPressed(VirtualAction.NavigateRight) || input.JustPressed(VirtualAction.Confirm))
        {
            AdjustRow(context, _settingsSelectedIndex, 1);
        }

        if (input.Pointer.JustPressed)
        {
            Vector2 m = input.Pointer.Position;
            if (_settingsExitBtnRect.HasPoint(m))
            {
                _view = SettingsView.Original;
                return;
            }

            for (int i = 0; i < SettingsRowLabels.Length; i++)
            {
                if (_settingsLeftRects[i].HasPoint(m))
                {
                    _settingsSelectedIndex = i;
                    AdjustRow(context, i, -1);
                    break;
                }
                if (_settingsRightRects[i].HasPoint(m) || _settingsRowRects[i].HasPoint(m))
                {
                    _settingsSelectedIndex = i;
                    AdjustRow(context, i, 1);
                    break;
                }
            }
        }
    }

    private void AdjustRow(UiContext context, int rowIndex, int delta)
    {
        if (context.Config == null)
        {
            return;
        }

        switch (rowIndex)
        {
            case 0:
                context.Config.CycleDisplayMode(delta);
                break;
            case 1:
                context.Config.CycleResolution(delta);
                break;
            case 2:
                context.Config.CycleFrameRateLimit(delta);
                break;
            case 3:
                context.Config.VSyncEnabled = !context.Config.VSyncEnabled;
                break;
            case 4:
                context.Config.CycleGraphicsTier(delta);
                break;
            case 5:
                context.Config.ParticlesEnabled = !context.Config.ParticlesEnabled;
                break;
            case 6:
                context.Config.FullParallax = !context.Config.FullParallax;
                break;
            case 7:
                context.Config.CycleTextureFilter(delta);
                break;
            case 8:
                context.Config.ShowTelemetryOverlay = !context.Config.ShowTelemetryOverlay;
                break;
        }
        context.Config.Save();
    }

    private string GetValueLabel(UiContext context, int rowIndex)
    {
        if (context.Config == null)
        {
            return string.Empty;
        }

        return rowIndex switch
        {
            0 => context.Config.GetDisplayModeLabel(),
            1 => context.Config.GetResolutionLabel(),
            2 => context.Config.GetFrameRateLabel(),
            3 => context.Config.VSyncEnabled ? "On" : "Off",
            4 => context.Config.GraphicsTier.ToString(),
            5 => context.Config.ParticlesEnabled ? "On" : "Off",
            6 => context.Config.FullParallax ? "Full" : "Simple",
            7 => context.Config.GetTextureFilterLabel(),
            8 => context.Config.ShowTelemetryOverlay ? "Visible" : "Hidden",
            _ => string.Empty
        };
    }

    public void DrawSprites(CanvasItem canvas, UiContext context)
    {
        if (_view == SettingsView.Original)
        {
            DrawOriginalSprites(canvas, context);
        }
        else
        {
            DrawGraphicsSprites(canvas, context);
        }
    }

    public void DrawText(CanvasItem canvas, UiContext context)
    {
        if (_view == SettingsView.Original)
        {
            DrawOriginalText(canvas, context);
        }
        else
        {
            DrawGraphicsText(canvas, context);
        }
    }

    private void DrawOriginalSprites(CanvasItem canvas, UiContext context)
    {
        float vpW = context.ViewportSize.X;
        float vpH = context.ViewportSize.Y;
        float uiScale = context.UiScale;
        Rect2 safe = context.SafeRect;

        canvas.DrawRect(new Rect2(0.0f, 0.0f, vpW, vpH), new Color(0.0f, 0.0f, 0.0f, 0.65f));

        float panelScale = UiMetrics.Scale(vpW, vpH) * 3.5f;
        float panelW = 300.0f * panelScale;
        float panelH = 216.0f * panelScale;
        float panelX = (vpW - panelW) * 0.5f;
        float panelY = Mathf.Max(safe.Position.Y + 24.0f * uiScale, (vpH - panelH) * 0.5f - 8.0f * uiScale);

        Texture2D bgSpr = context.Assets.GetTexture("store_background.png", StoreCatalog.StoreSheet);
        if (bgSpr != null)
        {
            canvas.DrawTextureRect(bgSpr, new Rect2(panelX, panelY, panelW, panelH), false);
        }

        float centerX = panelX + panelW * 0.5f;
        float iconSz = 56.0f * panelScale;
        float iconGap = 24.0f * panelScale;
        float rowY = panelY + 56.0f * panelScale;

        _origSettingsHelpRect = new Rect2(centerX - iconSz * 1.5f - iconGap, rowY, iconSz, iconSz);
        _origSettingsSoundRect = new Rect2(centerX - iconSz * 0.5f, rowY, iconSz, iconSz);
        _origSettingsCreditsRect = new Rect2(centerX + iconSz * 0.5f + iconGap, rowY, iconSz, iconSz);

        bool helpActive = _origSettingsHelpRect.HasPoint(context.PointerPosition) || _origSettingsSelectedIndex == 0;
        bool soundActive = _origSettingsSoundRect.HasPoint(context.PointerPosition) || _origSettingsSelectedIndex == 1;
        bool creditsActive = _origSettingsCreditsRect.HasPoint(context.PointerPosition) || _origSettingsSelectedIndex == 2;

        Texture2D helpSpr = context.Assets.GetTexture("help_btn.png", "menus/ui_sprite_sheet.kss");
        if (helpSpr != null)
        {
            Rect2 r = helpActive ? new Rect2(_origSettingsHelpRect.Position - new Vector2(3.0f, 3.0f) * uiScale, _origSettingsHelpRect.Size + new Vector2(6.0f, 6.0f) * uiScale) : _origSettingsHelpRect;
            canvas.DrawTextureRect(helpSpr, r, false, helpActive ? new Color(1.12f, 1.12f, 1.12f) : Colors.White);
        }

        string soundFrame = (context.Config != null && context.Config.SoundMuted) ? "sound_off_btn.png" : "sound_btn.png";
        Texture2D soundSpr = context.Assets.GetTexture(soundFrame, "menus/ui_sprite_sheet.kss");
        if (soundSpr != null)
        {
            Rect2 r = soundActive ? new Rect2(_origSettingsSoundRect.Position - new Vector2(3.0f, 3.0f) * uiScale, _origSettingsSoundRect.Size + new Vector2(6.0f, 6.0f) * uiScale) : _origSettingsSoundRect;
            canvas.DrawTextureRect(soundSpr, r, false, soundActive ? new Color(1.12f, 1.12f, 1.12f) : Colors.White);
        }

        Texture2D infoSpr = context.Assets.GetTexture("info_btn.png", "menus/ui_sprite_sheet.kss");
        if (infoSpr != null)
        {
            Rect2 r = creditsActive ? new Rect2(_origSettingsCreditsRect.Position - new Vector2(3.0f, 3.0f) * uiScale, _origSettingsCreditsRect.Size + new Vector2(6.0f, 6.0f) * uiScale) : _origSettingsCreditsRect;
            canvas.DrawTextureRect(infoSpr, r, false, creditsActive ? new Color(1.12f, 1.12f, 1.12f) : Colors.White);
        }

        float gfxW = 196.0f * panelScale;
        float gfxH = 28.0f * panelScale;
        _origSettingsGraphicsRect = new Rect2(centerX - gfxW * 0.5f, panelY + 146.0f * panelScale, gfxW, gfxH);

        float backSz = 38.0f * panelScale;
        _origSettingsBackRect = new Rect2(panelX + 14.0f * panelScale, panelY + panelH - backSz - 12.0f * panelScale, backSz, backSz);
        bool backActive = _origSettingsBackRect.HasPoint(context.PointerPosition) || _origSettingsSelectedIndex == 4;
        Texture2D backSpr = context.Assets.GetTexture("back_btn.png", "menus/ui_sprite_sheet.kss");
        if (backSpr != null)
        {
            Rect2 r = backActive ? new Rect2(_origSettingsBackRect.Position - new Vector2(2.0f, 2.0f) * uiScale, _origSettingsBackRect.Size + new Vector2(4.0f, 4.0f) * uiScale) : _origSettingsBackRect;
            canvas.DrawTextureRect(backSpr, r, false, backActive ? new Color(1.12f, 1.12f, 1.12f) : Colors.White);
        }
    }

    private void DrawOriginalText(CanvasItem canvas, UiContext context)
    {
        float vpW = context.ViewportSize.X;
        float vpH = context.ViewportSize.Y;
        float uiScale = context.UiScale;
        Rect2 safe = context.SafeRect;

        Font hvdBig = context.Assets.GetFont("hvd_44");

        float panelScale = UiMetrics.Scale(vpW, vpH) * 3.5f;
        float panelW = 300.0f * panelScale;
        float panelH = 216.0f * panelScale;
        float panelX = (vpW - panelW) * 0.5f;
        float panelY = Mathf.Max(safe.Position.Y + 24.0f * uiScale, (vpH - panelH) * 0.5f - 8.0f * uiScale);
        float centerX = panelX + panelW * 0.5f;

        int titleSz = Mathf.Max(18, Mathf.RoundToInt(18.0f * panelScale));
        string title = GlyphDictionary.GetTitle("SETTINGS");
        Vector2 tSz = hvdBig.GetStringSize(title, HorizontalAlignment.Left, -1.0f, titleSz);
        UiDrawingUtils.DrawShadowedString(canvas, hvdBig, new Vector2(centerX - tSz.X * 0.5f, panelY + 38.0f * panelScale), title, titleSz, Colors.White, new Vector2(2.5f, 2.5f) * uiScale);

        int iconLblSz = Mathf.Max(12, Mathf.RoundToInt(10.0f * panelScale));
        string soundLbl = (context.Config != null && context.Config.SoundMuted) ? "SOUND: OFF" : "SOUND: ON";

        string helpTitle = GlyphDictionary.GetTitle("HELP");
        Vector2 hSz = hvdBig.GetStringSize(helpTitle, HorizontalAlignment.Left, -1.0f, iconLblSz);
        UiDrawingUtils.DrawShadowedString(canvas, hvdBig, new Vector2(_origSettingsHelpRect.Position.X + (_origSettingsHelpRect.Size.X - hSz.X) * 0.5f, _origSettingsHelpRect.End.Y + 14.0f * panelScale), helpTitle, iconLblSz, _origSettingsSelectedIndex == 0 ? new Color(1.15f, 1.15f, 0.85f) : Colors.White, new Vector2(1.5f, 1.5f) * uiScale);

        Vector2 sSz = hvdBig.GetStringSize(soundLbl, HorizontalAlignment.Left, -1.0f, iconLblSz);
        UiDrawingUtils.DrawShadowedString(canvas, hvdBig, new Vector2(_origSettingsSoundRect.Position.X + (_origSettingsSoundRect.Size.X - sSz.X) * 0.5f, _origSettingsSoundRect.End.Y + 14.0f * panelScale), soundLbl, iconLblSz, _origSettingsSelectedIndex == 1 ? new Color(1.15f, 1.15f, 0.85f) : Colors.White, new Vector2(1.5f, 1.5f) * uiScale);

        string creditsTitle = GlyphDictionary.GetTitle("CREDITS");
        Vector2 cSz = hvdBig.GetStringSize(creditsTitle, HorizontalAlignment.Left, -1.0f, iconLblSz);
        UiDrawingUtils.DrawShadowedString(canvas, hvdBig, new Vector2(_origSettingsCreditsRect.Position.X + (_origSettingsCreditsRect.Size.X - cSz.X) * 0.5f, _origSettingsCreditsRect.End.Y + 14.0f * panelScale), creditsTitle, iconLblSz, _origSettingsSelectedIndex == 2 ? new Color(1.15f, 1.15f, 0.85f) : Colors.White, new Vector2(1.5f, 1.5f) * uiScale);

        bool gfxActive = _origSettingsGraphicsRect.HasPoint(context.PointerPosition) || _origSettingsSelectedIndex == 3;
        Color gfxFill = gfxActive ? new Color(0.52f, 0.28f, 0.06f, 0.96f) : new Color(0.40f, 0.21f, 0.05f, 0.94f);
        Color gfxBorder = gfxActive ? Colors.Yellow : Colors.Gold;
        Color gfxTextCol = gfxActive ? new Color(1.15f, 1.15f, 0.88f) : Colors.White;
        int gfxFontSz = Mathf.Max(14, Mathf.RoundToInt(11.5f * panelScale));
        string gfxLabel = GlyphDictionary.GetTitle("GRAPHICS");
        UiDrawingUtils.DrawCartoonButton(canvas, _origSettingsGraphicsRect, gfxLabel, gfxActive, hvdBig, gfxFontSz, uiScale, gfxFill, gfxBorder, gfxTextCol);

        int baseHintSz = Mathf.Max(14, Mathf.RoundToInt(22.0f * uiScale));
        string hint = GlyphDictionary.GetSettingsPrompt(context.ActiveDevice, context.Config);
        int hintSz = UiDrawingUtils.FitFontSize(hvdBig, hint, baseHintSz, safe.Size.X - 24.0f * uiScale, 12);
        Vector2 hintVec = hvdBig.GetStringSize(hint, HorizontalAlignment.Left, -1.0f, hintSz);
        float footerY = Mathf.Min(safe.End.Y - 12.0f * uiScale, panelY + panelH + 40.0f * uiScale);
        UiDrawingUtils.DrawShadowedString(canvas, hvdBig, new Vector2(centerX - hintVec.X * 0.5f, footerY), hint, hintSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale, 0.72f);
    }

    private void DrawGraphicsSprites(CanvasItem canvas, UiContext context)
    {
        float vpW = context.ViewportSize.X;
        float vpH = context.ViewportSize.Y;
        float uiScale = context.UiScale;
        Rect2 safe = context.SafeRect;

        canvas.DrawRect(new Rect2(0.0f, 0.0f, vpW, vpH), new Color(0.0f, 0.0f, 0.0f, 0.68f));

        float panelScale = UiMetrics.Scale(vpW, vpH) * 3.6f;
        float panelW = 356.0f * panelScale;
        float panelH = 256.0f * panelScale;
        float panelX = (vpW - panelW) * 0.5f;
        float panelY = Mathf.Max(safe.Position.Y + 24.0f * uiScale, (vpH - panelH) * 0.5f - 8.0f * uiScale);

        Texture2D bgSpr = context.Assets.GetTexture("store_background.png", StoreCatalog.StoreSheet);
        if (bgSpr != null)
        {
            canvas.DrawTextureRect(bgSpr, new Rect2(panelX, panelY, panelW, panelH), false);
        }

        float exitW = 46.0f * panelScale;
        float exitH = 20.0f * panelScale;
        _settingsExitBtnRect = new Rect2(panelX + panelW - exitW - 12.0f * panelScale, panelY + 10.0f * panelScale, exitW, exitH);
        Texture2D exitSpr = context.Assets.GetTexture("exit_btn.png", StoreCatalog.StoreSheet);
        if (exitSpr != null)
        {
            Color eTint = _settingsExitBtnRect.HasPoint(context.PointerPosition) ? new Color(1.1f, 1.1f, 1.1f) : Colors.White;
            canvas.DrawTextureRect(exitSpr, _settingsExitBtnRect, false, eTint);
        }

        Texture2D leftSpr = context.Assets.GetTexture("arrow_left.png", StoreCatalog.StoreSheet);
        Texture2D rightSpr = context.Assets.GetTexture("arrow_right.png", StoreCatalog.StoreSheet);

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

            bool hovered = rowRect.HasPoint(context.PointerPosition);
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
                Color lTint = lRect.HasPoint(context.PointerPosition) ? new Color(1.15f, 1.15f, 1.15f) : Colors.White;
                canvas.DrawTextureRect(leftSpr, lRect, false, lTint);
            }
            if (rightSpr != null)
            {
                Color rTint = rRect.HasPoint(context.PointerPosition) ? new Color(1.15f, 1.15f, 1.15f) : Colors.White;
                canvas.DrawTextureRect(rightSpr, rRect, false, rTint);
            }
        }
    }

    private void DrawGraphicsText(CanvasItem canvas, UiContext context)
    {
        float vpW = context.ViewportSize.X;
        float vpH = context.ViewportSize.Y;
        float uiScale = context.UiScale;
        Rect2 safe = context.SafeRect;

        Font hvdBig = context.Assets.GetFont("hvd_44");

        float panelScale = UiMetrics.Scale(vpW, vpH) * 3.6f;
        float panelW = 356.0f * panelScale;
        float panelH = 256.0f * panelScale;
        float panelX = (vpW - panelW) * 0.5f;
        float panelY = Mathf.Max(safe.Position.Y + 24.0f * uiScale, (vpH - panelH) * 0.5f - 8.0f * uiScale);

        float centerX = panelX + panelW * 0.5f;
        int titleFontSz = Mathf.Max(16, Mathf.RoundToInt(15.0f * panelScale));
        string title = GlyphDictionary.GetTitle("GRAPHICS");
        Vector2 titleSz = hvdBig.GetStringSize(title, HorizontalAlignment.Left, -1.0f, titleFontSz);
        UiDrawingUtils.DrawShadowedString(canvas, hvdBig, new Vector2(centerX - titleSz.X * 0.5f, panelY + 32.0f * panelScale), title, titleFontSz, Colors.White, new Vector2(2.2f, 2.2f) * uiScale);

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
            bool active = _settingsSelectedIndex == i || _settingsRowRects[i].HasPoint(context.PointerPosition);
            Color rowColor = active ? new Color(1.16f, 1.16f, 0.88f) : Colors.White;

            string labelText = SettingsRowLabels[i];
            int labelFontSz = UiDrawingUtils.FitFontSize(hvdBig, labelText, baseRowFontSz, labelMaxW, 10);
            Vector2 lSz = hvdBig.GetStringSize(labelText, HorizontalAlignment.Left, -1.0f, labelFontSz);
            float labelY = ry + ((rowH - 2.0f * panelScale) + lSz.Y * 0.56f) * 0.5f;
            UiDrawingUtils.DrawShadowedString(canvas, hvdBig, new Vector2(rowX + 8.0f * panelScale, labelY), labelText, labelFontSz, rowColor, shadowOff, 0.72f);

            string valText = GetValueLabel(context, i);
            int valFontSz = UiDrawingUtils.FitFontSize(hvdBig, valText, baseRowFontSz, valMaxW, 10);
            Vector2 valSz = hvdBig.GetStringSize(valText, HorizontalAlignment.Left, -1.0f, valFontSz);
            float valY = ry + ((rowH - 2.0f * panelScale) + valSz.Y * 0.56f) * 0.5f;
            UiDrawingUtils.DrawShadowedString(canvas, hvdBig, new Vector2(valCenterX - valSz.X * 0.5f, valY), valText, valFontSz, rowColor, shadowOff, 0.72f);
        }

        int footerFontSz = Mathf.Max(14, Mathf.RoundToInt(22.0f * uiScale));
        float footerY = Mathf.Min(safe.End.Y - 10.0f * uiScale, panelY + panelH + 34.0f * uiScale);
        string settingsHint = GlyphDictionary.GetGraphicsPrompt(context.ActiveDevice, context.Config);
        Vector2 shSz = hvdBig.GetStringSize(settingsHint, HorizontalAlignment.Left, -1.0f, footerFontSz);
        UiDrawingUtils.DrawShadowedString(canvas, hvdBig, new Vector2(centerX - shSz.X * 0.5f, footerY), settingsHint, footerFontSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale, 0.72f);
    }
}
