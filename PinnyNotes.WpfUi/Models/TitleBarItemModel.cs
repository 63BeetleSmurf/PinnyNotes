using PinnyNotes.Core.Enums;

namespace PinnyNotes.WpfUi.Models;

// Class helps tell spacers apart
public class TitleBarItemModel(NoteTitleBarItem type)
{
    public NoteTitleBarItem Type { get; } = type;
}
