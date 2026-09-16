using System.ComponentModel;
using myspace.application.helpers;

namespace myspace.screen.ViewModels;

public sealed class WeekdayOption(ECronWeekday day, string label) : INotifyPropertyChanged
{
    private bool _isSelected;

    public event PropertyChangedEventHandler? PropertyChanged;
    public ECronWeekday Day { get; } = day;
    public string Label { get; } = label;

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
                return;

            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }
}
