using PinnyNotes.Core.Enums;
using PinnyNotes.WpfUi.Controls;
using System.Globalization;

namespace PinnyNotes.WpfUi.Tools;

public class CaseTool : BaseTool, ITool
{
    private enum ToolActions
    {
        CaseLower,
        CaseUpper,
        CaseTitle
    }

    public CaseTool(NoteTextBoxControl noteTextBox) : base(noteTextBox)
    {
        InitializeMenuItem(
            "Case",
            [
                new ToolMenuAction("Lower", () => MenuAction(ToolActions.CaseLower)),
                new ToolMenuAction("Upper", () => MenuAction(ToolActions.CaseUpper)),
                new ToolMenuAction("Title", () => MenuAction(ToolActions.CaseTitle))
            ]
        );
    }

    public ToolState State => ToolSettings.CaseToolState;

    private void MenuAction(ToolActions action)
    {
        ApplyFunctionToNoteText(ModifyTextCallback, action);
    }

    private string ModifyTextCallback(string text, Enum action)
    {
        TextInfo textInfo = CultureInfo.CurrentCulture.TextInfo;

        return action switch
        {
            ToolActions.CaseLower => textInfo.ToLower(text),
            ToolActions.CaseUpper => textInfo.ToUpper(text),
            ToolActions.CaseTitle => textInfo.ToTitleCase(textInfo.ToLower(text)),
            _ => text,
        };
    }
}
