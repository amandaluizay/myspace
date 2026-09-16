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

    private void TaskCheckBox_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not CheckBox { DataContext: PersonalTask task } checkBox)
            return;

        var isCompleted = checkBox.IsChecked == true;
        checkBox.IsChecked = task.Status == ETaskStatus.Completed;
        TaskCompletionChanged?.Invoke(this, new TaskCompletionChangedEventArgs(task, isCompleted));
        e.Handled = true;
    }
}

public sealed class TaskCompletionChangedEventArgs(PersonalTask task, bool isCompleted) : EventArgs
{
    public PersonalTask Task { get; } = task;
    public bool IsCompleted { get; } = isCompleted;
}
