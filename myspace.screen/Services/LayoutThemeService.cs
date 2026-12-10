using System.IO;
using System.Text.Json;
using myspace.screen.Configuration;

namespace myspace.screen.Services;

public sealed class LayoutThemeService
{
    private static readonly string[] SupportedExtensions = [".png", ".jpg", ".jpeg"];
    private readonly string _settingsDirectory;
    private readonly string _assetsDirectory;
    private readonly string _storePath;
    private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };
    private LayoutThemeStore _store;

    public LayoutThemeService()
    {
        _settingsDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MySpace");
        _assetsDirectory = Path.Combine(_settingsDirectory, "ThemeAssets");
        _storePath = Path.Combine(_settingsDirectory, "layout-themes.json");
        Directory.CreateDirectory(_assetsDirectory);
        _store = LoadStore();
        EnsureCompleteThemes();
        ApplyActiveTheme();
    }

    public IReadOnlyList<LayoutTheme> Themes => _store.Themes;
    public string ActiveThemeName => _store.ActiveThemeName;

    public LayoutTheme CreateDraft(string? preferredName = null)
    {
        var baseTheme = GetActiveTheme().Clone();
        baseTheme.Name = GetUniqueName(preferredName ?? "New theme");
        return baseTheme;
    }

    public void Preview(LayoutTheme theme) => Apply(theme);

    public void RestoreActiveTheme() => ApplyActiveTheme();

    public void SaveAndApply(LayoutTheme theme)
    {
        var normalizedName = string.IsNullOrWhiteSpace(theme.Name) ? GetUniqueName("New theme") : theme.Name.Trim();
        theme.Name = normalizedName;
        EnsureCompleteTheme(theme);

        var existingIndex = _store.Themes.FindIndex(candidate =>
            string.Equals(candidate.Name, normalizedName, StringComparison.OrdinalIgnoreCase));
        if (existingIndex >= 0)
            _store.Themes[existingIndex] = theme.Clone();
        else
            _store.Themes.Add(theme.Clone());

        _store.ActiveThemeName = normalizedName;
        SaveStore();
        Apply(theme);
    }

    public bool Delete(string themeName)
    {
        if (_store.Themes.Count <= 1)
            return false;

        var removed = _store.Themes.RemoveAll(theme =>
            string.Equals(theme.Name, themeName, StringComparison.OrdinalIgnoreCase)) > 0;
        if (!removed)
            return false;

        if (string.Equals(_store.ActiveThemeName, themeName, StringComparison.OrdinalIgnoreCase))
            _store.ActiveThemeName = _store.Themes[0].Name;

        SaveStore();
        ApplyActiveTheme();
        return true;
    }

    public string UploadImage(string sourcePath)
    {
        var extension = Path.GetExtension(sourcePath).ToLowerInvariant();
        if (!SupportedExtensions.Contains(extension))
            throw new InvalidOperationException("Choose a PNG, JPG, or JPEG image.");

        var safeName = Path.GetFileNameWithoutExtension(sourcePath);
        var destination = Path.Combine(_assetsDirectory, $"{safeName}-{Guid.NewGuid():N}{extension}");
        File.Copy(sourcePath, destination, false);
        return destination;
    }

    public IReadOnlyList<ThemeImageOption> GetAvailableImages()
    {
        var options = new List<ThemeImageOption> { new("No image", "") };
        var builtInDirectory = Path.Combine(AppContext.BaseDirectory, "Assets");
        if (Directory.Exists(builtInDirectory))
        {
            options.AddRange(Directory.EnumerateFiles(builtInDirectory)
                .Where(path => SupportedExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
                .OrderBy(Path.GetFileName)
                .Select(path => new ThemeImageOption($"Built in · {Path.GetFileName(path)}", Path.GetFileName(path))));
        }

        options.AddRange(Directory.EnumerateFiles(_assetsDirectory)
            .Where(path => SupportedExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
            .OrderBy(Path.GetFileName)
            .Select(path => new ThemeImageOption($"Uploaded · {Path.GetFileName(path)}", path)));
        return options;
    }

    private LayoutThemeStore LoadStore()
    {
        try
        {
            if (File.Exists(_storePath))
                return JsonSerializer.Deserialize<LayoutThemeStore>(File.ReadAllText(_storePath), _jsonOptions)
                       ?? CreateDefaultStore();
        }
        catch (JsonException)
        {
            // Fall back to the built-in theme if a settings file was manually corrupted.
        }
        catch (IOException)
        {
            // The application remains usable with the built-in theme.
        }

        return CreateDefaultStore();
    }

    private static LayoutThemeStore CreateDefaultStore()
    {
        var theme = new LayoutTheme { Name = "Default" };
        foreach (var asset in VisualAssets.All)
        {
            theme.Assets[asset.Key] = new ThemeAssetSetting
            {
                FileName = asset.DefaultFileName,
                Mode = asset.DefaultMode,
                Opacity = asset.DefaultOpacity
            };
        }

        return new LayoutThemeStore { ActiveThemeName = theme.Name, Themes = [theme] };
    }

    private void EnsureCompleteThemes()
    {
        if (_store.Themes.Count == 0)
            _store = CreateDefaultStore();

        foreach (var theme in _store.Themes)
            EnsureCompleteTheme(theme);

        if (!_store.Themes.Any(theme => string.Equals(theme.Name, _store.ActiveThemeName, StringComparison.OrdinalIgnoreCase)))
            _store.ActiveThemeName = _store.Themes[0].Name;
    }

    private static void EnsureCompleteTheme(LayoutTheme theme)
    {
        foreach (var asset in VisualAssets.All)
        {
            if (!theme.Assets.ContainsKey(asset.Key))
            {
                theme.Assets[asset.Key] = new ThemeAssetSetting
                {
                    FileName = asset.DefaultFileName,
                    Mode = asset.DefaultMode,
                    Opacity = asset.DefaultOpacity
                };
            }
        }
    }

    private LayoutTheme GetActiveTheme() => _store.Themes.First(theme =>
        string.Equals(theme.Name, _store.ActiveThemeName, StringComparison.OrdinalIgnoreCase));

    private void ApplyActiveTheme() => Apply(GetActiveTheme());

    private static void Apply(LayoutTheme theme)
    {
        foreach (var asset in VisualAssets.All)
        {
            if (!theme.Assets.TryGetValue(asset.Key, out var setting))
                continue;

            asset.FileName = setting.FileName;
            asset.Mode = setting.Mode;
            asset.Opacity = Math.Clamp(setting.Opacity, 0d, 1d);
        }

        VisualAssets.NotifyChanged();
    }

    private string GetUniqueName(string baseName)
    {
        var candidate = baseName;
        var suffix = 2;
        while (_store.Themes.Any(theme => string.Equals(theme.Name, candidate, StringComparison.OrdinalIgnoreCase)))
            candidate = $"{baseName} {suffix++}";
        return candidate;
    }

    private void SaveStore()
    {
        Directory.CreateDirectory(_settingsDirectory);
        File.WriteAllText(_storePath, JsonSerializer.Serialize(_store, _jsonOptions));
    }
}
