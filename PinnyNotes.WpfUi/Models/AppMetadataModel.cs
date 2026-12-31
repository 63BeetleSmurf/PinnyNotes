using CommunityToolkit.Mvvm.ComponentModel;

namespace PinnyNotes.WpfUi.Models;

public class AppMetadataModel : ObservableObject
{
    public long? LastUpdateCheck { get; set => SetProperty(ref field, value); }
    public string? ColourScheme { get => field; set => SetProperty(ref field, value); } = "";
}
