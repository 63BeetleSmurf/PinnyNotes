using CommunityToolkit.Mvvm.Messaging;
using H.NotifyIcon;
using PinnyNotes.Core.Enums;
using PinnyNotes.WpfUi.Messages;
using PinnyNotes.WpfUi.Models;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace PinnyNotes.WpfUi.Services;

public class NotifyIconService : IDisposable
{
    private readonly IMessenger _messenger;
    private readonly ApplicationSettingsModel _applicationSettings;

    private TaskbarIcon? _notifyIcon;

    private bool _disposed;

    public NotifyIconService(IMessenger messenger, SettingsService settingsService)
    {
        _messenger = messenger;

        _applicationSettings = settingsService.ApplicationSettings;
        _applicationSettings.PropertyChanged += OnApplicationSettingsChanged;

        if (_applicationSettings.ShowNotifyIcon)
            InitializeNotifyIcon();
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _applicationSettings.PropertyChanged -= OnApplicationSettingsChanged;

        DisposeNotifyIcon();

        _disposed = true;
    }

    private void OnApplicationSettingsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ApplicationSettingsModel.ShowNotifyIcon))
        {
            if (_applicationSettings.ShowNotifyIcon && _notifyIcon is null)
                InitializeNotifyIcon();
            else if (!_applicationSettings.ShowNotifyIcon && _notifyIcon != null)
                DisposeNotifyIcon();
        }
    }

    private void InitializeNotifyIcon()
    {
        if (_notifyIcon != null)
            return;

        _notifyIcon = new TaskbarIcon
        {
            IconSource = new System.Windows.Media.Imaging.BitmapImage(
                new Uri("pack://application:,,,/Images/icon.ico")
            ),
            ToolTipText = "Pinny Notes",
            Visibility = Visibility.Visible
        };

        _notifyIcon.TrayLeftMouseDown += NotifyIcon_TrayMouseLeftButtonDown;
        _notifyIcon.TrayLeftMouseDoubleClick += NotifyIcon_TrayLeftMouseDoubleClick;

        MenuItem newNoteItem = new()
        {
            Header = "New Note"
        };
        newNoteItem.Click += NewNote_Click;

        MenuItem managementWindowItem = new()
        {
            Header = "Management Window"
        };
        managementWindowItem.Click += ManagementWindow_Click;

        MenuItem settingsItem = new()
        {
            Header = "Settings"
        };
        settingsItem.Click += Settings_Click;

        MenuItem exitItem = new()
        {
            Header = "Exit"
        };
        exitItem.Click += Exit_Click;

        ContextMenu contextMenu = new();
        contextMenu.Items.Add(newNoteItem);
        contextMenu.Items.Add(managementWindowItem);
        contextMenu.Items.Add(new Separator());
        contextMenu.Items.Add(settingsItem);
        contextMenu.Items.Add(new Separator());
        contextMenu.Items.Add(exitItem);

        _notifyIcon.ContextMenu = contextMenu;

        _notifyIcon.ForceCreate();
    }

    private void DisposeNotifyIcon()
    {
        if (_notifyIcon is null)
            return;

        _notifyIcon.TrayLeftMouseDown -= NotifyIcon_TrayMouseLeftButtonDown;
        _notifyIcon.TrayLeftMouseDoubleClick -= NotifyIcon_TrayLeftMouseDoubleClick;

        _notifyIcon.Dispose();
        _notifyIcon = null;
    }

    private void NotifyIcon_TrayMouseLeftButtonDown(object? sender, RoutedEventArgs e)
    {
        _messenger.Send(new WindowActionMessage(WindowAction.Activate));
    }

    private void NotifyIcon_TrayLeftMouseDoubleClick(object? sender, RoutedEventArgs e)
    {
        NewNote_Click(null, e);
    }

    private void NewNote_Click(object? sender, EventArgs e)
    {
        _messenger.Send(new OpenNoteWindowMessage());
    }

    private void ManagementWindow_Click(object? sender, EventArgs e)
    {
        _messenger.Send(new OpenManagementWindowMessage());
    }

    private void Settings_Click(object? sender, EventArgs e)
    {
        _messenger.Send(new OpenSettingsWindowMessage());
    }

    private void Exit_Click(object? sender, EventArgs e)
    {
        _messenger.Send(new ApplicationActionMessage(ApplicationAction.Close));
    }
}
