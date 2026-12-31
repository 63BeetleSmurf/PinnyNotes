using PinnyNotes.Core.Enums;
using PinnyNotes.WpfUi.Controls;
using System.Security.Cryptography;
using System.Text;

namespace PinnyNotes.WpfUi.Tools;

public class HashTool : BaseTool, ITool
{
    private enum ToolActions
    {
        HashSHA512,
        HashSHA384,
        HashSHA256,
        HashSHA1,
        HashMD5
    }

    public HashTool(NoteTextBoxControl noteTextBox) : base(noteTextBox)
    {
        InitializeMenuItem(
            "Hash",
            [
                new ToolMenuAction("SHA512", () => MenuAction(ToolActions.HashSHA512)),
                new ToolMenuAction("SHA384", () => MenuAction(ToolActions.HashSHA384)),
                new ToolMenuAction("SHA256", () => MenuAction(ToolActions.HashSHA256)),
                new ToolMenuAction("SHA1", () => MenuAction(ToolActions.HashSHA1)),
                new ToolMenuAction("MD5", () => MenuAction(ToolActions.HashMD5))
            ]
        );
    }

    public ToolState State => ToolSettings.HashToolState;

    private void MenuAction(ToolActions action)
    {
        ApplyFunctionToNoteText(ModifyTextCallback, action);
    }

    private string ModifyTextCallback(string text, Enum action)
    {
        using HashAlgorithm? hasher = action switch
        {
            ToolActions.HashSHA512 => SHA512.Create(),
            ToolActions.HashSHA384 => SHA384.Create(),
            ToolActions.HashSHA256 => SHA256.Create(),
            ToolActions.HashSHA1 => SHA1.Create(),
            ToolActions.HashMD5 => MD5.Create(),
            _ => null
        };

        if (hasher is null)
        {
            return text;
        }

        byte[] textBytes = Encoding.UTF8.GetBytes(text);
        byte[] hash = hasher.ComputeHash(textBytes);
        string hashString = Convert.ToHexString(hash);

        return hashString;
    }
}
