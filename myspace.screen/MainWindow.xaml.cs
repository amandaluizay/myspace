using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Extensions.DependencyInjection;
using myspace.screen.Services;
using myspace.screen.ViewModels;

namespace myspace.screen;

public partial class MainWindow : Window
{
    private const string DashboardDragFormat = "myspace/dashboard-block";
    private const double DashboardDesignWidth = 1508;
    private const double DashboardDesignHeight = 744;

    private readonly DashboardBlock[] _blockOrder =
    {
        DashboardBlock.Calendar,
        DashboardBlock.Todo,
        DashboardBlock.Empty
    };

    private bool _nightSurfacesEnabled;
    private bool _todoDragArmed;
    private bool _isDashboardAutoScaled;
    private Point _dragStartPoint;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly NotificationScheduler _notificationScheduler;
    private readonly LayoutThemeService _themeService;

    public MainWindow(
        MainViewModel viewModel,
        IServiceScopeFactory scopeFactory,
        NotificationScheduler notificationScheduler,
        DeleteTaskBackgroundService deleteTaskBackgroundService,
        LayoutThemeService themeService)
    {
        _scopeFactory = scopeFactory;
        _notificationScheduler = notificationScheduler;
        _themeService = themeService;
        InitializeComponent();
        DataContext = viewModel;
        MonthCalendarBlock.DisplayMonthChanged += async (_, month) => await viewModel.LoadCalendarMonthAsync(month);
        MonthCalendarBlock.DaySelected += async (_, date) => await viewModel.LoadTasksForDateAsync(date);
        MonthCalendarBlock.DayDoubleClicked += (_, date) => viewModel.OpenAddTaskForDate(date);
        TodoBlock.TaskCompletionChanged += async (_, args) => await viewModel.SetTaskCompletedAsync(args.Task, args.IsCompleted);
        TodoBlock.TaskRescheduleRequested += async (_, args) =>
        {
            var dialog = new RescheduleWindow(args.Task) { Owner = this };
            if (dialog.ShowDialog() == true && dialog.SelectedDateTime.HasValue)
                await viewModel.RescheduleTaskAsync(args.Task, dialog.SelectedDateTime.Value);
        };
        TodoBlock.TaskDeleteRequested += async (_, args) =>
        {
            var confirmation = MessageBox.Show(
                this,
                $"Delete '{args.Task.Name}' and every task in the same recurrence?",
                "Delete task",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning,
                MessageBoxResult.No);

            if (confirmation == MessageBoxResult.Yes)
                await viewModel.QueueTaskDeletionAsync(args.Task);
        };
        deleteTaskBackgroundService.TasksDeleted += async (_, _) =>
        {
            var refreshTask = await Dispatcher.InvokeAsync(viewModel.RefreshAfterAdminAsync);
            await refreshTask;
        };
        Loaded += async (_, _) =>
        {
            await viewModel.InitializeAsync();
            await viewModel.LoadCalendarMonthAsync(MonthCalendarBlock.DisplayMonth);
        };
    }

