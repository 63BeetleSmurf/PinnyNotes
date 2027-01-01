using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using PinnyNotes.Core.DataTransferObjects;
using PinnyNotes.Core.Enums;
using PinnyNotes.Core.Repositories;
using PinnyNotes.WpfUi.Helpers;
using PinnyNotes.WpfUi.Messages;
using PinnyNotes.WpfUi.Models;
using PinnyNotes.WpfUi.ViewModels;
using PinnyNotes.WpfUi.Views;
using System.Media;
using System.Windows;

namespace PinnyNotes.WpfUi.Services;

public class WindowService :
    IRecipient<ApplicationActionMessage>,
    IRecipient<OpenNoteWindowMessage>,
    IRecipient<MultipleNoteWindowActionMessage>,
    IRecipient<NoteActionMessage>,
    IRecipient<OpenSettingsWindowMessage>,
    IRecipient<OpenManagementWindowMessage>,
    IRecipient<ReminderTriggerMessage>
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IMessenger _messenger;
    private readonly SettingsService _settingsService;
    private readonly DialogueService _dialogueService;
    private readonly NoteRepository _noteRepository;

    private readonly Dictionary<int, NoteWindow> _openNoteWindows = [];
    private SettingsWindow? _settingsWindow;
    private ManagementWindow? _managementWindow;

    public WindowService(
        IServiceProvider serviceProvider,
        IMessenger messenger,
        SettingsService settingsService,
        DialogueService dialogueService,
        NoteRepository noteRepository
    )
    {
        _serviceProvider = serviceProvider;
        _messenger = messenger;
        _settingsService = settingsService;
        _dialogueService = dialogueService;
        _noteRepository = noteRepository;

        _messenger.RegisterAll(this);
    }

    public void Receive(ApplicationActionMessage message)
    {
        // TO DO: Add settings for this behaviour.
        switch (message.Action)
        {
            case ApplicationAction.Start:
                DoStartUpAction();
                break;
            case ApplicationAction.NewInstance:
                DoNewInstanceAction();
                break;
        }
    }

    private async void DoStartUpAction()
    {
        switch (_settingsService.ApplicationSettings.StartupBehaviour)
        {
            case StartupBehaviour.RestoreOpenNotes:

                IEnumerable<NoteDto> openNotes = await _noteRepository.GetOpen();
                if (!openNotes.Any()) // Fallback to new instance action if no notes open
                {
                    DoNewInstanceAction();
                    return;
                }

                foreach (NoteDto note in openNotes)
                    _ = OpenNoteWindow(note.Id);

                break;
            case StartupBehaviour.CreateNewNote:
                _ = OpenNoteWindow();
                break;
            case StartupBehaviour.ShowManagementWindow:
                OpenManagementWindow();
                break;
        }
    }

    private void DoNewInstanceAction()
    {
        switch (_settingsService.ApplicationSettings.NewInstanceBehaviour)
        {
            case NewInstanceBehaviour.CreateNewNote:
                _ = OpenNoteWindow();
                break;
            case NewInstanceBehaviour.ShowManagementWindow:
                OpenManagementWindow();
                break;
        }
    }

    public void Receive(OpenNoteWindowMessage message)
    {
        Window? parentWindow = null;
        if (message.ParentNote is not null)
        {
            parentWindow = _openNoteWindows.GetValueOrDefault(message.ParentNote.Id);
        }
        else if (message.isManagementWindowParent)
        {
            parentWindow = _managementWindow;
        }

        Rect? screenBounds = (parentWindow is not null) ? ScreenHelper.GetCurrentScreenBounds(ScreenHelper.GetWindowHandle(parentWindow)) : null;

        _ = OpenNoteWindow(message.NoteId, message.ParentNote, screenBounds);
    }

    public void Receive(MultipleNoteWindowActionMessage message)
    {
        foreach (int noteId in message.NoteIds)
        {
            switch (message.Action)
            {
                case NoteWindowAction.Open:
                    _ = OpenNoteWindow(noteId);
                    break;
                case NoteWindowAction.Close:
                    CloseNoteWindow(noteId);
                    break;
            }
        }
    }

    public void Receive(NoteActionMessage message)
    {
        switch (message.Action)
        {
            case NoteAction.Closed:
                _openNoteWindows.Remove(message.NoteDto.Id);
                break;
        }
    }

    public void Receive(OpenSettingsWindowMessage message)
    {
        if (_settingsWindow is null || !_settingsWindow.IsLoaded)
        {
            _settingsWindow = _serviceProvider.GetRequiredService<SettingsWindow>();
            _settingsWindow.Closed += (s, e) => _settingsWindow = null;
        }

        _settingsWindow.Owner = (message.OwnerNoteId is not null) ? _openNoteWindows.GetValueOrDefault((int)message.OwnerNoteId) : null;

        if (!_settingsWindow.IsVisible)
            _settingsWindow.Show();

        ActivateWindow(_settingsWindow);
    }

    public void Receive(OpenManagementWindowMessage message)
        => OpenManagementWindow();

    public async void Receive(ReminderTriggerMessage message)
    {
        if (message.NoteIds.Length == 0)
        {
            return;
        }

        SystemSounds.Exclamation.Play(); // Only play sound once

        foreach (int noteId in message.NoteIds)
        {
            await OpenNoteWindow(noteId);
        }
    }

    private async Task OpenNoteWindow(int? noteId = null, NoteModel? parentNote = null, Rect? screenBounds = null)
    {
        if (noteId is not null && _openNoteWindows.TryGetValue((int)noteId, out NoteWindow? existingWindow))
        {
            ActivateWindow(existingWindow);
            return;
        }

        try
        {
            NoteViewModel viewModel = _serviceProvider.GetRequiredService<NoteViewModel>();
            await viewModel.Initialize(noteId, parentNote, screenBounds);

            NoteWindow window = ActivatorUtilities.CreateInstance<NoteWindow>(_serviceProvider, viewModel);
            window.Show();

            _openNoteWindows[viewModel.Note.Id] = window;
        }
        catch (Exception ex)
        {
            _dialogueService.ShowError($"Could not open the note.\n\n{ex.Message}");
        }
    }

    private void CloseNoteWindow(int noteId)
    {
        if (_openNoteWindows.TryGetValue(noteId, out NoteWindow? window) && window.IsLoaded)
        {
            window.Close();
            _openNoteWindows.Remove(noteId);
        }
    }

    private void OpenManagementWindow()
    {
        if (_managementWindow is null || !_managementWindow.IsLoaded)
        {
            _managementWindow = _serviceProvider.GetRequiredService<ManagementWindow>();
            _managementWindow.Closed += (s, e) => _managementWindow = null;
        }

        if (!_managementWindow.IsVisible)
            _managementWindow.Show();

        ActivateWindow(_managementWindow);
    }

    private static void ActivateWindow(Window window)
    {
        if (window.WindowState == WindowState.Minimized)
        {
            window.WindowState = WindowState.Normal;
        }

        window.Activate();
    }
}
