using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using myspace.application.interfaces;
using myspace.database.entities;
using myspace.domain.enums;
using myspace.screen.Configuration;
using myspace.screen.Controls;
using myspace.screen.Services;

namespace myspace.screen;

public partial class AdminWindow : Window
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly NotificationScheduler _notificationScheduler;
    private readonly LayoutThemeService _themeService;
    private readonly ObservableCollection<LayoutTheme> _themes = [];
    private IReadOnlyList<ThemeImageOption> _images = [];
    private LayoutTheme? _draftTheme;
    private bool _syncingThemeEditor;

    public AdminWindow(
        IServiceScopeFactory scopeFactory,
        NotificationScheduler notificationScheduler,
        LayoutThemeService themeService)
    {
        _scopeFactory = scopeFactory;
        _notificationScheduler = notificationScheduler;
        _themeService = themeService;
        InitializeComponent();
        DataContext = this;
        ThemeList.ItemsSource = _themes;
        AssetAreaCombo.ItemsSource = VisualAssets.All;
        DisplayModeCombo.ItemsSource = Enum.GetValues<VisualAssets.DisplayMode>();
        RefreshImageLibrary();
        ReloadThemes(_themeService.ActiveThemeName);
        Loaded += async (_, _) => await LoadTasksAsync();
        Closing += (_, _) => _themeService.RestoreActiveTheme();
    }

    public ObservableCollection<PersonalTask> Tasks { get; } = [];

    private async Task LoadTasksAsync()
    {
        SetBusy(true);
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var tasks = await scope.ServiceProvider
                .GetRequiredService<IPersonalTaskService>()
                .GetAllTasksAsync(CancellationToken.None);

            Tasks.Clear();
            foreach (var task in tasks.OrderByDescending(task => task.StartTimestamp ?? task.CreatedTimestamp))
                Tasks.Add(task);

            StatusText.Text = $"{Tasks.Count} task{(Tasks.Count == 1 ? "" : "s")}. Double-click a cell to edit it.";
        }
        catch (Exception exception)
        {
            StatusText.Text = $"Could not load tasks: {exception.Message}";
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        TasksGrid.CommitEdit(DataGridEditingUnit.Cell, true);
        TasksGrid.CommitEdit(DataGridEditingUnit.Row, true);
        if (TasksGrid.SelectedItem is not PersonalTask task)
        {
            StatusText.Text = "Select a task to save.";
            return;
        }

        SetBusy(true);
        try
        {
            task.ModifiedTimestamp = DateTime.Now;
            using var scope = _scopeFactory.CreateScope();
            var result = await scope.ServiceProvider
                .GetRequiredService<IPersonalTaskService>()
                .UpdatePersonalTaskAsync(task, CancellationToken.None);
            StatusText.Text = result.Message;
            if (result.IsSuccess)
            {
                await _notificationScheduler.SynchronizeTaskAsync(task.Id);
                await LoadTasksAsync();
            }
        }
        catch (Exception exception)
        {
            StatusText.Text = $"Could not save the task: {exception.Message}";
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (TasksGrid.SelectedItem is not PersonalTask task)
        {
            StatusText.Text = "Select a task to delete.";
            return;
        }

        var confirmation = MessageBox.Show(this, $"Delete the task '{task.Name}' permanently?", "Delete task",
            MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
        if (confirmation != MessageBoxResult.Yes) return;

        SetBusy(true);
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var taskService = scope.ServiceProvider.GetRequiredService<IPersonalTaskService>();
            var isCurrentParent = task.TaskType == ETaskType.Current && !task.ParentTaskId.HasValue;
            var taskIds = isCurrentParent
                ? await taskService.GetCurrentTaskFamilyIdsAsync(task.Id, CancellationToken.None)
                : [task.Id];
            await _notificationScheduler.CancelTasksAsync(taskIds, CancellationToken.None);
            if (isCurrentParent)
                await taskService.DeleteCurrentTaskAsync(task.Id, CancellationToken.None);
            else
                await taskService.DeleteTasksAsync(taskIds, CancellationToken.None);
            await LoadTasksAsync();
            StatusText.Text = taskIds.Count == 1
                ? "Task deleted. Its notification was canceled."
                : $"Task and {taskIds.Count - 1} recurring occurrence(s) deleted. Their notifications were canceled.";
        }
        catch (Exception exception)
        {
            StatusText.Text = $"Could not delete the task: {exception.Message}";
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void DeleteAllButton_Click(object sender, RoutedEventArgs e)
    {
        if (Tasks.Count == 0)
        {
            StatusText.Text = "There are no tasks to delete.";
            return;
        }

        var confirmation = MessageBox.Show(this,
            $"Delete all {Tasks.Count} tasks permanently? This action cannot be undone.",
            "Delete all tasks", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
        if (confirmation != MessageBoxResult.Yes) return;

        SetBusy(true);
        try
        {
            var taskIds = Tasks.Select(task => task.Id).ToArray();
            using var scope = _scopeFactory.CreateScope();
            var taskService = scope.ServiceProvider.GetRequiredService<IPersonalTaskService>();
            await _notificationScheduler.CancelTasksAsync(taskIds, CancellationToken.None);
            await taskService.DeleteTasksAsync(taskIds, CancellationToken.None);
            await LoadTasksAsync();
            StatusText.Text = "All tasks were deleted.";
        }
        catch (Exception exception)
        {
            StatusText.Text = $"Could not delete all tasks: {exception.Message}";
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void ReloadButton_Click(object sender, RoutedEventArgs e) => await LoadTasksAsync();

    private void ThemeList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ThemeList.SelectedItem is not LayoutTheme theme) return;
        _draftTheme = theme.Clone();
        LoadDraftIntoEditor();
    }

    private void NewThemeButton_Click(object sender, RoutedEventArgs e)
    {
        ThemeList.SelectedItem = null;
        _draftTheme = _themeService.CreateDraft();
        LoadDraftIntoEditor();
        StatusText.Text = "New theme created. Choose images, then save it.";
    }

    private void DeleteThemeButton_Click(object sender, RoutedEventArgs e)
    {
        if (ThemeList.SelectedItem is not LayoutTheme theme)
        {
            StatusText.Text = "Select a saved theme to delete.";
            return;
        }

        if (!_themeService.Delete(theme.Name))
        {
            StatusText.Text = "At least one theme must remain.";
            return;
        }

        ReloadThemes(_themeService.ActiveThemeName);
        StatusText.Text = "Theme deleted.";
    }

    private void ThemeNameText_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_syncingThemeEditor || _draftTheme is null) return;
        _draftTheme.Name = ThemeNameText.Text;
    }

    private void AssetAreaCombo_SelectionChanged(object sender, SelectionChangedEventArgs e) => LoadSelectedArea();

    private void ImageCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_syncingThemeEditor || CurrentSetting is null || ImageCombo.SelectedItem is not ThemeImageOption image) return;
        CurrentSetting.FileName = image.FileName;
        PreviewDraft();
    }

    private void DisplayModeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_syncingThemeEditor || CurrentSetting is null || DisplayModeCombo.SelectedItem is not VisualAssets.DisplayMode mode) return;
        CurrentSetting.Mode = mode;
        PreviewDraft();
    }

    private void OpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (OpacityText is null) return;
        OpacityText.Text = $"{OpacitySlider.Value:P0}";
        if (_syncingThemeEditor || CurrentSetting is null) return;
        CurrentSetting.Opacity = OpacitySlider.Value;
        PreviewDraft();
    }

    private void UploadImageButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Choose a layout image",
            Filter = "Images|*.png;*.jpg;*.jpeg",
            CheckFileExists = true,
            Multiselect = false
        };
        if (dialog.ShowDialog(this) != true) return;

        try
        {
            var uploadedPath = _themeService.UploadImage(dialog.FileName);
            RefreshImageLibrary();
            ImageCombo.SelectedItem = _images.First(image => image.FileName == uploadedPath);
            StatusText.Text = "Image uploaded to the MySpace library.";
        }
        catch (Exception exception)
        {
            StatusText.Text = $"Could not upload the image: {exception.Message}";
        }
    }

    private void ResetAreaButton_Click(object sender, RoutedEventArgs e)
    {
        if (_draftTheme is null || AssetAreaCombo.SelectedItem is not VisualAssets.Asset asset) return;
        _draftTheme.Assets[asset.Key] = new ThemeAssetSetting
        {
            FileName = asset.DefaultFileName,
            Mode = asset.DefaultMode,
            Opacity = asset.DefaultOpacity
        };
        LoadSelectedArea();
        PreviewDraft();
    }

    private void SaveThemeButton_Click(object sender, RoutedEventArgs e)
    {
        if (_draftTheme is null) return;
        if (string.IsNullOrWhiteSpace(ThemeNameText.Text))
        {
            StatusText.Text = "Enter a theme name.";
            return;
        }

        _draftTheme.Name = ThemeNameText.Text.Trim();
        try
        {
            _themeService.SaveAndApply(_draftTheme);
            ReloadThemes(_draftTheme.Name);
            StatusText.Text = $"Theme '{_draftTheme.Name}' saved and applied.";
        }
        catch (Exception exception)
        {
            StatusText.Text = $"Could not save the theme: {exception.Message}";
        }
    }

    private ThemeAssetSetting? CurrentSetting =>
        _draftTheme is not null && AssetAreaCombo.SelectedItem is VisualAssets.Asset asset &&
        _draftTheme.Assets.TryGetValue(asset.Key, out var setting)
            ? setting
            : null;

    private void LoadDraftIntoEditor()
    {
        if (_draftTheme is null) return;
        _syncingThemeEditor = true;
        ThemeNameText.Text = _draftTheme.Name;
        AssetAreaCombo.SelectedIndex = AssetAreaCombo.SelectedIndex < 0 ? 0 : AssetAreaCombo.SelectedIndex;
        _syncingThemeEditor = false;
        LoadSelectedArea();
        _themeService.Preview(_draftTheme);
    }

    private void LoadSelectedArea()
    {
        if (CurrentSetting is not { } setting) return;
        _syncingThemeEditor = true;
        ImageCombo.SelectedItem = _images.FirstOrDefault(image =>
            string.Equals(image.FileName, setting.FileName, StringComparison.OrdinalIgnoreCase)) ?? _images[0];
        DisplayModeCombo.SelectedItem = setting.Mode;
        OpacitySlider.Value = setting.Opacity;
        OpacityText.Text = $"{setting.Opacity:P0}";
        _syncingThemeEditor = false;
        UpdatePreviewImage(setting);
    }

    private void PreviewDraft()
    {
        if (_draftTheme is null || CurrentSetting is not { } setting) return;
        _themeService.Preview(_draftTheme);
        UpdatePreviewImage(setting);
    }

    private void UpdatePreviewImage(ThemeAssetSetting setting)
    {
        PreviewImage.Source = null;
        PreviewPlaceholder.Visibility = Visibility.Visible;
        var path = AssetSlot.ResolveAssetPath(setting.FileName);
        if (path is null) return;

        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(path, UriKind.Absolute);
            image.EndInit();
            image.Freeze();
            PreviewImage.Source = image;
            PreviewImage.Opacity = setting.Opacity;
            PreviewImage.Stretch = setting.Mode switch
            {
                VisualAssets.DisplayMode.Fit => Stretch.Uniform,
                VisualAssets.DisplayMode.Center => Stretch.None,
                VisualAssets.DisplayMode.Stretch => Stretch.Fill,
                _ => Stretch.UniformToFill
            };
            PreviewPlaceholder.Visibility = Visibility.Collapsed;
        }
        catch (IOException)
        {
            StatusText.Text = "The selected image could not be previewed.";
        }
    }

    private void RefreshImageLibrary()
    {
        _images = _themeService.GetAvailableImages();
        ImageCombo.ItemsSource = _images;
    }

    private void ReloadThemes(string selectName)
    {
        _themes.Clear();
        foreach (var theme in _themeService.Themes) _themes.Add(theme);
        ThemeList.SelectedItem = _themes.FirstOrDefault(theme =>
            string.Equals(theme.Name, selectName, StringComparison.OrdinalIgnoreCase));
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void TasksGrid_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
    {
        if (e.PropertyName == nameof(PersonalTask.RescheduledTask))
        {
            e.Cancel = true;
            return;
        }
        if (e.PropertyName == nameof(PersonalTask.Id)) e.Column.IsReadOnly = true;
    }

    private void SetBusy(bool isBusy)
    {
        TasksGrid.IsEnabled = !isBusy;
        System.Windows.Input.Mouse.OverrideCursor = isBusy ? System.Windows.Input.Cursors.Wait : null;
    }
}