    private async void AdminTasksButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel)
            return;

        var adminWindow = new AdminWindow(_scopeFactory, _notificationScheduler, _themeService) { Owner = this };
        adminWindow.ShowDialog();
        await viewModel.RefreshAfterAdminAsync();
    }

    private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || DataContext is not MainViewModel { ShowEditor: true } viewModel)
            return;

        if (viewModel.CancelCommand.CanExecute(null))
            viewModel.CancelCommand.Execute(null);

        e.Handled = true;
    }

    private void AddTaskModal_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is not true)
            return;

        Dispatcher.BeginInvoke(() =>
        {
            TaskNameTextBox.Focus();
            Keyboard.Focus(TaskNameTextBox);
        });
    }

    private void DashboardScaleHost_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (DashboardScaleHost.ActualWidth <= 0 || DashboardScaleHost.ActualHeight <= 0)
            return;

        var scale = Math.Min(
            1,
            Math.Min(
                DashboardScaleHost.ActualWidth / DashboardDesignWidth,
                DashboardScaleHost.ActualHeight / DashboardDesignHeight));

        if (scale >= 1)
        {
            _isDashboardAutoScaled = false;
            MainContentGrid.LayoutTransform = Transform.Identity;
            MainContentGrid.Width = double.NaN;
            MainContentGrid.Height = double.NaN;
            MainContentGrid.HorizontalAlignment = HorizontalAlignment.Stretch;
            MainContentGrid.VerticalAlignment = VerticalAlignment.Stretch;
            ApplyDashboardOrder();
            return;
        }

        _isDashboardAutoScaled = true;
        MainContentGrid.Width = Math.Max(
            DashboardDesignWidth,
            DashboardScaleHost.ActualWidth / scale);
        MainContentGrid.Height = DashboardDesignHeight;
        MainContentGrid.HorizontalAlignment = HorizontalAlignment.Center;
        MainContentGrid.VerticalAlignment = VerticalAlignment.Center;
        MainContentGrid.LayoutTransform = new ScaleTransform(scale, scale);

        for (var index = 0; index < _blockOrder.Length; index++)
        {
            var column = WorkspaceGrid.ColumnDefinitions[index];
            column.Width = _blockOrder[index] switch
            {
                DashboardBlock.Calendar => new GridLength(670, GridUnitType.Star),
                DashboardBlock.Todo => new GridLength(560, GridUnitType.Star),
                _ => new GridLength(0)
            };
        }
    }

    private void TimeComboBox_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not ComboBox comboBox || comboBox.Items.Count == 0)
            return;

        var current = comboBox.SelectedIndex;
        if (current < 0 && int.TryParse(comboBox.Text, out var typedValue))
            current = Math.Clamp(typedValue, 0, comboBox.Items.Count - 1);
        if (current < 0)
            current = 0;

        comboBox.SelectedIndex = Math.Clamp(current + (e.Delta < 0 ? 1 : -1), 0, comboBox.Items.Count - 1);
        e.Handled = true;
    }

    private void ThemeToggleButton_Click(object sender, RoutedEventArgs e)
    {
        _nightSurfacesEnabled = !_nightSurfacesEnabled;

        if (_nightSurfacesEnabled)
        {
            SetSurfaceResource("SurfaceBrush", "#FF201A24");
            SetSurfaceResource("SurfaceOverlayBrush", "#D9241C29");
            SetSurfaceResource("SurfaceStrongOverlayBrush", "#F4261E2D");
            SetSurfaceResource("CalendarSurfaceBrush", "#FF2A2130");
            SetSurfaceResource("SurfaceForegroundBrush", "#FFFFF7FB");
            SetSurfaceResource("SurfaceMutedBrush", "#FFCDBBC7");
            SetSurfaceResource("HeaderBrush", "#FF2B222F");
            SetSurfaceResource("BlueHeaderBrush", "#FF392A3F");
            SetSurfaceResource("SummaryPanelBrush", "#FF241C29");
            SetSurfaceResource("TaskHeaderBrush", "#FF4A2B3F");
            SetSurfaceResource("TodoOverlayBrush", "#B31A141D");
            RootBackground.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF171219"));
            InnerNightOverlay.Visibility = Visibility.Visible;
            ThemeToggleButton.Content = "☀";
            ThemeToggleButton.ToolTip = "Use light surfaces";
            return;
        }

        SetSurfaceResource("SurfaceBrush", "#FFFFFDFE");
        SetSurfaceResource("SurfaceOverlayBrush", "#D9FFFBFD");
        SetSurfaceResource("SurfaceStrongOverlayBrush", "#F7FFFFFF");
        SetSurfaceResource("CalendarSurfaceBrush", "#FFFFFCFF");
        SetSurfaceResource("SurfaceForegroundBrush", "#FF1D1D1F");
        SetSurfaceResource("SurfaceMutedBrush", "#FF6E6E73");
        SetSurfaceResource("HeaderBrush", "#FFF7F3FA");
        SetSurfaceResource("BlueHeaderBrush", "#FFE8F1F4");
        SetSurfaceResource("TodoOverlayBrush", "#A6FFFDFE");
        Resources["SummaryPanelBrush"] = CreateSummaryPanelBackground();
        Resources["TaskHeaderBrush"] = CreateTaskHeaderBackground();
        RootBackground.Background = CreateLightBackground();
        InnerNightOverlay.Visibility = Visibility.Collapsed;
        ThemeToggleButton.Content = "☾";
        ThemeToggleButton.ToolTip = "Use night surfaces";
    }

    private void SetSurfaceResource(string key, string color) =>
        Resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));

    private static LinearGradientBrush CreateLightBackground()
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1)
        };
        brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#FFFFE7F0"), 0));
        brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#FFE2F4FF"), 0.42));
        brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#FFE9DFFF"), 0.74));
        brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#FFFFF0C9"), 1));
        return brush;
    }

    private static LinearGradientBrush CreateSummaryPanelBackground()
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1)
        };
        brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#F8FFFFFF"), 0));
        brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#F6EAF8FF"), 0.55));
        brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#F6F3ECFF"), 1));
        return brush;
    }

    private static LinearGradientBrush CreateTaskHeaderBackground()
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 0)
        };
        brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#FFFFDCE8"), 0));
        brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#FFFFEAF2"), 0.52));
        brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#FFECE3FF"), 1));
        return brush;
    }

    private void CalendarDragHandle_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e) =>
        _dragStartPoint = e.GetPosition(WorkspaceGrid);

    private void CalendarDragHandle_PreviewMouseMove(object sender, MouseEventArgs e) =>
        TryStartDashboardDrag(e, DashboardBlock.Calendar, true);

    private void TodoBlock_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _todoDragArmed = e.GetPosition(TodoBlock).Y <= 34;
        if (_todoDragArmed)
            _dragStartPoint = e.GetPosition(WorkspaceGrid);
    }

    private void TodoBlock_PreviewMouseMove(object sender, MouseEventArgs e) =>
        TryStartDashboardDrag(e, DashboardBlock.Todo, _todoDragArmed);

    private void TryStartDashboardDrag(MouseEventArgs e, DashboardBlock block, bool canDrag)
    {
        if (_isDashboardAutoScaled)
            return;

        if (!canDrag || e.LeftButton != MouseButtonState.Pressed)
            return;

        var current = e.GetPosition(WorkspaceGrid);
        if (Math.Abs(current.X - _dragStartPoint.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(current.Y - _dragStartPoint.Y) < SystemParameters.MinimumVerticalDragDistance)
            return;

        DragDrop.DoDragDrop(WorkspaceGrid, new DataObject(DashboardDragFormat, block), DragDropEffects.Move);
        _todoDragArmed = false;
    }

    private void WorkspaceGrid_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DashboardDragFormat) ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    private void WorkspaceGrid_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DashboardDragFormat) is not DashboardBlock draggedBlock)
            return;

        var sourceIndex = Array.IndexOf(_blockOrder, draggedBlock);
        var targetIndex = GetWorkspaceSlot(e.GetPosition(WorkspaceGrid).X);
        if (sourceIndex < 0 || sourceIndex == targetIndex)
            return;

        (_blockOrder[sourceIndex], _blockOrder[targetIndex]) =
            (_blockOrder[targetIndex], _blockOrder[sourceIndex]);
        ApplyDashboardOrder();
        e.Handled = true;
    }

    private int GetWorkspaceSlot(double x)
    {
        if (x < WorkspaceSlot0.ActualWidth)
            return 0;
        if (x < WorkspaceSlot0.ActualWidth + WorkspaceSlot1.ActualWidth)
            return 1;
        return 2;
    }

    private void ApplyDashboardOrder()
    {
        if (_isDashboardAutoScaled)
            return;

        var columns = new[] { WorkspaceSlot0, WorkspaceSlot1, WorkspaceSlot2 };

        for (var index = 0; index < _blockOrder.Length; index++)
        {
            var block = _blockOrder[index];
            columns[index].Width = block switch
            {
                DashboardBlock.Calendar => new GridLength(670),
                DashboardBlock.Todo => new GridLength(560),
                _ => new GridLength(1, GridUnitType.Star)
            };

            switch (block)
            {
                case DashboardBlock.Calendar:
                    Grid.SetColumn(CalendarSummaryBlock, index);
                    Grid.SetColumn(CalendarContentBlock, index);
                    break;
                case DashboardBlock.Todo:
                    Grid.SetColumn(TodoBlock, index);
                    Grid.SetColumn(FeedbackToast, index);
                    break;
                case DashboardBlock.Empty:
                    Grid.SetColumn(EmptyBlock, index);
                    break;
            }
        }
    }

    private enum DashboardBlock
    {
        Calendar,
        Todo,
        Empty
    }
}
