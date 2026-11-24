using System;

namespace BabyMonkey;

public enum SeasonType
{
    Default,
    Halloween,
    Christmas,
    SuperHero,
    DojoDanger
}

public static class SeasonalResolver
{
    public const int SeasonCount = 5;

    public static SeasonType OverrideSeason { get; set; } = SeasonType.Default;
    public static bool UseOverride { get; set; } = false;

    public static SeasonType GetCurrentSeason()
    {
        if (UseOverride)
        {
            return OverrideSeason;
        }

        DateTime now = DateTime.Now;
        if (now.Month == 10)
        {
            return SeasonType.Halloween;
        }
        if (now.Month == 12)
        {
            return SeasonType.Christmas;
        }
        return SeasonType.Default;
    }

    public static SeasonType ResolveSeason(string equippedCostumeId)
    {
        if (UseOverride)
        {
            return OverrideSeason;
        }

        if (!string.IsNullOrEmpty(equippedCostumeId) &&
            !string.Equals(equippedCostumeId, StoreCatalog.DefaultCostumeId, StringComparison.OrdinalIgnoreCase))
        {
            return FromCostumeId(equippedCostumeId);
        }

        return GetCurrentSeason();
    }

    public static SeasonType FromCostumeId(string costumeId)
    {
        if (string.IsNullOrEmpty(costumeId))
        {
            return SeasonType.Default;
        }

        if (string.Equals(costumeId, "super", StringComparison.OrdinalIgnoreCase))
        {
            return SeasonType.SuperHero;
        }
        if (string.Equals(costumeId, "halloween", StringComparison.OrdinalIgnoreCase))
        {
            return SeasonType.Halloween;
        }
        if (string.Equals(costumeId, "xmas", StringComparison.OrdinalIgnoreCase))
        {
            return SeasonType.Christmas;
        }
        if (string.Equals(costumeId, "dojo", StringComparison.OrdinalIgnoreCase))
        {
            return SeasonType.DojoDanger;
        }

        return SeasonType.Default;
    }

    public static string ToCostumeId(SeasonType season)
    {
        return season switch
        {
            SeasonType.SuperHero => "super",
            SeasonType.Halloween => "halloween",
            SeasonType.Christmas => "xmas",
            SeasonType.DojoDanger => "dojo",
            _ => StoreCatalog.DefaultCostumeId
        };
    }

    public static string GetSeasonalThemeSheet(SeasonType season)
    {
        return season switch
        {
            SeasonType.Halloween => "res://assets/halloween/halloween_sprite_sheet.kss",
            SeasonType.Christmas => "res://assets/x_mas/x_mas.kss",
            SeasonType.SuperHero => "res://assets/super_hero_costume/super_hero_costume.kss",
            SeasonType.DojoDanger => "res://assets/dd/dd_map.kss",
            _ => "res://assets/map_images.kss"
        };
    }

    public static string GetSeasonalHeroSheet(SeasonType season)
    {
        return season switch
        {
            SeasonType.Halloween => "res://assets/halloween/halloween_costume_sprite_sheet.kss",
            SeasonType.Christmas => "res://assets/x_mas/x_mas_animations.kss",
            SeasonType.SuperHero => "res://assets/super_hero_costume/super_hero_costume.kss",
            SeasonType.DojoDanger => "res://assets/dd/dd_animations.kss",
            _ => "res://assets/monkey_frames_iphone.kss"
        };
    }

    public static string GetSeasonalPigSheet(SeasonType season)
    {
        return season switch
        {
            SeasonType.Halloween => "res://assets/halloween/halloween_costume_sprite_sheet.kss",
            SeasonType.Christmas => "res://assets/x_mas/x_mas_animations.kss",
            SeasonType.SuperHero => "res://assets/super_hero_costume/super_hero_costume.kss",
            SeasonType.DojoDanger => "res://assets/dd/dd_animations.kss",
            _ => "res://assets/pig_frames.kss"
        };
    }
}
