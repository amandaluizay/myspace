using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using myspace.screen.Configuration;

namespace myspace.screen.Controls;

public partial class AssetSlot : UserControl
{
    private static readonly string[] SupportedExtensions = [".png", ".jpg", ".jpeg"];

    public static readonly DependencyProperty AssetProperty = DependencyProperty.Register(
        nameof(Asset),
        typeof(VisualAssets.Asset),
        typeof(AssetSlot),
        new PropertyMetadata(null, OnAssetChanged));

    public static readonly DependencyProperty PlaceholderTextProperty = DependencyProperty.Register(
        nameof(PlaceholderText),
        typeof(string),
        typeof(AssetSlot),
        new PropertyMetadata("<some element here>"));

    public static readonly DependencyProperty ShowPlaceholderProperty = DependencyProperty.Register(
        nameof(ShowPlaceholder),
        typeof(bool),
        typeof(AssetSlot),
        new PropertyMetadata(true));

    public static readonly DependencyProperty FramelessProperty = DependencyProperty.Register(
        nameof(Frameless),
        typeof(bool),
        typeof(AssetSlot),
        new PropertyMetadata(false));

    public AssetSlot()
    {
        InitializeComponent();
        Loaded += AssetSlot_Loaded;
        Unloaded += AssetSlot_Unloaded;
    }

    private void AssetSlot_Loaded(object sender, RoutedEventArgs e)
    {
        VisualAssets.Changed -= VisualAssets_Changed;
        VisualAssets.Changed += VisualAssets_Changed;
        LoadAsset();
    }

    private void AssetSlot_Unloaded(object sender, RoutedEventArgs e) =>
        VisualAssets.Changed -= VisualAssets_Changed;

    private void VisualAssets_Changed(object? sender, EventArgs e) => LoadAsset();

    public VisualAssets.Asset? Asset
    {
        get => (VisualAssets.Asset?)GetValue(AssetProperty);
        set => SetValue(AssetProperty, value);
    }

    public string PlaceholderText
    {
        get => (string)GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public bool ShowPlaceholder
    {
        get => (bool)GetValue(ShowPlaceholderProperty);
        set => SetValue(ShowPlaceholderProperty, value);
    }

    public bool Frameless
    {
        get => (bool)GetValue(FramelessProperty);
        set => SetValue(FramelessProperty, value);
    }

    private static void OnAssetChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        if (dependencyObject is AssetSlot { IsLoaded: true } slot) slot.LoadAsset();
    }

    private void LoadAsset()
    {
        ResetPresentation();

        var path = ResolveAssetPath(Asset?.FileName);
        if (path is null) return;

        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(path, UriKind.Absolute);
            image.EndInit();
            image.Freeze();

            ApplyDisplayMode(image, Asset!.Mode);
            AssetImage.Opacity = Math.Clamp(Asset.Opacity, 0d, 1d);
            Placeholder.Visibility = Visibility.Collapsed;
        }
        catch (IOException)
        {
            // Keep the configured placeholder when the file cannot be read.
        }
        catch (NotSupportedException)
        {
            // Keep the configured placeholder when the file is not a supported image.
        }
    }

    private void ResetPresentation()
    {
        Frame.Background = Frameless ? Brushes.Transparent : (Brush)FindResource("PalePinkBrush");
        Frame.BorderThickness = Frameless ? new Thickness(0) : new Thickness(1);
        Frame.CornerRadius = Frameless ? new CornerRadius(0) : new CornerRadius(6);
        AssetImage.Source = null;
        AssetImage.Opacity = 1d;
        AssetImage.Stretch = Stretch.UniformToFill;
        Placeholder.Visibility = ShowPlaceholder ? Visibility.Visible : Visibility.Collapsed;
    }

    public static string? ResolveAssetPath(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return null;

        if (Path.IsPathFullyQualified(fileName))
        {
            var fullPath = Path.GetFullPath(fileName);
            var userAssetsDirectory = Path.GetFullPath(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MySpace",
                "ThemeAssets"));
            if (fullPath.StartsWith(userAssetsDirectory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
                File.Exists(fullPath) && SupportedExtensions.Contains(Path.GetExtension(fullPath), StringComparer.OrdinalIgnoreCase))
                return fullPath;

            return null;
        }

        var assetsDirectory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "Assets"));
        var directPath = Path.GetFullPath(Path.Combine(assetsDirectory, fileName));
        if (!directPath.StartsWith(assetsDirectory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            return null;

        if (File.Exists(directPath)) return directPath;
        if (!string.IsNullOrEmpty(Path.GetExtension(fileName))) return null;

        foreach (var extension in SupportedExtensions)
        {
            var candidate = directPath + extension;
            if (File.Exists(candidate)) return candidate;
        }

        return null;
    }

    private void ApplyDisplayMode(BitmapImage image, VisualAssets.DisplayMode mode)
    {
        if (mode == VisualAssets.DisplayMode.Tile)
        {
            var dpiX = image.DpiX > 0 ? image.DpiX : 96d;
            var dpiY = image.DpiY > 0 ? image.DpiY : 96d;
            var width = image.PixelWidth * 96d / dpiX;
            var height = image.PixelHeight * 96d / dpiY;

            Frame.Background = new ImageBrush(image)
            {
                TileMode = TileMode.Tile,
                ViewportUnits = BrushMappingMode.Absolute,
                Viewport = new Rect(0, 0, width, height),
                Stretch = Stretch.Fill,
                Opacity = Math.Clamp(Asset?.Opacity ?? 1d, 0d, 1d)
            };
            return;
        }

        AssetImage.Source = image;
        AssetImage.Stretch = mode switch
        {
            VisualAssets.DisplayMode.Fill => Stretch.UniformToFill,
            VisualAssets.DisplayMode.Fit => Stretch.Uniform,
            VisualAssets.DisplayMode.Stretch => Stretch.Fill,
            VisualAssets.DisplayMode.Center => Stretch.None,
            _ => Stretch.UniformToFill
        };
    }
}
