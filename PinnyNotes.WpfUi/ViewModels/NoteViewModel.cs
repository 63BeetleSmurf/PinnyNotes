using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using PinnyNotes.Core.Enums;
using PinnyNotes.Core.Repositories;
using PinnyNotes.WpfUi.Helpers;
using PinnyNotes.WpfUi.Interop;
using PinnyNotes.WpfUi.Interop.Constants;
using PinnyNotes.WpfUi.Messages;
using PinnyNotes.WpfUi.Models;
using PinnyNotes.WpfUi.Services;
using PinnyNotes.WpfUi.Themes;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace PinnyNotes.WpfUi.ViewModels;

public partial class NoteViewModel : ObservableObject, IRecipient<ReminderTriggerMessage>, IRecipient<ApplicationActionMessage>
{
    private readonly NoteRepository _noteRepository;
    private readonly AppMetadataService _appMetadataService;
    private readonly SettingsService _settingsService;
    private readonly DialogueService _dialogueService;
    private readonly IMessenger _messenger;
    private readonly ThemeService _themeService;

    private readonly DispatcherTimer _saveTimer;

    private bool _isClosed;
    private bool _isAppClosing;

    private nint _windowHandle;

    public NoteViewModel(
        NoteRepository noteRepository,
        AppMetadataService appMetadataService,
        SettingsService settingsService,
        DialogueService dialogueService,
        IMessenger messenger,
        ThemeService themeService
    )
    {
        _noteRepository = noteRepository;
        _appMetadataService = appMetadataService;
        _settingsService = settingsService;
        _dialogueService = dialogueService;
        _messenger = messenger;
        _themeService = themeService;

        NoteSettings = _settingsService.NoteSettings;
        EditorSettings = _settingsService.EditorSettings;

        TransparencyEnabled = (NoteSettings.TransparencyMode != TransparencyMode.Disabled);

        _saveTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(5)
        };
        _saveTimer.Tick += OnSaveTimerTick;
    }

    public NoteSettingsModel NoteSettings { get; set; }
    public EditorSettingsModel EditorSettings { get; set; }

    public NoteModel Note { get; set; } = null!;

    public bool IsFocused
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                UpdateOpacity();
            }
        }
    }

    public bool TransparencyEnabled { get; } // Can't be changed once the window is open
    public double Opacity { get; private set => SetProperty(ref field, value); }
    public bool ShowInTaskbar { get; private set => SetProperty(ref field, value); }

    public Brush Background { get; private set => SetProperty(ref field, value); } = Brushes.LightGray;
    public Brush BorderBrush { get; private set => SetProperty(ref field, value); } = Brushes.DarkGray;
    public Brush TitleGridBackground { get; private set => SetProperty(ref field, value); } = Brushes.Gray;
    public Brush TitleGridButtonForeground { get; private set => SetProperty(ref field, value); } = Brushes.DarkGray;
    public Brush ContentTextBoxForeground { get; private set => SetProperty(ref field, value); } = Brushes.Black;

    public string SetReminderMenuHeader
        => (Note.ReminderTrigger is null) ? "Set reminder" : "Update reminder";

    public async Task Initialize(int? noteId = null, NoteModel? parent = null, nint? parentWindowHandle = null)
    {
        if (noteId is null)
        {
            await CreateNewNote(parent, parentWindowHandle);
        }
        else
        {
            await LoadNote((int)noteId);
        }

        Note.PropertyChanged += Note_PropertyChanged;
        NoteSettings.PropertyChanged += OnNoteSettingsChanged;
        _messenger.RegisterAll(this);
    }

    public void OnWindowLoaded(nint windowHandle)
    {
        _windowHandle = windowHandle;
        UpdateVisibility();

        _saveTimer.Start();
    }

    public void OnWindowMoved(double left, double top)
    {
        // Reset gravity depending what position the note was moved to.
        // This does not effect the saved start up setting, only what
        // direction new child notes will go towards.
        Note.X = left;
        Note.Y = top;

        Rect screenBounds = ScreenHelper.GetCurrentScreenBounds(_windowHandle);
        Note.GravityX = (left - screenBounds.X < screenBounds.Width / 2) ? 1 : -1;
        Note.GravityY = (top - screenBounds.Y < screenBounds.Height / 2) ? 1 : -1;
    }

    private void UpdateOpacity()
    {
        TransparencyMode transparentMode = NoteSettings.TransparencyMode;
        if (transparentMode == TransparencyMode.Disabled)
        {
            Opacity = 1.0;
            return;
        }

        bool opaqueWhenFocused = NoteSettings.OpaqueWhenFocused;

        double opaqueOpacity = NoteSettings.OpaqueValue;
        double transparentOpacity = NoteSettings.TransparentValue;

        if ((opaqueWhenFocused && IsFocused) || (transparentMode == TransparencyMode.WhenPinned && !Note.IsPinned))
            Opacity = opaqueOpacity;
        else
            Opacity = transparentOpacity;
    }

    public async Task SaveNote()
    {
        if (_isClosed || Note.IsSaved)
        {
            return;
        }

        await _noteRepository.Update(
            Note.ToDto()
        );

        Note.IsSaved = true;

        _messenger.Send<NoteActionMessage>(new(NoteAction.Updated, Note.ToDto()));
    }

    public async Task<bool> CloseNote()
    {
        _saveTimer.Stop();
        NoteSettings.PropertyChanged -= OnNoteSettingsChanged;
        _messenger.UnregisterAll(this);

        // Notes still open when the app exits are left as open, so they are restored at next start.
        if (!_isAppClosing)
        {
            Note.IsOpen = false;
        }

        _messenger.Send<NoteActionMessage>(new(NoteAction.Closed, Note.ToDto()));

        if (string.IsNullOrEmpty(Note.Content))
        {
            _isClosed = true;

            // Delete note if empty, TO DO: Add setting for this behaviour
            await _noteRepository.Delete(Note.Id);
            _messenger.Send<NoteActionMessage>(new(NoteAction.Deleted, Note.ToDto()));
            return false;
        }

        await SaveNote();
        _isClosed = true;

        return false;
    }

    private async Task CreateNewNote(NoteModel? parent = null, nint? parentWindowHandle = null)
    {
        Note = new(NoteSettings, _themeService.GetNewNoteColourSchemeName(parent?.ThemeColourScheme));

        InitNotePosition(parent, parentWindowHandle);
        UpdateBrushes();
        UpdateOpacity();

        Note.IsOpen = true;

        Note.Id = await _noteRepository.Create(Note.ToDto());

        Note.IsSaved = true;

        _messenger.Send<NoteActionMessage>(new(NoteAction.Created, Note.ToDto()));
    }

    private async Task LoadNote(int noteId)
    {
        Note = new(await _noteRepository.GetById(noteId));

        UpdateBrushes();
        UpdateOpacity();

        Note.IsOpen = true;

        await SaveNote();
    }

    private async void OnSaveTimerTick(object? sender, EventArgs e)
    {
        await SaveNote();
    }

    private void InitNotePosition(NoteModel? parent = null, nint? parentWindowHandle = null)
    {
        int noteMargin = 45;

        Point position = new(0, 0);
        Rect screenBounds = (parentWindowHandle is not null) ? ScreenHelper.GetCurrentScreenBounds((nint)parentWindowHandle) : ScreenHelper.GetPrimaryScreenBounds();

        if (parent != null)
        {
            Note.GravityX = parent.GravityX;
            Note.GravityY = parent.GravityY;

            position.X = parent.X + (noteMargin * Note.GravityX);
            position.Y = parent.Y + (noteMargin * Note.GravityY);
        }
        else
        {
            int screenMargin = 78;

            switch (NoteSettings.StartupPosition)
            {
                case StartupPosition.TopLeft:
                case StartupPosition.MiddleLeft:
                case StartupPosition.BottomLeft:
                    position.X = screenBounds.Left + screenMargin;
                    Note.GravityX = 1;
                    break;
                case StartupPosition.TopCentre:
                case StartupPosition.MiddleCentre:
                case StartupPosition.BottomCentre:
                    position.X = screenBounds.Left + screenBounds.Width / 2 - Note.Width / 2;
                    Note.GravityX = 1;
                    break;
                case StartupPosition.TopRight:
                case StartupPosition.MiddleRight:
                case StartupPosition.BottomRight:
                    position.X = screenBounds.Left + screenBounds.Width - screenMargin - Note.Width;
                    Note.GravityX = -1;
                    break;
            }

            switch (NoteSettings.StartupPosition)
            {
                case StartupPosition.TopLeft:
                case StartupPosition.TopCentre:
                case StartupPosition.TopRight:
                    position.Y = screenBounds.Top + screenMargin;
                    Note.GravityY = 1;
                    break;
                case StartupPosition.MiddleLeft:
                case StartupPosition.MiddleCentre:
                case StartupPosition.MiddleRight:
                    position.Y = screenBounds.Top + screenBounds.Height / 2 - Note.Height / 2;
                    Note.GravityY = -1;
                    break;
                case StartupPosition.BottomLeft:
                case StartupPosition.BottomCentre:
                case StartupPosition.BottomRight:
                    position.Y = screenBounds.Top + screenBounds.Height - screenMargin - Note.Height;
                    Note.GravityY = -1;
                    break;
            }
        }

        // Apply noteMargin if another note is already in that position
        if (Application.Current.Windows.Count > 1)
        {
            Window[] otherWindows = new Window[Application.Current.Windows.Count];
            Application.Current.Windows.CopyTo(otherWindows, 0);
            while (otherWindows.Any(w => w.Left == position.X && w.Top == position.Y))
            {
                double newX = position.X + (noteMargin * Note.GravityX);
                if (newX < screenBounds.Left)
                    newX = screenBounds.Left;
                else if (newX + Note.Width > screenBounds.Right)
                    newX = screenBounds.Right - Note.Width;

                double newY = position.Y + (noteMargin * Note.GravityY);
                if (newY < screenBounds.Top)
                    newY = screenBounds.Top;
                else if (newY + Note.Height > screenBounds.Bottom)
                    newY = screenBounds.Bottom - Note.Height;

                if (position.X == newX && position.Y == newY)
                    break;

                position.X = newX;
                position.Y = newY;
            }
        }

        Note.X = position.X;
        Note.Y = position.Y;
    }

    private void UpdateBrushes()
    {
        _appMetadataService.Metadata.ColourScheme = Note.ThemeColourScheme;

        Palette palette = _themeService.GetPalette(Note.ThemeColourScheme, NoteSettings.ColourMode);

        Background = new SolidColorBrush(palette.Background);
        BorderBrush = new SolidColorBrush(palette.Border);
        TitleGridBackground = new SolidColorBrush(palette.Title);
        TitleGridButtonForeground = new SolidColorBrush(palette.Button);
        ContentTextBoxForeground = new SolidColorBrush(palette.Text);
    }

    [RelayCommand]
    private void ChangeThemeColour(string colourScheme)
    {
        Note.ThemeColourScheme = colourScheme;
        UpdateBrushes();
    }

    [RelayCommand]
    private void NewNote()
    {
        _messenger.Send(new OpenNoteWindowMessage(ParentNote: Note));
    }

    [RelayCommand]
    private void SaveToFile()
    {
        string? fileName = _dialogueService.ShowSaveFileDialogue(this);
        if (fileName is null)
        {
            return;
        }

        try
        {
            File.WriteAllText(fileName, Note.Content);
        }
        catch (Exception ex)
        {
            _dialogueService.ShowError($"Could not save the file.\n\n{ex.Message}");
        }
    }

    [RelayCommand]
    private async Task SetReminder()
    {
        DateTime? reminder = _dialogueService.ShowReminderDialogue(this, Note.ReminderTrigger);
        if (reminder is null)
        {
            return;
        }

        Note.ReminderTrigger = reminder;
        await SaveNote();

        _messenger.Send(new ReminderSetMessage(Note.Id, reminder.Value));
    }

    [RelayCommand]
    private void OpenManagement()
    {
        _messenger.Send(new OpenManagementWindowMessage());
    }

    [RelayCommand]
    private void OpenSettings()
    {
        _messenger.Send(new OpenSettingsWindowMessage(Note.Id));
    }

    private void OnNoteSettingsChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(NoteSettingsModel.TransparencyMode):
            case nameof(NoteSettingsModel.OpaqueWhenFocused):
            case nameof(NoteSettingsModel.OpaqueValue):
            case nameof(NoteSettingsModel.TransparentValue):
                UpdateOpacity();
                break;
            case nameof(NoteSettingsModel.ColourMode):
                UpdateBrushes();
                break;
            case nameof(NoteSettingsModel.VisibilityMode):
                UpdateVisibility();
                break;
        }
    }

    private void UpdateVisibility()
    {
        if (_windowHandle == 0)
            return;

        nint exStyle = User32.GetWindowLongPtrW(_windowHandle, GWL.EXSTYLE);

        switch (NoteSettings.VisibilityMode)
        {
            default:
            case VisibilityMode.ShowInTaskbar:
                exStyle &= ~WS_EX.TOOLWINDOW;
                ShowInTaskbar = true;
                break;
            case VisibilityMode.HideInTaskbar:
                exStyle &= ~WS_EX.TOOLWINDOW;
                ShowInTaskbar = false;
                break;
            case VisibilityMode.HideInTaskbarAndTaskSwitcher:
                exStyle |= WS_EX.TOOLWINDOW;
                ShowInTaskbar = false;
                break;
        }

        _ = User32.SetWindowLongPtrW(_windowHandle, GWL.EXSTYLE, exStyle);
    }

    public void Receive(ReminderTriggerMessage message)
    {
        if (message.NoteIds.Contains(Note.Id))
        {
            Note.ReminderTrigger = null;
        }
    }

    public void Receive(ApplicationActionMessage message)
    {
        if (message.Action == ApplicationAction.Close)
        {
            _isAppClosing = true;
        }
    }

    private void Note_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(NoteModel.IsPinned):
                UpdateOpacity();
                break;
            case nameof(NoteModel.ReminderTrigger):
                OnPropertyChanged(nameof(SetReminderMenuHeader));
                break;
        }
    }
}
