using System;
using Godot;

namespace BabyMonkey;

public sealed class StoreScreen : IUiScreen
{
    private StoreTab _storeTab = StoreTab.Powerups;
    private int _storeItemIndex;

    private Rect2 _storePowerupsTabRect;
    private Rect2 _storeCostumesTabRect;
    private Rect2 _storeCoinsTabRect;
    private Rect2 _storeExitBtnRect;
    private Rect2 _storeLeftBtnRect;
    private Rect2 _storeRightBtnRect;
    private Rect2 _storeActionBtnRect;

    private float _storeFeedbackTimer;
    private string _storeFeedbackText = string.Empty;
    private Color _storeFeedbackColor = Colors.White;

    private int _cachedStoreCoins = -1;
    private string _cachedStoreCoinsStr = string.Empty;
    private int _cachedStoreWings = -1;
    private string _cachedStoreWingsStr = string.Empty;
    private StoreTab _cachedStoreIndexTab = (StoreTab)(-1);
    private int _cachedStoreIndexVal = -1;
    private string _cachedStoreIndexStr = string.Empty;
    private int _cachedStorePrice = -1;
    private string _cachedStorePriceStr = string.Empty;

    public void Enter(UiContext context)
    {
        _storeItemIndex = 0;
        _storeFeedbackTimer = 0.0f;
    }

    public void Exit(UiContext context)
    {
    }

    public void Update(float delta, UiContext context)
    {
        if (_storeFeedbackTimer > 0.0f)
        {
            _storeFeedbackTimer -= delta;
        }
    }

    public void HandleInput(VirtualInputManager input, UiContext context)
    {
        if (input.JustPressed(VirtualAction.Cancel) || input.JustPressed(VirtualAction.OpenSettings))
        {
            context.OpenMenu?.Invoke();
            return;
        }

        if (input.JustPressed(VirtualAction.NavigateLeft))
        {
            StepItem(-1);
        }
        else if (input.JustPressed(VirtualAction.NavigateRight))
        {
            StepItem(1);
        }
        else if (input.JustPressed(VirtualAction.NavigateUp) || input.JustPressed(VirtualAction.TabPrevious))
        {
            SelectTab(StoreCatalog.NextTab(_storeTab, -1));
        }
        else if (input.JustPressed(VirtualAction.NavigateDown) || input.JustPressed(VirtualAction.TabNext))
        {
            SelectTab(StoreCatalog.NextTab(_storeTab, 1));
        }
        else if (input.JustPressed(VirtualAction.Confirm))
        {
            ExecuteAction(context);
        }

        if (input.Pointer.JustPressed)
        {
            Vector2 m = input.Pointer.Position;
            if (_storeExitBtnRect.HasPoint(m))
            {
                context.OpenMenu?.Invoke();
            }
            else if (_storePowerupsTabRect.HasPoint(m))
            {
                SelectTab(StoreTab.Powerups);
            }
            else if (_storeCostumesTabRect.HasPoint(m))
            {
                SelectTab(StoreTab.Costumes);
            }
            else if (_storeCoinsTabRect.HasPoint(m))
            {
                SelectTab(StoreTab.Coins);
            }
            else if (_storeLeftBtnRect.HasPoint(m))
            {
                StepItem(-1);
            }
            else if (_storeRightBtnRect.HasPoint(m))
            {
                StepItem(1);
            }
            else if (_storeActionBtnRect.HasPoint(m))
            {
                ExecuteAction(context);
            }
        }
    }

    private void SelectTab(StoreTab tab)
    {
        if (_storeTab != tab)
        {
            _storeTab = tab;
            _storeItemIndex = 0;
        }
    }

    private void StepItem(int delta)
    {
        StoreItem[] items = StoreCatalog.GetItems(_storeTab);
        if (items.Length > 0)
        {
            _storeItemIndex = (_storeItemIndex + delta + items.Length) % items.Length;
        }
    }

