namespace myspace.screen.Configuration;

public sealed class LayoutTheme
{
    public string Name { get; set; } = "Default";
    public Dictionary<string, ThemeAssetSetting> Assets { get; set; } = [];

    public LayoutTheme Clone() => new()
    {
        Name = Name,
        Assets = Assets.ToDictionary(pair => pair.Key, pair => pair.Value.Clone())
    };
}

public sealed class ThemeAssetSetting
{
    public string FileName { get; set; } = "";
    public VisualAssets.DisplayMode Mode { get; set; }
    public double Opacity { get; set; } = 1d;

    public ThemeAssetSetting Clone() => new()
    {
        FileName = FileName,
        Mode = Mode,
        Opacity = Opacity
    };
}

public sealed record ThemeImageOption(string DisplayName, string FileName);

internal sealed class LayoutThemeStore
{
    public string ActiveThemeName { get; set; } = "Default";
    public List<LayoutTheme> Themes { get; set; } = [];
}
