using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using myspace.application.interfaces;
using myspace.database.entities;
using myspace.screen.Services;

namespace myspace.screen;

public partial class AdminWindow : Window
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly NotificationScheduler _notificationScheduler;

    public AdminWindow(
        IServiceScopeFactory scopeFactory,
        NotificationScheduler notificationScheduler)
    {
        _scopeFactory = scopeFactory;
        _notificationScheduler = notificationScheduler;
        InitializeComponent();
        DataContext = this;
        Loaded += async (_, _) => await LoadTasksAsync();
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

        var confirmation = MessageBox.Show(
            this,
            $"Delete the task '{task.Name}' permanently?",
            "Delete task",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);
        if (confirmation != MessageBoxResult.Yes)
            return;

        SetBusy(true);
        try
        {
            using var scope = _scopeFactory.CreateScope();
            await _notificationScheduler.CancelTasksAsync([task.Id], CancellationToken.None);
            await scope.ServiceProvider
                .GetRequiredService<IPersonalTaskService>()
                .DeleteTasksAsync([task.Id], CancellationToken.None);
            await LoadTasksAsync();
            StatusText.Text = "Task deleted.";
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

        var confirmation = MessageBox.Show(
            this,
            $"Delete all {Tasks.Count} tasks permanently? This action cannot be undone.",
            "Delete all tasks",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);
        if (confirmation != MessageBoxResult.Yes)
            return;

        SetBusy(true);
        try
        {
            var taskIds = Tasks.Select(task => task.Id).ToArray();
            using var scope = _scopeFactory.CreateScope();
            await _notificationScheduler.CancelTasksAsync(taskIds, CancellationToken.None);
            await scope.ServiceProvider
                .GetRequiredService<IPersonalTaskService>()
                .DeleteTasksAsync(taskIds, CancellationToken.None);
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

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void TasksGrid_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
    {
        if (e.PropertyName == nameof(PersonalTask.RescheduledTask))
        {
            e.Cancel = true;
            return;
        }

        if (e.PropertyName == nameof(PersonalTask.Id))
            e.Column.IsReadOnly = true;
    }

    private void SetBusy(bool isBusy)
    {
        TasksGrid.IsEnabled = !isBusy;
        System.Windows.Input.Mouse.OverrideCursor = isBusy ? System.Windows.Input.Cursors.Wait : null;
    }
}