    private void ExecuteAction(UiContext context)
    {
        StoreItem item = StoreCatalog.GetItem(_storeTab, _storeItemIndex);
        if (item == null)
        {
            return;
        }

        bool unlocked = item.Kind == StoreItemKind.Costume && context.Session.IsCostumeUnlocked(item.Id);
        bool equipped = item.Kind == StoreItemKind.Costume && context.Session.IsCostumeEquipped(item.Id);
        StoreAction action = StoreCatalog.ResolveAction(item, context.Session.TotalCoins, context.Session.TotalBananasCollected, unlocked, equipped);

        switch (action)
        {
            case StoreAction.Buy:
                if (item.Kind == StoreItemKind.Powerup)
                {
                    if (context.Session.TryBuyWings(item.Price))
                    {
                        context.Assets.PlaySound("coins_spent.wav");
                        context.SaveGameData?.Invoke();
                        SetStoreFeedback("PURCHASED ANGEL WINGS!", Colors.LimeGreen);
                    }
                }
                else if (item.Kind == StoreItemKind.Costume)
                {
                    if (context.Session.TryBuyCostume(item.Id, item.Price))
                    {
                        SeasonalResolver.UseOverride = false;
                        SeasonType season = SeasonalResolver.ResolveSeason(context.Session.EquippedCostumeId);
                        if (context.Hero != null)
                        {
                            context.Hero.Season = season;
                        }
                        context.Assets.PlaySound("coins_spent.wav");
                        context.Assets.PlaySound("costume_equip.wav");
                        context.SaveGameData?.Invoke();
                        SetStoreFeedback($"UNLOCKED & EQUIPPED {item.Title}!", Colors.LimeGreen, 2.2f);
                    }
                }
                else if (item.Kind == StoreItemKind.CoinPack)
                {
                    if (context.Session.TryExchangeBananasForCoins(item.Price, item.GrantAmount))
                    {
                        context.Assets.PlaySound("coins_purchased.wav");
                        context.SaveGameData?.Invoke();
                        SetStoreFeedback($"EXCHANGED {item.Price} BANANAS FOR +{item.GrantAmount:N0} BUCKS!", Colors.Gold, 2.2f);
                    }
                }
                break;

            case StoreAction.Equip:
                if (context.Session.TryEquipCostume(item.Id))
                {
                    SeasonalResolver.UseOverride = false;
                    SeasonType season = SeasonalResolver.ResolveSeason(context.Session.EquippedCostumeId);
                    if (context.Hero != null)
                    {
                        context.Hero.Season = season;
                    }
                    context.Assets.PlaySound("costume_equip.wav");
                    context.SaveGameData?.Invoke();
                    SetStoreFeedback($"EQUIPPED {item.Title}!", Colors.LimeGreen, 1.8f);
                }
                break;

            case StoreAction.Unequip:
                context.Session.UnequipCostume();
                SeasonalResolver.UseOverride = false;
                SeasonType s = SeasonalResolver.ResolveSeason(context.Session.EquippedCostumeId);
                if (context.Hero != null)
                {
                    context.Hero.Season = s;
                }
                context.Assets.PlaySound("costume_equip.wav");
                context.SaveGameData?.Invoke();
                SetStoreFeedback("UNEQUIPPED COSTUME", Colors.Gold, 1.8f);
                break;

            case StoreAction.InsufficientFunds:
                context.Assets.PlaySound("splat8.wav");
                if (item.Kind == StoreItemKind.CoinPack)
                {
                    int neededBananas = Mathf.Max(1, item.Price - context.Session.TotalBananasCollected);
                    SetStoreFeedback($"NEED {neededBananas} MORE BANANAS!", new Color(1.0f, 0.45f, 0.45f), 1.8f);
                }
                else
                {
                    int neededCoins = Mathf.Max(1, item.Price - context.Session.TotalCoins);
                    SetStoreFeedback($"NEED {neededCoins} MORE MONKEY BUCKS!", new Color(1.0f, 0.45f, 0.45f), 1.8f);
                }
                break;
        }
    }

