using Godot;

namespace BabyMonkey;

public enum HelpCreditsMode
{
    Help,
    Credits
}

public sealed class HelpCreditsScreen : IUiScreen
{
    private static readonly string[] HelpPageFrames =
    {
        "help_monkey_jump.png",
        "help_pig_jump.png",
        "help_super_jump.png"
    };

    private HelpCreditsMode _mode = HelpCreditsMode.Help;
    private int _helpPageIndex;

    private Rect2 _helpLeftBtnRect;
    private Rect2 _helpRightBtnRect;
    private Rect2 _helpTutorialBtnRect;
    private Rect2 _helpBackBtnRect;
    private Rect2 _creditsBackBtnRect;

    public void SetMode(HelpCreditsMode mode)
    {
        _mode = mode;
        if (mode == HelpCreditsMode.Help)
        {
            _helpPageIndex = 0;
        }
    }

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
        if (_mode == HelpCreditsMode.Help)
        {
            if (input.JustPressed(VirtualAction.Cancel) || input.JustPressed(VirtualAction.Confirm) || input.JustPressed(VirtualAction.OpenSettings))
            {
                context.OpenSettings?.Invoke();
                return;
            }

            if (input.JustPressed(VirtualAction.NavigateLeft))
            {
                _helpPageIndex = (_helpPageIndex + HelpPageFrames.Length - 1) % HelpPageFrames.Length;
            }
            else if (input.JustPressed(VirtualAction.NavigateRight))
            {
                _helpPageIndex = (_helpPageIndex + 1) % HelpPageFrames.Length;
            }
            else if (input.JustPressed(VirtualAction.ActionAuxiliary))
            {
                context.ToggleTutorial?.Invoke();
            }

            if (input.Pointer.JustPressed)
            {
                Vector2 m = input.Pointer.Position;
                if (_helpBackBtnRect.HasPoint(m))
                {
                    context.OpenSettings?.Invoke();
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
                    context.ToggleTutorial?.Invoke();
                }
            }
        }
        else
        {
            if (input.JustPressed(VirtualAction.Cancel) || input.JustPressed(VirtualAction.Confirm) || input.JustPressed(VirtualAction.OpenSettings))
            {
                context.OpenSettings?.Invoke();
                return;
            }

            if (input.Pointer.JustPressed)
            {
                Vector2 m = input.Pointer.Position;
                if (_creditsBackBtnRect.HasPoint(m))
                {
                    context.OpenSettings?.Invoke();
                }
            }
        }
    }

    public void DrawSprites(CanvasItem canvas, UiContext context)
    {
        float vpW = context.ViewportSize.X;
        float vpH = context.ViewportSize.Y;
        float uiScale = context.UiScale;
        Rect2 safe = context.SafeRect;

        canvas.DrawRect(new Rect2(0.0f, 0.0f, vpW, vpH), new Color(0.0f, 0.0f, 0.0f, 0.68f));

        float panelScale = UiMetrics.Scale(vpW, vpH) * 3.5f;
        float panelW = 300.0f * panelScale;
        float panelH = 216.0f * panelScale;
        float panelX = (vpW - panelW) * 0.5f;
        float panelY = Mathf.Max(safe.Position.Y + 24.0f * uiScale, (vpH - panelH) * 0.5f - 8.0f * uiScale);
        float centerX = panelX + panelW * 0.5f;

        if (_mode == HelpCreditsMode.Help)
        {
            SpriteFrameData pageSpr = context.Assets.GetFrame(HelpPageFrames[_helpPageIndex], "menus/ui_sprite_sheet.kss");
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

            Texture2D leftSpr = context.Assets.GetTexture("arrow_left.png", StoreCatalog.StoreSheet);
            if (leftSpr != null)
            {
                Color lTint = _helpLeftBtnRect.HasPoint(context.PointerPosition) ? new Color(1.15f, 1.15f, 1.15f) : Colors.White;
                canvas.DrawTextureRect(leftSpr, _helpLeftBtnRect, false, lTint);
            }
            Texture2D rightSpr = context.Assets.GetTexture("arrow_right.png", StoreCatalog.StoreSheet);
            if (rightSpr != null)
            {
                Color rTint = _helpRightBtnRect.HasPoint(context.PointerPosition) ? new Color(1.15f, 1.15f, 1.15f) : Colors.White;
                canvas.DrawTextureRect(rightSpr, _helpRightBtnRect, false, rTint);
            }

            float tutW = 88.0f * panelScale;
            float tutH = 39.0f * panelScale;
            _helpTutorialBtnRect = new Rect2(centerX + 20.0f * panelScale, panelY + panelH - tutH + 8.0f * panelScale, tutW, tutH);
            string tutFrame = (context.Config != null && context.Config.TutorialEnabled) ? "help_on_btn.png" : "help_off_btn.png";
            Texture2D tutSpr = context.Assets.GetTexture(tutFrame, "menus/ui_sprite_sheet.kss");
            if (tutSpr != null)
            {
                Color tTint = _helpTutorialBtnRect.HasPoint(context.PointerPosition) ? new Color(1.12f, 1.12f, 1.12f) : Colors.White;
                canvas.DrawTextureRect(tutSpr, _helpTutorialBtnRect, false, tTint);
            }

            float backSz = 38.0f * panelScale;
            _helpBackBtnRect = new Rect2(centerX - 96.0f * panelScale, panelY + panelH - backSz + 8.0f * panelScale, backSz, backSz);
            Texture2D backSpr = context.Assets.GetTexture("back_btn.png", "menus/ui_sprite_sheet.kss");
            if (backSpr != null)
            {
                Color bTint = _helpBackBtnRect.HasPoint(context.PointerPosition) ? new Color(1.12f, 1.12f, 1.12f) : Colors.White;
                canvas.DrawTextureRect(backSpr, _helpBackBtnRect, false, bTint);
            }
        }
        else
        {
            SpriteFrameData credSpr = context.Assets.GetFrame("credits.png", "menus/ui_sprite_sheet.kss");
            if (credSpr?.Texture != null)
            {
                Vector2 drawSz = credSpr.DrawSize * (panelScale * 0.64f);
                Vector2 drawPos = new Vector2(centerX - drawSz.X * 0.5f, panelY + 8.0f * panelScale);
                canvas.DrawTextureRect(credSpr.Texture, new Rect2(drawPos, drawSz), false);
            }

            float backSz = 38.0f * panelScale;
            _creditsBackBtnRect = new Rect2(centerX - backSz * 0.5f, panelY + panelH - backSz + 10.0f * panelScale, backSz, backSz);
            Texture2D backSpr = context.Assets.GetTexture("back_btn.png", "menus/ui_sprite_sheet.kss");
            if (backSpr != null)
            {
                Color bTint = _creditsBackBtnRect.HasPoint(context.PointerPosition) ? new Color(1.12f, 1.12f, 1.12f) : Colors.White;
                canvas.DrawTextureRect(backSpr, _creditsBackBtnRect, false, bTint);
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

        float panelScale = UiMetrics.Scale(vpW, vpH) * 3.5f;
        float panelW = 300.0f * panelScale;
        float panelH = 216.0f * panelScale;
        float panelX = (vpW - panelW) * 0.5f;
        float panelY = Mathf.Max(safe.Position.Y + 24.0f * uiScale, (vpH - panelH) * 0.5f - 8.0f * uiScale);
        float centerX = panelX + panelW * 0.5f;

        if (_mode == HelpCreditsMode.Help)
        {
            int pageFontSz = Mathf.Max(14, Mathf.RoundToInt(13.0f * panelScale));
            string helpTitle = GlyphDictionary.GetTitle("HELP");
            string pageTxt = $"{helpTitle} ({_helpPageIndex + 1} / {HelpPageFrames.Length})";
            Vector2 pSz = hvdBig.GetStringSize(pageTxt, HorizontalAlignment.Left, -1.0f, pageFontSz);
            UiDrawingUtils.DrawShadowedString(canvas, hvdBig, new Vector2(centerX - pSz.X * 0.5f, panelY + 14.0f * panelScale), pageTxt, pageFontSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale);

            int baseHintSz = Mathf.Max(14, Mathf.RoundToInt(22.0f * uiScale));
            string hint = GlyphDictionary.GetHelpPrompt(context.ActiveDevice, context.Config);
            int hintSz = UiDrawingUtils.FitFontSize(hvdBig, hint, baseHintSz, safe.Size.X - 24.0f * uiScale, 12);
            Vector2 hSz = hvdBig.GetStringSize(hint, HorizontalAlignment.Left, -1.0f, hintSz);
            UiDrawingUtils.DrawShadowedString(canvas, hvdBig, new Vector2(centerX - hSz.X * 0.5f, safe.End.Y - 12.0f * uiScale), hint, hintSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale, 0.72f);
        }
        else
        {
            float cx = vpW * 0.5f;
            int baseHintSz = Mathf.Max(14, Mathf.RoundToInt(22.0f * uiScale));
            string hint = GlyphDictionary.GetCreditsPrompt(context.ActiveDevice, context.Config);
            int hintSz = UiDrawingUtils.FitFontSize(hvdBig, hint, baseHintSz, safe.Size.X - 24.0f * uiScale, 12);
            Vector2 hSz = hvdBig.GetStringSize(hint, HorizontalAlignment.Left, -1.0f, hintSz);
            UiDrawingUtils.DrawShadowedString(canvas, hvdBig, new Vector2(cx - hSz.X * 0.5f, safe.End.Y - 12.0f * uiScale), hint, hintSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale, 0.72f);
        }
    }
}
