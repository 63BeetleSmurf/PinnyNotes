using PinnyNotes.Core.Enums;
using PinnyNotes.WpfUi.Controls;

namespace PinnyNotes.WpfUi.Tools;

public class JoinTool : BaseTool, ITool
{
    private enum ToolActions
    {
        JoinComma,
        JoinSpace,
        JoinTab
    }

    public JoinTool(NoteTextBoxControl noteTextBox) : base(noteTextBox)
    {
        InitializeMenuItem(
            "Join",
            [
                new ToolMenuAction("Comma", () => MenuAction(ToolActions.JoinComma)),
                new ToolMenuAction("Space", () => MenuAction(ToolActions.JoinSpace)),
                new ToolMenuAction("Tab", () => MenuAction(ToolActions.JoinTab))
            ]
        );
    }

    public ToolState State => ToolSettings.JoinToolState;

    private void MenuAction(ToolActions action)
    {
        ApplyFunctionToNoteText(ModifyTextCallback, action);
    }

    private string ModifyTextCallback(string text, Enum action)
    {
        return action switch
        {
            ToolActions.JoinComma => text.Replace(Environment.NewLine, ","),
            ToolActions.JoinSpace => text.Replace(Environment.NewLine, " "),
            ToolActions.JoinTab => text.Replace(Environment.NewLine, "\t"),
            _ => text,
        };
    }
}
