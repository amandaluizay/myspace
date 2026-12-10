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

    private readonly DashboardBlock[] _blockOrder =
    {
        DashboardBlock.Calendar,
        DashboardBlock.Todo,
        DashboardBlock.Empty
    };

    private bool _nightSurfacesEnabled;
    private bool _todoDragArmed;
    private bool _compactLayout;
    private Point _dragStartPoint;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly NotificationScheduler _notificationScheduler;
    private readonly LayoutThemeService _themeService;

    public MainWindow(
        MainViewModel viewModel,
        IServiceScopeFactory scopeFactory,
        NotificationScheduler notificationScheduler,
        LayoutThemeService themeService)
    {
        _scopeFactory = scopeFactory;
        _notificationScheduler = notificationScheduler;
        _themeService = themeService;
        InitializeComponent();
        SizeChanged += (_, _) => UpdateResponsiveLayout();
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
        Loaded += async (_, _) =>
        {
            UpdateResponsiveLayout();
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
        if (_compactLayout)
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
        if (_compactLayout)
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

    private void UpdateResponsiveLayout()
    {
        var compact = ActualWidth < 1450;
        MainContentGrid.MinHeight = compact ? 0 : Math.Max(620, ContentScrollViewer.ActualHeight - 42);
        MainContentGrid.Height = compact ? 1420 : double.NaN;
        ContentScrollViewer.VerticalScrollBarVisibility = compact
            ? ScrollBarVisibility.Auto
            : ScrollBarVisibility.Disabled;

        if (_compactLayout == compact && IsLoaded)
            return;

        _compactLayout = compact;
        var contentColumns = MainContentGrid.ColumnDefinitions;
        contentColumns[0].Width = new GridLength(compact ? 220 : 260);

        if (compact)
        {
            WorkspaceGrid.AllowDrop = false;
            WorkspaceGrid.MinWidth = 660;
            WorkspaceSlot0.Width = new GridLength(1, GridUnitType.Star);
            WorkspaceSlot1.Width = new GridLength(0);
            WorkspaceSlot2.Width = new GridLength(0);
            WorkspaceGrid.RowDefinitions[1].Height = GridLength.Auto;
            WorkspaceGrid.RowDefinitions[2].Height = GridLength.Auto;

            Grid.SetRow(CalendarSummaryBlock, 0);
            Grid.SetColumn(CalendarSummaryBlock, 0);
            Grid.SetRow(CalendarContentBlock, 1);
            Grid.SetColumn(CalendarContentBlock, 0);
            Grid.SetRow(TodoBlock, 2);
            Grid.SetRowSpan(TodoBlock, 1);
            Grid.SetColumn(TodoBlock, 0);
            Grid.SetRow(FeedbackToast, 2);
            Grid.SetRowSpan(FeedbackToast, 1);
            Grid.SetColumn(FeedbackToast, 0);
            TodoBlock.Width = 660;
            TodoBlock.Height = 620;
            TodoBlock.Margin = new Thickness(0, 18, 10, 0);
            CalendarContentBlock.Width = 660;
            EmptyBlock.Visibility = Visibility.Collapsed;
            return;
        }

        WorkspaceGrid.AllowDrop = true;
        WorkspaceGrid.MinWidth = 0;
        WorkspaceGrid.RowDefinitions[1].Height = new GridLength(1, GridUnitType.Star);
        WorkspaceGrid.RowDefinitions[2].Height = new GridLength(0);
        Grid.SetRow(CalendarSummaryBlock, 0);
        Grid.SetRow(CalendarContentBlock, 1);
        Grid.SetRow(TodoBlock, 0);
        Grid.SetRowSpan(TodoBlock, 2);
        Grid.SetRow(FeedbackToast, 0);
        Grid.SetRowSpan(FeedbackToast, 2);
        TodoBlock.Width = 550;
        TodoBlock.Height = double.NaN;
        TodoBlock.Margin = new Thickness(0, 0, 10, 0);
        CalendarContentBlock.Width = 660;
        EmptyBlock.Visibility = Visibility.Visible;
        ApplyDashboardOrder();
    }

    private enum DashboardBlock
    {
        Calendar,
        Todo,
        Empty
    }
}
