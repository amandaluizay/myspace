using System.Windows;
using System.Windows.Controls;
using myspace.database.entities;
using myspace.domain.enums;

namespace myspace.screen.Controls;

public partial class TodayTodoList : UserControl
{
    public TodayTodoList()
    {
        InitializeComponent();
    }

    public event EventHandler<TaskCompletionChangedEventArgs>? TaskCompletionChanged;
    public event EventHandler<TaskRescheduleRequestedEventArgs>? TaskRescheduleRequested;
    public event EventHandler<TaskDeleteRequestedEventArgs>? TaskDeleteRequested;

    private void TaskCheckBox_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not CheckBox { DataContext: PersonalTask task } checkBox)
            return;

        var isCompleted = checkBox.IsChecked == true;
        checkBox.IsChecked = task.Status == ETaskStatus.Completed;
        TaskCompletionChanged?.Invoke(this, new TaskCompletionChangedEventArgs(task, isCompleted));
        e.Handled = true;
    }

    private void RescheduleMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Parent: ContextMenu contextMenu } ||
            contextMenu.PlacementTarget is not FrameworkElement { DataContext: PersonalTask task })
            return;

        TaskRescheduleRequested?.Invoke(this, new TaskRescheduleRequestedEventArgs(task));
    }

    private void DeleteMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Parent: ContextMenu contextMenu } ||
            contextMenu.PlacementTarget is not FrameworkElement { DataContext: PersonalTask task })
            return;

        TaskDeleteRequested?.Invoke(this, new TaskDeleteRequestedEventArgs(task));
    }
}

public sealed class TaskCompletionChangedEventArgs(PersonalTask task, bool isCompleted) : EventArgs
{
    public PersonalTask Task { get; } = task;
    public bool IsCompleted { get; } = isCompleted;
}

public sealed class TaskRescheduleRequestedEventArgs(PersonalTask task) : EventArgs
{
    public PersonalTask Task { get; } = task;
}

public sealed class TaskDeleteRequestedEventArgs(PersonalTask task) : EventArgs
{
    public PersonalTask Task { get; } = task;
}
