using CommunityToolkit.Mvvm.Messaging;
using PinnyNotes.Core.Enums;
using PinnyNotes.Core.Repositories;
using PinnyNotes.WpfUi.Messages;
using System.Windows.Threading;

namespace PinnyNotes.WpfUi.Services;

public class ReminderService : IRecipient<ApplicationActionMessage>, IRecipient<ReminderSetMessage>
{
    // DispatcherTimers max wait is about 24 days, so split up long waits.
    private static readonly TimeSpan MaxTimerInterval = TimeSpan.FromDays(1);

    private readonly IMessenger _messenger;
    private readonly NoteRepository _noteRepository;

    private DateTime? _nextReminderTrigger = null;
    private DispatcherTimer? _timer = null;

    public ReminderService(IMessenger messenger, NoteRepository noteRepository)
    {
        _messenger = messenger;
        _noteRepository = noteRepository;

        _messenger.RegisterAll(this);
    }

    public void Receive(ReminderSetMessage message)
    {
        if (_nextReminderTrigger is not null && message.ReminderTrigger > _nextReminderTrigger)
        {
            return;
        }

        SetReminder(message.ReminderTrigger);
    }

    public void Receive(ApplicationActionMessage message)
    {
        if (message.Action == ApplicationAction.Start)
        {
            _ = CheckReminders();
            _ = SetNextReminderTrigger();
        }
    }

    private async void OnTimerElapsed(object? sender, EventArgs e)
    {
        ClearTimer();

        await CheckReminders();
        await SetNextReminderTrigger();
    }

    private async Task CheckReminders(DateTime? targetDateTime = null)
    {
        int[] reminderNoteIds = await _noteRepository.PopReminderTriggers(targetDateTime);

        if (reminderNoteIds.Length > 0)
        {
            _messenger.Send(
                new ReminderTriggerMessage(reminderNoteIds)
            );
        }
    }

    private async Task SetNextReminderTrigger()
    {
        DateTime? nextReminderTrigger = await _noteRepository.GetNextReminderTrigger();

        if (nextReminderTrigger is null)
        {
            ClearTimer();
            return;
        }

        SetReminder(nextReminderTrigger.Value);
    }

    private void SetReminder(DateTime reminderTrigger)
    {
        TimeSpan timerDelay = reminderTrigger - DateTime.Now;
        if (timerDelay < TimeSpan.Zero)
        {
            timerDelay = TimeSpan.Zero; // Already due, so fire straight away.
        }

        ClearTimer();

        _nextReminderTrigger = reminderTrigger;

        _timer = new()
        {
            Interval = (timerDelay > MaxTimerInterval) ? MaxTimerInterval : timerDelay
        };
        _timer.Tick += OnTimerElapsed;
        _timer.Start();
    }

    private void ClearTimer()
    {
        _nextReminderTrigger = null;

        _timer?.Stop();
        _timer = null;
    }
}