    private void SetStoreFeedback(string text, Color color, float duration = 1.6f)
    {
        _storeFeedbackText = text;
        _storeFeedbackColor = color;
        _storeFeedbackTimer = duration;
    }

    private void ComputeLayout(float vpW, float vpH, float uiScale, Rect2 safe, out float storeScale, out float panelX, out float panelY, out float panelW, out float panelH)
    {
        storeScale = UiMetrics.Scale(vpW, vpH) * 3.5f;
        panelW = 280.0f * storeScale;
        panelH = 221.0f * storeScale;
        panelX = (vpW - panelW) * 0.5f;
        panelY = Mathf.Max(safe.Position.Y + 44.0f * uiScale, (vpH - panelH) * 0.5f + 6.0f * uiScale);
    }

    public void DrawSprites(CanvasItem canvas, UiContext context)
    {
        float vpW = context.ViewportSize.X;
        float vpH = context.ViewportSize.Y;
        float uiScale = context.UiScale;
        Rect2 safe = context.SafeRect;

        canvas.DrawRect(new Rect2(0.0f, 0.0f, vpW, vpH), new Color(0.0f, 0.0f, 0.0f, 0.65f));

        ComputeLayout(vpW, vpH, uiScale, safe, out float storeScale, out float panelX, out float panelY, out float panelW, out float panelH);

        Texture2D bgSpr = context.Assets.GetTexture("store_background.png", StoreCatalog.StoreSheet);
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

        Texture2D pTabSpr = context.Assets.GetTexture(_storeTab == StoreTab.Powerups ? "powerups_btn_selected.png" : "powerups_btn.png", StoreCatalog.StoreSheet);
        if (pTabSpr != null)
        {
            Color pTint = _storePowerupsTabRect.HasPoint(context.PointerPosition) ? new Color(1.1f, 1.1f, 1.1f) : Colors.White;
            canvas.DrawTextureRect(pTabSpr, _storePowerupsTabRect, false, pTint);
        }

        Texture2D cTabSpr = context.Assets.GetTexture(_storeTab == StoreTab.Costumes ? "constume_btn_selected.png" : "constume_btn.png", StoreCatalog.StoreSheet);
        if (cTabSpr != null)
        {
            Color cTint = _storeCostumesTabRect.HasPoint(context.PointerPosition) ? new Color(1.1f, 1.1f, 1.1f) : Colors.White;
            canvas.DrawTextureRect(cTabSpr, _storeCostumesTabRect, false, cTint);
        }

        Texture2D mTabSpr = context.Assets.GetTexture(_storeTab == StoreTab.Coins ? "coins_btn_selected.png" : "coins_btn.png", StoreCatalog.StoreSheet);
        if (mTabSpr != null)
        {
            Color mTint = _storeCoinsTabRect.HasPoint(context.PointerPosition) ? new Color(1.1f, 1.1f, 1.1f) : Colors.White;
            canvas.DrawTextureRect(mTabSpr, _storeCoinsTabRect, false, mTint);
        }

        float exitW = 46.0f * storeScale;
        float exitH = 20.0f * storeScale;
        _storeExitBtnRect = new Rect2(panelX + panelW - exitW - 10.0f * storeScale, panelY + 10.0f * storeScale, exitW, exitH);
        Texture2D exitSpr = context.Assets.GetTexture("exit_btn.png", StoreCatalog.StoreSheet);
        if (exitSpr != null)
        {
            Color eTint = _storeExitBtnRect.HasPoint(context.PointerPosition) ? new Color(1.12f, 1.12f, 1.12f) : Colors.White;
            canvas.DrawTextureRect(exitSpr, _storeExitBtnRect, false, eTint);
        }

        Texture2D coinLg = context.Assets.GetTexture("coin_lg.png", StoreCatalog.StoreSheet);
        if (coinLg != null)
        {
            float cSz = 52.0f * uiScale;
            canvas.DrawTextureRect(coinLg, new Rect2(safe.End.X - 240.0f * uiScale, safe.Position.Y + 10.0f * uiScale, cSz, cSz), false);
        }

        Texture2D wingIcon = context.Assets.GetTexture("angel_wings_inventory_icon.png", StoreCatalog.StoreSheet);
        if (wingIcon != null)
        {
            float wW = 56.0f * uiScale;
            float wH = 48.0f * uiScale;
            canvas.DrawTextureRect(wingIcon, new Rect2(safe.End.X - 242.0f * uiScale, safe.Position.Y + 72.0f * uiScale, wW, wH), false);
        }

        StoreItem[] items = StoreCatalog.GetItems(_storeTab);
        bool hasMultiple = items.Length > 1;
        float arrowW = 28.0f * storeScale;
        float arrowH = 44.0f * storeScale;
        float arrowY = panelY + (panelH - arrowH) * 0.5f;
        _storeLeftBtnRect = new Rect2(panelX - arrowW - 14.0f * storeScale, arrowY, arrowW, arrowH);
        _storeRightBtnRect = new Rect2(panelX + panelW + 14.0f * storeScale, arrowY, arrowW, arrowH);

        Texture2D leftSpr = context.Assets.GetTexture("arrow_left.png", StoreCatalog.StoreSheet);
        if (leftSpr != null)
        {
            Color lTint = !hasMultiple
                ? new Color(0.5f, 0.5f, 0.5f, 0.45f)
                : (_storeLeftBtnRect.HasPoint(context.PointerPosition) ? new Color(1.15f, 1.15f, 1.15f) : Colors.White);
            canvas.DrawTextureRect(leftSpr, _storeLeftBtnRect, false, lTint);
        }

        Texture2D rightSpr = context.Assets.GetTexture("arrow_right.png", StoreCatalog.StoreSheet);
        if (rightSpr != null)
        {
            Color rTint = !hasMultiple
                ? new Color(0.5f, 0.5f, 0.5f, 0.45f)
                : (_storeRightBtnRect.HasPoint(context.PointerPosition) ? new Color(1.15f, 1.15f, 1.15f) : Colors.White);
            canvas.DrawTextureRect(rightSpr, _storeRightBtnRect, false, rTint);
        }

        StoreItem item = StoreCatalog.GetItem(_storeTab, _storeItemIndex);
        if (item == null)
        {
            return;
        }

        SpriteFrameData itemSpr = context.Assets.GetFrame(item.FrameName, item.SheetName);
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
                SpriteFrameData newSpr = context.Assets.GetFrame("new.png", StoreCatalog.StoreSheet);
                if (newSpr?.Texture != null)
                {
                    Vector2 nSz = newSpr.DrawSize * (storeScale * 0.75f);
                    canvas.DrawTextureRect(newSpr.Texture, new Rect2(drawPos.X + drawSz.X - nSz.X * 0.35f, drawPos.Y - nSz.Y * 0.25f, nSz.X, nSz.Y), false);
                }
            }

