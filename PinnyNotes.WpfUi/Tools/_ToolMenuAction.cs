using CommunityToolkit.Mvvm.Input;
using System.Windows.Input;

namespace PinnyNotes.WpfUi.Tools;

public class ToolMenuAction(string name, Action? action = null)
{
    public string Name { get; } = name;
    public ICommand? Command { get; } = (action is null) ? null : new RelayCommand(action);
}
