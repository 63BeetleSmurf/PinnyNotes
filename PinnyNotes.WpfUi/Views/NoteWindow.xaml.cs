using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Win32;
using PinnyNotes.Core.Enums;
using PinnyNotes.WpfUi.Controls.TitleBar;
using PinnyNotes.WpfUi.Helpers;
using PinnyNotes.WpfUi.Messages;
using PinnyNotes.WpfUi.Models;
using PinnyNotes.WpfUi.Services;
using PinnyNotes.WpfUi.Themes;
using PinnyNotes.WpfUi.ViewModels;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace PinnyNotes.WpfUi.Views;

public partial class NoteWindow : Window, IRecipient<WindowActionMessage>
{
    private const int ColourIconSize = 16;

    private readonly NoteSettingsModel _noteSettings;
    private readonly IMessenger _messenger;
    private readonly ThemeService _themeService;

    private readonly NoteViewModel _viewModel;


    private bool _restoringAfterMinimize; // Guard for NoteWindow_StateChanged

    #region NoteWindow

    public NoteWindow(SettingsService settingsService, IMessenger messenger, ThemeService themeService, NoteViewModel viewModel)
    {
        _noteSettings = settingsService.NoteSettings;
        _noteSettings.PropertyChanged += OnNoteSettingsChanged;
        _messenger = messenger;
        _messenger.RegisterAll(this);
        _themeService = themeService;

        _viewModel = viewModel;

        DataContext = _viewModel;

        InitializeComponent();

        Activated += Window_Activated;
        Closing += Window_Closing;
        Closed += Window_Closed;
        Deactivated += Window_Deactivated;
        MouseDown += NoteWindow_MouseDown;
        MouseEnter += Window_MouseEnter;
        MouseLeave += Window_MouseLeave;
        Loaded += Window_Loaded;
        LocationChanged += NoteWindow_BoundsChanged;
        SizeChanged += NoteWindow_BoundsChanged;
        StateChanged += NoteWindow_StateChanged;

        TitleBarPanel.MouseDown += TitleBar_MouseDown;

        InitializeTitleBar();
    }

    private void InitializeTitleBar()
    {
        UpdateTitleBarItems();

        // Context menu
        foreach (ColourScheme colourScheme in _themeService.CurrentTheme.ColourSchemes.Values)
        {
            MenuItem menuItem = new()
            {
                Header = colourScheme.Name,
                Command = _viewModel.ChangeThemeColourCommand,
                CommandParameter = colourScheme.Name,
                Icon = new Rectangle()
                {
                    Width = ColourIconSize,
                    Height = ColourIconSize,
                    Fill = new SolidColorBrush(colourScheme.IconColour)
                }
            };

            NoteColourMenuItem.Items.Add(menuItem);
        }
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        _viewModel.OnWindowLoaded(
            ScreenHelper.GetWindowHandle(this)
        );
    }

    private void NoteWindow_MouseDown(object sender, MouseButtonEventArgs e)
    {
        // Check mouse button is pressed as a missed click of a button
        // can cause issues with DragMove().
        if (e.LeftButton != MouseButtonState.Pressed)
            return;

        DragMove();

        _viewModel.OnWindowMoved(Left, Top);
    }

    private void NoteWindow_BoundsChanged(object? sender, EventArgs e)
    {
        // Keep the normal size and position when minimised or maximised.
        // WindowState can be out of date here, so ask Windows instead.
        if (ScreenHelper.IsMinimisedOrMaximised(this))
        {
            return;
        }

        _viewModel.Note.X = Left;
        _viewModel.Note.Y = Top;
        _viewModel.Note.Width = ActualWidth;
        _viewModel.Note.Height = ActualHeight;
    }

    private async void NoteWindow_StateChanged(object? sender, EventArgs e)
    {
        bool preventMinimize = (
            _noteSettings.MinimizeMode == MinimizeMode.Prevent
            || (_noteSettings.MinimizeMode == MinimizeMode.PreventIfPinned && _viewModel.Note.IsPinned)
        );

        if (WindowState != WindowState.Minimized || !preventMinimize || _restoringAfterMinimize)
        {
            return;
        }

        bool pinnedState = _viewModel.Note.IsPinned;
        _restoringAfterMinimize = true;

        await Dispatcher.InvokeAsync(
            () =>
            {
                _viewModel.Note.IsPinned = true;
                WindowState = WindowState.Normal;
            },
            DispatcherPriority.ApplicationIdle
        );

        await Task.Delay(100);

        _viewModel.Note.IsPinned = pinnedState;
        _restoringAfterMinimize = false;
    }

    private void Window_MouseEnter(object sender, MouseEventArgs e)
    {
        ShowTitleBar();
    }

    private void Window_MouseLeave(object sender, MouseEventArgs e)
    {
        if (!IsActive)
            HideTitleBar();
    }

    private void Window_Activated(object? sender, EventArgs e)
    {
        _viewModel.IsFocused = true;
        ShowTitleBar();
    }

    private async void Window_Deactivated(object? sender, EventArgs e)
    {
        if (!_viewModel.Note.IsOpen)
            return;

        _viewModel.IsFocused = false;
        HideTitleBar();

        await _viewModel.SaveNote();
    }

    private async void Window_Closing(object? sender, CancelEventArgs e)
    {
        e.Cancel = await _viewModel.CloseNote();
    }

    private async void Window_Closed(object? sender, EventArgs e)
    {
        _noteSettings.PropertyChanged -= OnNoteSettingsChanged;
        _messenger.UnregisterAll(this);
    }

    public void Receive(WindowActionMessage message)
    {
        if (message.Action == WindowAction.Activate)
        {
            WindowState = WindowState.Normal;
            Activate();
        }
    }

