using System.Windows;
using myspace.database.entities;

namespace myspace.screen;

public partial class RescheduleWindow : Window
{
    public RescheduleWindow(PersonalTask task)
    {
        InitializeComponent();
        DefaultTime = DateTime.Now;
        TaskNameText.Text = task.Name;
        NewDateTimePicker.SelectedDateTime = task.StartTimestamp;
    }

    public DateTime DefaultTime { get; }

    public DateTime? SelectedDateTime => NewDateTimePicker.SelectedDateTime;

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (!SelectedDateTime.HasValue)
        {
            ValidationText.Text = "Choose a date and time.";
            return;
        }

        DialogResult = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
