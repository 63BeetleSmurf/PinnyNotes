using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace PinnyNotes.WpfUi.ViewModels;

public partial class ReminderDialogueViewModel : ObservableObject
{
    private bool _isUpdate = false;

    public ReminderDialogueViewModel(DateTime? reminderTrigger)
    {
        _isUpdate = (reminderTrigger is not null);

        DateTime displayDate = reminderTrigger ?? DateTime.Now.AddHours(1);

        TriggerDate = displayDate.Date;
        TriggerHour = displayDate.ToString("HH");
        TriggerMinute = displayDate.ToString("mm");
    }

    public Action<bool>? CloseAction { get; set; }

    public string WindowTitle => (_isUpdate) ? "Update Reminder" : "Set Reminder";
    public string OkButtonText => (_isUpdate) ? "Update" : "Set";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ErrorMessage))]
    [NotifyCanExecuteChangedFor(nameof(OkCommand))]
    public partial DateTime? TriggerDate { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ErrorMessage))]
    [NotifyCanExecuteChangedFor(nameof(OkCommand))]
    public partial string TriggerHour { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ErrorMessage))]
    [NotifyCanExecuteChangedFor(nameof(OkCommand))]
    public partial string TriggerMinute { get; set; } = "";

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

    private bool CanOk()
        => ReminderTrigger > DateTime.Now;

    [RelayCommand(CanExecute = nameof(CanOk))]
    private void Ok()
        => CloseAction?.Invoke(true);

    [RelayCommand]
    private void Cancel()
        => CloseAction?.Invoke(false);
}
