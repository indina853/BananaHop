using Godot;

namespace BabyMonkey;

public static class GameIdentity
{
    public const string OfficialTitle = "Baby Monkey (Going Backwards on a Pig)";
    public const string TitleUpper = "BABY MONKEY";
    public const string SubtitleUpper = "Riding Backwards On A Pig";
    public const string ReleaseVersion = "1.0.0";
    public const string BuildChannel = "Retail";
    public const int SaveSchemaVersion = 4;
    public const string SaveFileName = "user://save_data.json";
    public const string ConfigFileName = "user://config.json";

    public static string WindowTitle => OfficialTitle;

    public static void ApplyWindowBranding()
    {
        DisplayServer.WindowSetTitle(WindowTitle);
    }
}
