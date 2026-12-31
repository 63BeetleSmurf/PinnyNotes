using PinnyNotes.WpfUi.Commands;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PinnyNotes.WpfUi.ViewModels;

public class ReminderDialogueViewModel : INotifyPropertyChanged
{
    private bool _isUpdate = false;

    public ReminderDialogueViewModel(DateTime? reminderTrigger)
    {
        _isUpdate = (reminderTrigger is not null);

        OkCommand = new(() => { CloseAction?.Invoke(true); }, () => ReminderTrigger > DateTime.Now);
        CancelCommand = new(() => { CloseAction?.Invoke(false); });

        DateTime displayDate = reminderTrigger ?? DateTime.Now.AddHours(1);

        TriggerDate = displayDate.Date;
        TriggerHour = displayDate.ToString("HH");
        TriggerMinute = displayDate.ToString("mm");
    }

    public RelayCommand OkCommand { get; }
    public RelayCommand CancelCommand { get; }

    public Action<bool>? CloseAction { get; set; }

    public string WindowTitle => (_isUpdate) ? "Update Reminder" : "Set Reminder";
    public string OkButtonText => (_isUpdate) ? "Update" : "Set";

    public DateTime? TriggerDate { get; set => SetTriggerProperty(ref field, value); }
    public string TriggerHour { get; set => SetTriggerProperty(ref field, value); } = "";
    public string TriggerMinute { get; set => SetTriggerProperty(ref field, value); } = "";

    public DateTime? ReminderTrigger
    {
        get
        {
            if (TriggerDate is null
                || !int.TryParse(TriggerHour, out int hour) || hour is < 0 or > 23
                || !int.TryParse(TriggerMinute, out int minute) || minute is < 0 or > 59)
            {
                return null;
            }

            return TriggerDate.Value.Date.AddHours(hour).AddMinutes(minute);
        }
    }

    public string ErrorMessage
    {
        get
        {
            if (ReminderTrigger is null)
            {
                return "Enter a valid date and time.";
            }

            return (ReminderTrigger <= DateTime.Now) ? "Choose a time in the future." : "";
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void SetTriggerProperty<T>(ref T storage, T value, [CallerMemberName] string? propertyName = null)
    {
        if (SetProperty(ref storage, value, propertyName))
        {
            OnPropertyChanged(nameof(ErrorMessage));
            OkCommand.RaiseCanExecuteChanged();
        }
    }

    private bool SetProperty<T>(ref T storage, T value, [CallerMemberName] string? propertyName = null)
    {
        if (Equals(storage, value))
            return false;

        storage = value;
        OnPropertyChanged(propertyName);

        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
