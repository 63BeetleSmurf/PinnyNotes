using PinnyNotes.Core.Enums;
using PinnyNotes.WpfUi.Controls;

namespace PinnyNotes.WpfUi.Tools;

public class TrimTool : BaseTool, ITool
{
    private enum ToolActions
    {
        TrimStart,
        TrimEnd,
        TrimBoth,
        TrimLines
    }

    public TrimTool(NoteTextBoxControl noteTextBox) : base(noteTextBox)
    {
        InitializeMenuItem(
            "Trim",
            [
                new ToolMenuAction("Start", () => MenuAction(ToolActions.TrimStart)),
                new ToolMenuAction("End", () => MenuAction(ToolActions.TrimEnd)),
                new ToolMenuAction("Both", () => MenuAction(ToolActions.TrimBoth)),
                new ToolMenuAction("Empty Lines", () => MenuAction(ToolActions.TrimLines))
            ]
        );
    }

    public ToolState State => ToolSettings.TrimToolState;

    private void MenuAction(ToolActions action)
    {
        ApplyFunctionToEachLine(ModifyLineCallback, action);
    }

    private string? ModifyLineCallback(string line, int index, Enum action)
    {
        switch (action)
        {
            case ToolActions.TrimStart:
                return line.TrimStart();
            case ToolActions.TrimEnd:
                return line.TrimEnd();
            case ToolActions.TrimBoth:
                return line.Trim();
            case ToolActions.TrimLines:
                if (string.IsNullOrEmpty(line))
                    return null;
                else
                    return line;
        }

        return line;
    }
}
