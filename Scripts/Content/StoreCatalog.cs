using System;

namespace BabyMonkey;

public enum StoreTab
{
    Powerups,
    Costumes,
    Coins
}

public enum StoreItemKind
{
    Powerup,
    Costume,
    CoinPack
}

public enum StoreAction
{
    Buy,
    Equip,
    Unequip,
    InsufficientFunds
}

public sealed class StoreItem
{
    public string Id { get; }
    public StoreTab Tab { get; }
    public StoreItemKind Kind { get; }
    public string Title { get; }
    public string Description { get; }
    public int Price { get; }
    public int GrantAmount { get; }
    public string FrameName { get; }
    public string SheetName { get; }
    public string ActionButtonFrame { get; }
    public SeasonType CostumeSeason { get; }
    public bool IsNew { get; }

    public StoreItem(
        string id,
        StoreTab tab,
        StoreItemKind kind,
        string title,
        string description,
        int price,
        int grantAmount,
        string frameName,
        string sheetName,
        string actionButtonFrame,
        SeasonType costumeSeason = SeasonType.Default,
        bool isNew = false)
    {
        Id = id;
        Tab = tab;
        Kind = kind;
        Title = title;
        Description = description;
        Price = price;
        GrantAmount = grantAmount;
        FrameName = frameName;
        SheetName = sheetName;
        ActionButtonFrame = actionButtonFrame;
        CostumeSeason = costumeSeason;
        IsNew = isNew;
    }
}

public static class StoreCatalog
{
    public const int AngelWingsPrice = 50;
    public const string DefaultCostumeId = "default";
    public const string StoreSheet = "store/store_ui.kss";
    public const string StoreSheetAlt = "store/store_ui_2.kss";
    public const int TabCount = 3;

    public static readonly StoreItem[] Powerups =
    {
        new StoreItem(
            "angel_wings",
            StoreTab.Powerups,
            StoreItemKind.Powerup,
            "ANGEL WINGS",
            "Revive after crashing and keep your run going!",
            AngelWingsPrice,
            1,
            "angel_wings_store_graphic.png",
            StoreSheet,
            "buy_btn.png")
    };

    public static readonly StoreItem[] Costumes =
    {
        new StoreItem(
            "super",
            StoreTab.Costumes,
            StoreItemKind.Costume,
            "SUPER MONKEY",
            "Heroic cape and super pig outfit!",
            500,
            0,
            "super_hero_costume_store_graphic.png",
            "super_hero_costume/super_hero_costume.kss",
            "buy_btn.png",
            SeasonType.SuperHero),
        new StoreItem(
            "halloween",
            StoreTab.Costumes,
            StoreItemKind.Costume,
            "HALLOWEEN",
            "Pumpkin monkey and Franken-pig!",
            500,
            0,
            "halloween_costume_store_graphic.png",
            StoreSheet,
            "buy_btn.png",
            SeasonType.Halloween),
        new StoreItem(
            "xmas",
            StoreTab.Costumes,
            StoreItemKind.Costume,
            "X-MAS",
            "Festive holiday monkey and reindeer pig!",
            500,
            0,
            "x_mas_store_graphic.png",
            "x_mas/x_mas.kss",
            "buy_btn.png",
            SeasonType.Christmas),
        new StoreItem(
            "dojo",
            StoreTab.Costumes,
            StoreItemKind.Costume,
            "DOJO DANGER",
            "Ninja monkey and martial arts pig!",
            750,
            0,
            "dd_store_image.png",
            StoreSheetAlt,
            "buy_btn.png",
            SeasonType.DojoDanger,
            true)
    };