            if (item.Kind == StoreItemKind.Costume && context.Session.IsCostumeEquipped(item.Id))
            {
                SpriteFrameData stampSpr = context.Assets.GetFrame("equipped_stamp.png", StoreCatalog.StoreSheet);
                if (stampSpr?.Texture != null)
                {
                    Vector2 sSz = stampSpr.DrawSize * (storeScale * 0.52f);
                    Vector2 sPos = new Vector2(panelX + (panelW - sSz.X) * 0.5f, panelY + 102.0f * storeScale - sSz.Y * 0.5f);
                    canvas.DrawTextureRect(stampSpr.Texture, new Rect2(sPos, sSz), false);
                }
            }
        }

        bool unlocked = item.Kind == StoreItemKind.Costume && context.Session.IsCostumeUnlocked(item.Id);
        bool equipped = item.Kind == StoreItemKind.Costume && context.Session.IsCostumeEquipped(item.Id);
        StoreAction action = StoreCatalog.ResolveAction(item, context.Session.TotalCoins, context.Session.TotalBananasCollected, unlocked, equipped);

        string actionFrame = action switch
        {
            StoreAction.Equip => "equip_btn.png",
            StoreAction.Unequip => "unequip_btn.png",
            _ => item.ActionButtonFrame
        };

        float actW = 76.0f * storeScale;
        float actH = 32.0f * storeScale;
        _storeActionBtnRect = new Rect2(panelX + panelW - actW - 22.0f * storeScale, panelY + panelH - actH - 14.0f * storeScale, actW, actH);
        Texture2D actSpr = context.Assets.GetTexture(actionFrame, StoreCatalog.StoreSheet);
        if (actSpr != null)
        {
            Color actTint = action == StoreAction.InsufficientFunds
                ? new Color(0.55f, 0.55f, 0.55f, 0.85f)
                : (_storeActionBtnRect.HasPoint(context.PointerPosition) ? new Color(1.15f, 1.15f, 1.15f) : Colors.White);
            canvas.DrawTextureRect(actSpr, _storeActionBtnRect, false, actTint);
        }

        if (item.Price > 0 && !unlocked)
        {
            Texture2D coinSm = context.Assets.GetTexture("coin_sm.png", StoreCatalog.StoreSheet);
            if (coinSm != null)
            {
                float smSz = 18.0f * storeScale;
                canvas.DrawTextureRect(coinSm, new Rect2(panelX + 24.0f * storeScale, panelY + panelH - 39.0f * storeScale, smSz, smSz), false);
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
        Font hvdWhite = context.Assets.GetFont("hvd_20_wht") ?? hvdMed;
        Font tektonFont = context.Assets.GetFont("tekton_17") ?? hvdWhite;

        ComputeLayout(vpW, vpH, uiScale, safe, out float storeScale, out float panelX, out float panelY, out float panelW, out float panelH);

        if (context.Session.TotalCoins != _cachedStoreCoins)
        {
            _cachedStoreCoins = context.Session.TotalCoins;
            _cachedStoreCoinsStr = _cachedStoreCoins.ToString();
        }
        if (context.Session.WingsCount != _cachedStoreWings)
        {
            _cachedStoreWings = context.Session.WingsCount;
            _cachedStoreWingsStr = _cachedStoreWings.ToString();
        }

        int walletFontSz = Mathf.Max(16, Mathf.RoundToInt(36.0f * uiScale));
        canvas.DrawString(hvdMed, new Vector2(safe.End.X - 174.0f * uiScale, safe.Position.Y + 48.0f * uiScale), _cachedStoreCoinsStr, HorizontalAlignment.Left, -1.0f, walletFontSz, Colors.White);
        canvas.DrawString(hvdMed, new Vector2(safe.End.X - 174.0f * uiScale, safe.Position.Y + 108.0f * uiScale), _cachedStoreWingsStr, HorizontalAlignment.Left, -1.0f, walletFontSz, Colors.White);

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

        bool unlocked = item.Kind == StoreItemKind.Costume && context.Session.IsCostumeUnlocked(item.Id);
        bool equipped = item.Kind == StoreItemKind.Costume && context.Session.IsCostumeEquipped(item.Id);

        int priceFontSz = Mathf.Max(14, Mathf.RoundToInt(14.0f * storeScale));
        if (item.Kind == StoreItemKind.CoinPack)
        {
            Color priceColor = context.Session.TotalBananasCollected >= item.Price ? Colors.Gold : new Color(1.0f, 0.55f, 0.45f);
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
            Color priceColor = context.Session.TotalCoins >= item.Price ? Colors.White : new Color(1.0f, 0.55f, 0.45f);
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
        string storeHint = GlyphDictionary.GetStorePrompt(context.ActiveDevice, context.Config);
        Vector2 hSz = hvdBig.GetStringSize(storeHint, HorizontalAlignment.Left, -1.0f, footerFontSz);
        UiDrawingUtils.DrawShadowedString(canvas, hvdBig, new Vector2(centerX - hSz.X * 0.5f, footerY), storeHint, footerFontSz, Colors.White, new Vector2(2.0f, 2.0f) * uiScale, 0.72f);
    }
}