    private void OnNoteSettingsChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(NoteSettingsModel.TitleBarItems):
                UpdateTitleBarItems();
                break;
        }
    }

    #endregion

    #region TitleBar

    private void UpdateTitleBarItems()
    {
        TitleBarPanel.Children.Clear();

        foreach (NoteTitleBarItem titleBarItem in _viewModel.NoteSettings.TitleBarItems)
        {
            switch (titleBarItem)
            {
                case NoteTitleBarItem.Spacer:
                    TitleBarPanel.Children.Add(new TitleBarSpacer());
                    break;
                case NoteTitleBarItem.NewNoteButton:

                    NewNoteButton newNoteButton = new()
                    {
                        Margin = new Thickness(5, 0, 5, 0)
                    };
                    newNoteButton.Click += NewNoteButton_Click;
                    newNoteButton.SetBinding(NewNoteButton.IconStrokeProperty, new Binding(nameof(NoteViewModel.TitleGridButtonForeground)) { Source = _viewModel });

                    TitleBarPanel.Children.Add(newNoteButton);

                    break;
                case NoteTitleBarItem.PinButton:

                    PinButton pinButton = new()
                    {
                        IsChecked = _viewModel.Note.IsPinned,
                        Margin = new Thickness(5, 0, 5, 0)
                    };
                    pinButton.SetBinding(PinButton.IconFillProperty, new Binding(nameof(NoteViewModel.TitleGridButtonForeground)) { Source = _viewModel });
                    pinButton.SetBinding(PinButton.IsCheckedProperty, new Binding("Note.IsPinned") { Source = _viewModel, Mode = BindingMode.TwoWay });

                    TitleBarPanel.Children.Add(pinButton);

                    break;
                case NoteTitleBarItem.CloseButton:

                    CloseButton closeButton = new()
                    {
                        Margin = new Thickness(5, 0, 5, 0)
                    };
                    closeButton.Click += CloseButton_Click;
                    closeButton.SetBinding(CloseButton.IconStrokeProperty, new Binding(nameof(NoteViewModel.TitleGridButtonForeground)) { Source = _viewModel });

                    TitleBarPanel.Children.Add(closeButton);

                    break;
                case NoteTitleBarItem.MinimiseButton:

                    MinimiseButton minimiseButton= new()
                    {
                        Margin = new Thickness(5, 0, 5, 0)
                    };
                    minimiseButton.Click += MinimiseButton_Click;
                    minimiseButton.SetBinding(MinimiseButton.IconStrokeProperty, new Binding(nameof(NoteViewModel.TitleGridButtonForeground)) { Source = _viewModel });

                    TitleBarPanel.Children.Add(minimiseButton);

                    break;
                case NoteTitleBarItem.MaximiseButton:

                    MaximiseButton maximiseButton = new()
                    {
                        Margin = new Thickness(5, 0, 5, 0)
                    };
                    maximiseButton.Click += MaximiseButton_Click;
                    maximiseButton.SetBinding(MaximiseButton.IconStrokeProperty, new Binding(nameof(NoteViewModel.TitleGridButtonForeground)) { Source = _viewModel });

                    TitleBarPanel.Children.Add(maximiseButton);

                    break;
            }
        }
    }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount >= 2)
        {
            if (WindowState == WindowState.Normal)
                WindowState = WindowState.Maximized;
            else
                WindowState = WindowState.Normal;
        }
    }

    private void NewNoteButton_Click(object sender, RoutedEventArgs e)
    {
        _messenger.Send(
            new OpenNoteWindowMessage(ParentNote: _viewModel.Note)
        );
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void MinimiseButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void MaximiseButton_Click(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized)
        {
            WindowState = WindowState.Normal;
        }
        else
        {
            WindowState = WindowState.Maximized;
        }
    }

    private void HideTitleBar()
    {
        if (_noteSettings.HideTitleBar)
            BeginStoryboard("HideTitleBarAnimation");
    }

    private void ShowTitleBar()
    {
        BeginStoryboard("ShowTitleBarAnimation");
    }

    private void BeginStoryboard(string resourceKey)
    {
        Storyboard hideTitleBar = (Storyboard)FindResource(resourceKey);
        hideTitleBar.Begin();
    }

    private void SaveMenuItem_Click(object sender, RoutedEventArgs e)
    {
        SaveFileDialog saveFileDialog = new()
        {
            Filter = "Text Documents (*.txt)|*.txt|All Files|*"
        };

        if (saveFileDialog.ShowDialog(this) == false)
            return;

        File.WriteAllText(saveFileDialog.FileName, NoteTextBox.Text);
    }

    private void ResetMenuItem_Click(object sender, RoutedEventArgs e)
    {
        Width = _noteSettings.DefaultWidth;
        Height = _noteSettings.DefaultHeight;
    }

    private async void SetReminderMenuItem_Click(object sender, RoutedEventArgs e)
    {
        DateTime? reminder = DialogueService.ShowReminderDialogue(this, _viewModel.Note.ReminderTrigger);
        if (reminder is null)
        {
            return;
        }

        _viewModel.Note.ReminderTrigger = reminder;
        await _viewModel.SaveNote();

        _messenger.Send(
            new ReminderSetMessage(_viewModel.Note.Id, reminder.Value)
        );
    }

    private void ManagementMenuItem_Click(object sender, RoutedEventArgs e)
    {
        _messenger.Send(new OpenManagementWindowMessage());
    }

    private void SettingsMenuItem_Click(object sender, RoutedEventArgs e)
    {
        _messenger.Send(new OpenSettingsWindowMessage(this));
    }

    #endregion
}