    public static readonly StoreItem[] Coins =
    {
        new StoreItem(
            "coins_1500",
            StoreTab.Coins,
            StoreItemKind.CoinPack,
            "1,500 MONKEY BUCKS",
            "Exchange 250 Bananas for 1,500 Monkey Bucks!",
            250,
            1500,
            "1_monkey_bucks_store_image.png",
            StoreSheet,
            "buy_btn.png"),
        new StoreItem(
            "coins_6750",
            StoreTab.Coins,
            StoreItemKind.CoinPack,
            "6,750 MONKEY BUCKS",
            "Exchange 900 Bananas for 6,750 Monkey Bucks!",
            900,
            6750,
            "2_monkey_bucks_store_image.png",
            StoreSheet,
            "buy_btn.png"),
        new StoreItem(
            "coins_20000",
            StoreTab.Coins,
            StoreItemKind.CoinPack,
            "20,000 MONKEY BUCKS",
            "Exchange 2,400 Bananas for 20,000 Monkey Bucks!",
            2400,
            20000,
            "3_monkey_bucks_store_image.png",
            StoreSheet,
            "buy_btn.png"),
        new StoreItem(
            "coins_50000",
            StoreTab.Coins,
            StoreItemKind.CoinPack,
            "50,000 MONKEY BUCKS",
            "Exchange 5,000 Bananas for 50,000 Monkey Bucks!",
            5000,
            50000,
            "5_monkey_bucks_store_image.png",
            StoreSheet,
            "buy_btn.png")
    };

    public static StoreItem[] GetItems(StoreTab tab)
    {
        return tab switch
        {
            StoreTab.Powerups => Powerups,
            StoreTab.Costumes => Costumes,
            _ => Coins
        };
    }

    public static int WrapIndex(StoreTab tab, int index)
    {
        StoreItem[] items = GetItems(tab);
        if (items.Length == 0)
        {
            return 0;
        }

        int wrapped = index % items.Length;
        if (wrapped < 0)
        {
            wrapped += items.Length;
        }
        return wrapped;
    }

    public static StoreItem GetItem(StoreTab tab, int index)
    {
        StoreItem[] items = GetItems(tab);
        if (items.Length == 0)
        {
            return null;
        }

        return items[WrapIndex(tab, index)];
    }

    public static StoreTab NextTab(StoreTab tab, int delta)
    {
        int index = ((int)tab + delta) % TabCount;
        if (index < 0)
        {
            index += TabCount;
        }
        return (StoreTab)index;
    }

    public static bool IsValidCostumeId(string costumeId)
    {
        if (string.IsNullOrEmpty(costumeId))
        {
            return false;
        }

        if (string.Equals(costumeId, DefaultCostumeId, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        for (int i = 0; i < Costumes.Length; i++)
        {
            if (string.Equals(Costumes[i].Id, costumeId, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static StoreItem FindCostume(string costumeId)
    {
        if (string.IsNullOrEmpty(costumeId))
        {
            return null;
        }

        for (int i = 0; i < Costumes.Length; i++)
        {
            if (string.Equals(Costumes[i].Id, costumeId, StringComparison.OrdinalIgnoreCase))
            {
                return Costumes[i];
            }
        }

        return null;
    }

    public static StoreAction ResolveAction(StoreItem item, int totalCoins, int totalBananas, bool isUnlocked, bool isEquipped)
    {
        if (item == null)
        {
            return StoreAction.InsufficientFunds;
        }

        if (item.Kind == StoreItemKind.CoinPack)
        {
            return totalBananas >= item.Price ? StoreAction.Buy : StoreAction.InsufficientFunds;
        }

        if (item.Kind == StoreItemKind.Costume)
        {
            if (!isUnlocked)
            {
                return totalCoins >= item.Price ? StoreAction.Buy : StoreAction.InsufficientFunds;
            }

            return isEquipped ? StoreAction.Unequip : StoreAction.Equip;
        }

        return totalCoins >= item.Price ? StoreAction.Buy : StoreAction.InsufficientFunds;
    }

    public static StoreAction ResolveAction(StoreItem item, int totalCoins, bool isUnlocked, bool isEquipped)
    {
        return ResolveAction(item, totalCoins, 0, isUnlocked, isEquipped);
    }
}
