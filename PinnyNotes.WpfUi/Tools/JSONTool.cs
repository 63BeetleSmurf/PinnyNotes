using PinnyNotes.Core.Enums;
using PinnyNotes.WpfUi.Controls;
using System.Text.Json;

namespace PinnyNotes.WpfUi.Tools;

public class JsonTool : BaseTool, ITool
{
    private enum ToolActions
    {
        JsonPrettify
    }

    private readonly JsonSerializerOptions _jsonSerializerOptions = new()
    {
        WriteIndented = true
    };

    public JsonTool(NoteTextBoxControl noteTextBox) : base(noteTextBox)
    {
        InitializeMenuItem(
            "JSON",
            [
                new ToolMenuAction("Prettify", () => MenuAction(ToolActions.JsonPrettify))
            ]
        );
    }

    public ToolState State => ToolSettings.JsonToolState;

    private void MenuAction(ToolActions action)
    {
        ApplyFunctionToNoteText(ModifyTextCallback, action);
    }

    private string ModifyTextCallback(string text, Enum action)
    {
        try
        {
            switch (action)
            {
                case ToolActions.JsonPrettify:
                    object? jsonObject = JsonSerializer.Deserialize<object>(text);
                    if (jsonObject != null)
                    {
                        return JsonSerializer.Serialize<object>(jsonObject, _jsonSerializerOptions);
                    }
                    break;
            }
        }
        catch
        {
        }

        return text;
    }
}
