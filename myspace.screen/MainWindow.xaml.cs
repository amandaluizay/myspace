using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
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
    private Point _dragStartPoint;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        Loaded += async (_, _) => await viewModel.InitializeAsync();
    }

    private void ThemeToggleButton_Click(object sender, RoutedEventArgs e)
    {
        _nightSurfacesEnabled = !_nightSurfacesEnabled;

        if (_nightSurfacesEnabled)
        {
            SetSurfaceResource("SurfaceBrush", "#FF17201B");
            SetSurfaceResource("SurfaceOverlayBrush", "#E617201B");
            SetSurfaceResource("SurfaceStrongOverlayBrush", "#E617201B");
            SetSurfaceResource("CalendarSurfaceBrush", "#FF202A23");
            SetSurfaceResource("SurfaceForegroundBrush", "#FFF4FFF8");
            SetSurfaceResource("SurfaceMutedBrush", "#FFC2D7C8");
            InnerNightOverlay.Visibility = Visibility.Visible;
            ThemeToggleButton.Content = "☀";
            ThemeToggleButton.ToolTip = "Use light surfaces";
            return;
        }

        SetSurfaceResource("SurfaceBrush", "#FFFFFBFD");
        SetSurfaceResource("SurfaceOverlayBrush", "#D9FFFBFD");
        SetSurfaceResource("SurfaceStrongOverlayBrush", "#CFFFFFFD");
        SetSurfaceResource("CalendarSurfaceBrush", "#FFFFFCF5");
        SetSurfaceResource("SurfaceForegroundBrush", "#FF351428");
        SetSurfaceResource("SurfaceMutedBrush", "#FF765568");
        InnerNightOverlay.Visibility = Visibility.Collapsed;
        ThemeToggleButton.Content = "☾";
        ThemeToggleButton.ToolTip = "Use night surfaces";
    }

    private void SetSurfaceResource(string key, string color) =>
        Resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));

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
