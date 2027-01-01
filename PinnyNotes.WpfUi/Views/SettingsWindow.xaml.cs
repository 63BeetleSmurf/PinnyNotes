using CommunityToolkit.Mvvm.Messaging;
using PinnyNotes.Core.Enums;
using PinnyNotes.WpfUi.Helpers;
using PinnyNotes.WpfUi.Messages;
using PinnyNotes.WpfUi.Models;
using PinnyNotes.WpfUi.ViewModels;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace PinnyNotes.WpfUi.Views;

public partial class SettingsWindow : Window, IRecipient<WindowActionMessage>
{
    private readonly IMessenger _messenger;

    private readonly SettingsViewModel _viewModel;

    private Window _lastOwner;

    private TitleBarItemModel? _draggedTitleBarItem;

    public SettingsWindow(IMessenger messenger, SettingsViewModel viewModel)
    {
        _messenger = messenger;
        _messenger.RegisterAll(this);

        _viewModel = viewModel;
        DataContext = _viewModel;

        InitializeComponent();

        Activated += Window_Activated;

        _lastOwner = Owner;
    }

    private void Window_Activated(object? sender, EventArgs e)
    {
        if (Owner is null)
        {
            Left = SystemParameters.PrimaryScreenWidth / 2 - Width / 2;
            Top = SystemParameters.PrimaryScreenHeight / 2 - Height / 2;
        }
        else
        {
            if (Owner == _lastOwner)
                return;
            _lastOwner = Owner;

            Point position = new(
                (Owner.Left + Owner.Width / 2) - Width / 2,
                (Owner.Top + Owner.Height / 2) - Height / 2
            );
            Rect currentScreenBounds = ScreenHelper.GetCurrentScreenBounds(
                ScreenHelper.GetWindowHandle(Owner)
            );

            if (position.X < currentScreenBounds.Left)
                position.X = currentScreenBounds.Left;
            else if (position.X + Width > currentScreenBounds.Right)
                position.X = currentScreenBounds.Right - Width;

            if (position.Y < currentScreenBounds.Top)
                position.Y = currentScreenBounds.Top;
            else if (position.Y + Height > currentScreenBounds.Bottom)
                position.Y = currentScreenBounds.Bottom - Height;

            Left = position.X;
            Top = position.Y;
        }
    }

    public void Receive(WindowActionMessage message)
    {
        if (message.Action == WindowAction.Activate)
        {
            WindowState = WindowState.Normal;
            Activate();
        }
    }

    private void TitleBarItem_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: TitleBarItemModel item })
        {
            return;
        }

        _draggedTitleBarItem = item;
        DragDropEffects result = DragDrop.DoDragDrop(this, item, DragDropEffects.Move);
        _draggedTitleBarItem = null;

        if (result == DragDropEffects.Move)
        {
            _viewModel.SaveTitleBarItems();
        }
        else
        {
            _viewModel.LoadTitleBarItems(); // Cancelled, so put everything back
        }
    }

    private void TitleBarItems_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = DragDropEffects.None;
        e.Handled = true;

        if (_draggedTitleBarItem is null
            || sender is not ItemsControl { ItemsSource: ObservableCollection<TitleBarItemModel> target } itemsControl)
        {
            return;
        }

        int index = GetInsertionIndex(itemsControl, e.GetPosition(itemsControl));
        _draggedTitleBarItem = _viewModel.MoveTitleBarItem(_draggedTitleBarItem, target, index);

        e.Effects = DragDropEffects.Move;
    }

    private void TitleBarItems_Drop(object sender, DragEventArgs e)
    {
        e.Effects = (_draggedTitleBarItem is not null) ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    private static int GetInsertionIndex(ItemsControl itemsControl, Point mousePoint)
    {
        for (int i = 0; i < itemsControl.Items.Count; i++)
        {
            if (itemsControl.ItemContainerGenerator.ContainerFromIndex(i) is not FrameworkElement container)
            {
                continue;
            }

            Point position = container.TranslatePoint(new Point(0, 0), itemsControl);

            if (mousePoint.X <= position.X + container.ActualWidth)
            {
                return i;
            }
        }

        return itemsControl.Items.Count;
    }
}
