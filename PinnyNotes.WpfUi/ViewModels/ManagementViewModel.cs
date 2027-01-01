using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using PinnyNotes.Core.DataTransferObjects;
using PinnyNotes.Core.Enums;
using PinnyNotes.Core.Repositories;
using PinnyNotes.WpfUi.Messages;
using PinnyNotes.WpfUi.Models;
using PinnyNotes.WpfUi.Services;
using PinnyNotes.WpfUi.Themes;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace PinnyNotes.WpfUi.ViewModels;

public partial class ManagementViewModel : ObservableObject, IRecipient<NoteActionMessage>
{
    private readonly NoteRepository _noteRepository;
    private readonly SettingsService _settingsService;
    private readonly IMessenger _messenger;
    private readonly ThemeService _themeService;

    private readonly Dictionary<int, int> _notePreviewIdIndexMap = []; // Use this since we don't have a Observable Dictionary
    private readonly Dictionary<int, NotePreviewModel> _selectedNotePreviews = [];

    public ManagementViewModel(
        NoteRepository noteRepository,
        SettingsService settingsService,
        IMessenger messenger,
        ThemeService themeService
    )
    {
        _noteRepository = noteRepository;
        _settingsService = settingsService;
        _messenger = messenger;
        _themeService = themeService;

        LoadNotes();

        _messenger.RegisterAll(this);

        PropertyChangedEventManager.AddHandler(_settingsService.NoteSettings, OnColourModeChanged, nameof(NoteSettingsModel.ColourMode));
    }

    public ObservableCollection<NotePreviewModel> NotePreviews { get; } = [];

    private async void LoadNotes()
    {
        ColourMode colourMode = _settingsService.NoteSettings.ColourMode;

        ClearNotePreviews();

        IEnumerable<NoteDto> noteDtos = await _noteRepository.GetAll();
        foreach (NoteDto noteDto in noteDtos)
            AddNotePreview(noteDto, colourMode);
    }

    public void Receive(NoteActionMessage message)
    {
        switch (message.Action)
        {
            case NoteAction.Created:
                AddNotePreview(message.NoteDto);
                break;
            case NoteAction.Updated:
                UpdatedNotePreview(message.NoteDto);
                break;
            case NoteAction.Deleted:
                RemoveNotePreview(message.NoteDto.Id);
                break;
        }
    }

    private void UpdatedNotePreview(NoteDto dto)
    {
        NotePreviewModel notePreview = NotePreviews[_notePreviewIdIndexMap[dto.Id]];

        notePreview.ContentPreview = dto.Content;
        notePreview.ThemeColourScheme = dto.ThemeColourScheme;

        UpdateNotePreviewBrushes(notePreview);
    }

    private void UpdateNotePreviewBrushes(NotePreviewModel notePreview, ColourMode? colourMode = null)
    {
        Palette palette = _themeService.GetPalette(
            notePreview.ThemeColourScheme,
            colourMode ?? _settingsService.NoteSettings.ColourMode
        );

        notePreview.UpdateBrushes(palette);
    }

    [RelayCommand]
    private void NewNote()
    {
        _messenger.Send(new OpenNoteWindowMessage(isManagementWindowParent: true));
    }

    [RelayCommand]
    private void OpenSettings()
    {
        _messenger.Send(new OpenSettingsWindowMessage());
    }

    [RelayCommand]
    private void Exit()
    {
        _messenger.Send(new ApplicationActionMessage(ApplicationAction.Close));
    }

    [RelayCommand]
    private void OpenNotes()
    {
        List<int> selectedNoteIds = [.._selectedNotePreviews.Keys]; // Selected
        if (selectedNoteIds.Count == 0)
            selectedNoteIds = [.._notePreviewIdIndexMap.Keys]; // All

        _messenger.Send(new MultipleNoteWindowActionMessage(selectedNoteIds, NoteWindowAction.Open));
    }

    [RelayCommand]
    private void CloseNotes()
    {
        List<int> selectedNoteIds = [.._selectedNotePreviews.Keys]; // Selected
        if (selectedNoteIds.Count == 0)
            selectedNoteIds = [.._notePreviewIdIndexMap.Keys]; // All

        _messenger.Send(new MultipleNoteWindowActionMessage(selectedNoteIds, NoteWindowAction.Close));
    }

    [RelayCommand]
    private async Task DeleteNotes()
    {
        List<int> selectedNoteIds = [.._selectedNotePreviews.Keys]; // Selected
        if (selectedNoteIds.Count == 0)
            return; // No delete all

        _messenger.Send(new MultipleNoteWindowActionMessage(selectedNoteIds, NoteWindowAction.Close));

        foreach (int noteId in selectedNoteIds)
        {
            if (!_notePreviewIdIndexMap.ContainsKey(noteId))
                continue; // Note may have been deleted due to being empty when closed above

            RemoveNotePreview(noteId);
            await _noteRepository.Delete(noteId);
        }
    }

    private void NotePreview_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not NotePreviewModel notePreview)
            return;

        switch (e.PropertyName)
        {
            case nameof(NotePreviewModel.IsSelected):

                if (notePreview.IsSelected && !_selectedNotePreviews.ContainsKey(notePreview.Id))
                    _selectedNotePreviews[notePreview.Id] = notePreview;
                else if (!notePreview.IsSelected && _selectedNotePreviews.ContainsKey(notePreview.Id))
                    _selectedNotePreviews.Remove(notePreview.Id);

                break;
        }
    }

    private void ClearNotePreviews()
    {
        foreach (NotePreviewModel notePreview in NotePreviews)
            notePreview.PropertyChanged -= NotePreview_PropertyChanged;

        NotePreviews.Clear();
        _notePreviewIdIndexMap.Clear();
        _selectedNotePreviews.Clear();
    }

    private void AddNotePreview(NoteDto dto, ColourMode? colourMode = null)
    {
        NotePreviewModel notePreview = new(dto);

        UpdateNotePreviewBrushes(notePreview, colourMode);

        notePreview.PropertyChanged += NotePreview_PropertyChanged;

        NotePreviews.Add(notePreview);
        _notePreviewIdIndexMap[dto.Id] = NotePreviews.Count - 1;
        if (notePreview.IsSelected)
            _selectedNotePreviews[notePreview.Id] = notePreview;
    }

    private void RemoveNotePreview(int noteId)
    {
        NotePreviewModel notePreview = NotePreviews[_notePreviewIdIndexMap[noteId]];

        notePreview.PropertyChanged -= NotePreview_PropertyChanged;

        NotePreviews.Remove(notePreview);
        _selectedNotePreviews.Remove(notePreview.Id);

        // Rebuild map not indexes will have changed
        _notePreviewIdIndexMap.Clear();
        for (int i = 0; i < NotePreviews.Count; i++)
            _notePreviewIdIndexMap[NotePreviews[i].Id] = i;
    }

    private void OnColourModeChanged(object? sender, PropertyChangedEventArgs e)
    {
        foreach (NotePreviewModel notePreview in NotePreviews)
        {
            UpdateNotePreviewBrushes(notePreview);
        }
    }
}
