namespace PinnyNotes.WpfUi.Messages;

public record OpenSettingsWindowMessage(
    int? OwnerNoteId = null
);
