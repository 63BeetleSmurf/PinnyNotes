using Microsoft.Win32;
using PinnyNotes.WpfUi.ViewModels;
using PinnyNotes.WpfUi.Views;
using System.Windows;

namespace PinnyNotes.WpfUi.Services;

public class DialogueService
{
    public DateTime? ShowReminderDialogue(object ownerViewModel, DateTime? reminderTrigger = null)
    {
        ReminderDialogueViewModel viewModel = new(reminderTrigger);

        ReminderDialogue dialogue = new()
        {
            DataContext = viewModel,
            Owner = FindWindow(ownerViewModel)
        };

        viewModel.CloseAction = (result) => { dialogue.DialogResult = result; };

        bool? result = dialogue.ShowDialog();

        return (result == true) ? viewModel.ReminderTrigger : null;
    }

    public void ShowError(string message)
    {
        MessageBox.Show(message, "Pinny Notes", MessageBoxButton.OK, MessageBoxImage.Error);
    }

    public string? ShowSaveFileDialogue(object ownerViewModel)
    {
        SaveFileDialog dialogue = new()
        {
            Filter = "Text Documents (*.txt)|*.txt|All Files|*"
        };

        return (dialogue.ShowDialog(FindWindow(ownerViewModel)) == true) ? dialogue.FileName : null;
    }

    private static Window? FindWindow(object viewModel)
    {
        return Application.Current.Windows
            .OfType<Window>()
            .FirstOrDefault(w => w.DataContext == viewModel);
    }
}
