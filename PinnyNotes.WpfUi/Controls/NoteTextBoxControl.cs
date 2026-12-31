using PinnyNotes.Core.Enums;
using PinnyNotes.WpfUi.Commands;
using PinnyNotes.WpfUi.Controls.BackgroundSpellCheck;
using PinnyNotes.WpfUi.Controls.ContextMenus;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Threading;

namespace PinnyNotes.WpfUi.Controls;

public partial class NoteTextBoxControl : TextBox
{
    private readonly BackgroundSpellChecker _spellChecker;

    private DispatcherTimer? _updateTimer;
    private BackgroundSpellingErrorAdorner? _adorner;
    private ScrollViewer? _scrollViewer;
    private IEnumerable<BackgroundSpellingError> _currentErrors = [];

    private CancellationTokenSource? _checkCancellationToken;

    private readonly NoteTextBoxContextMenu _contextMenu = null!;

    public NoteTextBoxControl() : base()
    {
        AcceptsReturn = true;
        AcceptsTab = true;
        AllowDrop = true;
        SpellCheck.IsEnabled = false;
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;

        _spellChecker = new(CultureInfo.CurrentUICulture.Name);

        _updateTimer = new()
        {
            Interval = TimeSpan.FromMilliseconds(300)
        };
        _updateTimer.Tick += OnUpdateTimerTick;

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;

        TextChanged += OnTextChanged;
        SelectionChanged += OnSelectionChanged;
        PreviewDragOver += OnPreviewDragOver;
        PreviewDrop += OnPreviewDrop;
        MouseDoubleClick += OnMouseDoubleClick;
        PreviewMouseDown += OnPreviewMouseDown;
        MouseUp += OnMouseUp;
        PreviewKeyDown += OnPreviewKeyDown;
        ContextMenuOpening += OnContextMenuOpening;

        ApplySpellingSuggestionCommand = new(ApplySpellingSuggestion);
        IgnoreSpellingErrorCommand = new(IgnoreSpellingError);
        AddWordToDictionaryCommand = new(AddWordToDictionary);
        CopyCommand = new(Copy);
        CutCommand = new(Cut);
        PasteCommand = new(Paste);
        ClearCommand = new(Clear);
        SetReadOnlyCommand = new(SetReadOnly);

        CommandBindings.Add(new CommandBinding(ApplicationCommands.Copy, OnCopyExecuted));
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Cut, OnCutExecuted));
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Paste, OnPasteExecuted));

        InputBindings.Add(new InputBinding(CopyCommand, new KeyGesture(Key.C, ModifierKeys.Control)));
        InputBindings.Add(new InputBinding(CopyCommand, new KeyGesture(Key.C, ModifierKeys.Control | ModifierKeys.Shift)));
        InputBindings.Add(new InputBinding(CutCommand, new KeyGesture(Key.X, ModifierKeys.Control)));
        InputBindings.Add(new InputBinding(CutCommand, new KeyGesture(Key.X, ModifierKeys.Control | ModifierKeys.Shift)));
        InputBindings.Add(new InputBinding(PasteCommand, new KeyGesture(Key.V, ModifierKeys.Control)));
        InputBindings.Add(new InputBinding(PasteCommand, new KeyGesture(Key.V, ModifierKeys.Control | ModifierKeys.Shift)));

        if (!System.ComponentModel.DesignerProperties.GetIsInDesignMode(this))
        {
            _contextMenu = new NoteTextBoxContextMenu(this);
            ContextMenu = _contextMenu;
        }
    }

    // General
    public bool BackgroundSpellCheck
    {
        get => (bool)GetValue(BackgroundSpellCheckProperty);
        set => SetValue(BackgroundSpellCheckProperty, value);
    }
    public static readonly DependencyProperty BackgroundSpellCheckProperty = DependencyProperty.Register(nameof(BackgroundSpellCheck), typeof(bool), typeof(NoteTextBoxControl), new PropertyMetadata(false, OnBackgroundSpellCheckChanged));

    public bool AutoIndent
    {
        get => (bool)GetValue(AutoIndentProperty);
        set => SetValue(AutoIndentProperty, value);
    }
    public static readonly DependencyProperty AutoIndentProperty = DependencyProperty.Register(nameof(AutoIndent), typeof(bool), typeof(NoteTextBoxControl));

    public bool NewLineAtEnd
    {
        get => (bool)GetValue(NewLineAtEndProperty);
        set => SetValue(NewLineAtEndProperty, value);
    }
    public static readonly DependencyProperty NewLineAtEndProperty = DependencyProperty.Register(nameof(NewLineAtEnd), typeof(bool), typeof(NoteTextBoxControl));

    public bool KeepNewLineAtEndVisible
    {
        get => (bool)GetValue(KeepNewLineAtEndVisibleProperty);
        set => SetValue(KeepNewLineAtEndVisibleProperty, value);
    }
    public static readonly DependencyProperty KeepNewLineAtEndVisibleProperty = DependencyProperty.Register(nameof(KeepNewLineAtEndVisible), typeof(bool), typeof(NoteTextBoxControl));

    public bool WrapText
    {
        get => (bool)GetValue(WrapTextProperty);
        set => SetValue(WrapTextProperty, value);
    }
    public static readonly DependencyProperty WrapTextProperty = DependencyProperty.Register(nameof(WrapText), typeof(bool), typeof(NoteTextBoxControl), new PropertyMetadata(OnWrapTextChanged));

    // Fonts
    public string StandardFontFamily
    {
        get => (string)GetValue(StandardFontFamilyProperty);
        set => SetValue(StandardFontFamilyProperty, value);
    }
    public static readonly DependencyProperty StandardFontFamilyProperty = DependencyProperty.Register(nameof(StandardFontFamily), typeof(string), typeof(NoteTextBoxControl), new PropertyMetadata(OnFontPropertyChanged));

    public string MonoFontFamily
    {
        get => (string)GetValue(MonoFontFamilyProperty);
        set => SetValue(MonoFontFamilyProperty, value);
    }
    public static readonly DependencyProperty MonoFontFamilyProperty = DependencyProperty.Register(nameof(MonoFontFamily), typeof(string), typeof(NoteTextBoxControl), new PropertyMetadata(OnFontPropertyChanged));

    public bool UseMonoFont
    {
        get => (bool)GetValue(UseMonoFontProperty);
        set => SetValue(UseMonoFontProperty, value);
    }
    public static readonly DependencyProperty UseMonoFontProperty = DependencyProperty.Register(nameof(UseMonoFont), typeof(bool), typeof(NoteTextBoxControl), new PropertyMetadata(OnFontPropertyChanged));

    // Indentation
    public bool TabSpaces
    {
        get => (bool)GetValue(TabSpacesProperty);
        set => SetValue(TabSpacesProperty, value);
    }
    public static readonly DependencyProperty TabSpacesProperty = DependencyProperty.Register(nameof(TabSpaces), typeof(bool), typeof(NoteTextBoxControl));

    public bool ConvertIndentation
    {
        get => (bool)GetValue(ConvertIndentationProperty);
        set => SetValue(ConvertIndentationProperty, value);
    }
    public static readonly DependencyProperty ConvertIndentationProperty = DependencyProperty.Register(nameof(ConvertIndentation), typeof(bool), typeof(NoteTextBoxControl));

    public int TabWidth
    {
        get => (int)GetValue(TabWidthProperty);
        set => SetValue(TabWidthProperty, value);
    }
    public static readonly DependencyProperty TabWidthProperty = DependencyProperty.Register(nameof(TabWidth), typeof(int), typeof(NoteTextBoxControl));

    // Copy and Paste
    public CopyAction CopyAction
    {
        get => (CopyAction)GetValue(CopyActionProperty);
        set => SetValue(CopyActionProperty, value);
    }
    public static readonly DependencyProperty CopyActionProperty = DependencyProperty.Register(nameof(CopyAction), typeof(CopyAction), typeof(NoteTextBoxControl));

    public bool TrimTextOnCopy
    {
        get => (bool)GetValue(TrimTextOnCopyProperty);
        set => SetValue(TrimTextOnCopyProperty, value);
    }
    public static readonly DependencyProperty TrimTextOnCopyProperty = DependencyProperty.Register(nameof(TrimTextOnCopy), typeof(bool), typeof(NoteTextBoxControl));

    public CopyAction CopyAltAction
    {
        get => (CopyAction)GetValue(CopyAltActionProperty);
        set => SetValue(CopyAltActionProperty, value);
    }
    public static readonly DependencyProperty CopyAltActionProperty = DependencyProperty.Register(nameof(CopyAltAction), typeof(CopyAction), typeof(NoteTextBoxControl));

    public bool TrimTextOnAltCopy
    {
        get => (bool)GetValue(TrimTextOnAltCopyProperty);
        set => SetValue(TrimTextOnAltCopyProperty, value);
    }
    public static readonly DependencyProperty TrimTextOnAltCopyProperty = DependencyProperty.Register(nameof(TrimTextOnAltCopy), typeof(bool), typeof(NoteTextBoxControl));

    public CopyFallbackAction CopyFallbackAction
    {
        get => (CopyFallbackAction)GetValue(CopyFallbackActionProperty);
        set => SetValue(CopyFallbackActionProperty, value);
    }
    public static readonly DependencyProperty CopyFallbackActionProperty = DependencyProperty.Register(nameof(CopyFallbackAction), typeof(CopyFallbackAction), typeof(NoteTextBoxControl));

    public bool TrimTextOnFallbackCopy
    {
        get => (bool)GetValue(TrimTextOnFallbackCopyProperty);
        set => SetValue(TrimTextOnFallbackCopyProperty, value);
    }
    public static readonly DependencyProperty TrimTextOnFallbackCopyProperty = DependencyProperty.Register(nameof(TrimTextOnFallbackCopy), typeof(bool), typeof(NoteTextBoxControl));

    public CopyFallbackAction CopyAltFallbackAction
    {
        get => (CopyFallbackAction)GetValue(CopyAltFallbackActionProperty);
        set => SetValue(CopyAltFallbackActionProperty, value);
    }
    public static readonly DependencyProperty CopyAltFallbackActionProperty = DependencyProperty.Register(nameof(CopyAltFallbackAction), typeof(CopyFallbackAction), typeof(NoteTextBoxControl));

    public bool TrimTextOnAltFallbackCopy
    {
        get => (bool)GetValue(TrimTextOnAltFallbackCopyProperty);
        set => SetValue(TrimTextOnAltFallbackCopyProperty, value);
    }
    public static readonly DependencyProperty TrimTextOnAltFallbackCopyProperty = DependencyProperty.Register(nameof(TrimTextOnAltFallbackCopy), typeof(bool), typeof(NoteTextBoxControl));

    public bool AutoCopy
    {
        get => (bool)GetValue(AutoCopyProperty);
        set => SetValue(AutoCopyProperty, value);
    }
    public static readonly DependencyProperty AutoCopyProperty = DependencyProperty.Register(nameof(AutoCopy), typeof(bool), typeof(NoteTextBoxControl));

    public PasteAction PasteAction
    {
        get => (PasteAction)GetValue(PasteActionProperty);
        set => SetValue(PasteActionProperty, value);
    }
    public static readonly DependencyProperty PasteActionProperty = DependencyProperty.Register(nameof(PasteAction), typeof(PasteAction), typeof(NoteTextBoxControl));

    public bool TrimTextOnPaste
    {
        get => (bool)GetValue(TrimTextOnPasteProperty);
        set => SetValue(TrimTextOnPasteProperty, value);
    }
    public static readonly DependencyProperty TrimTextOnPasteProperty = DependencyProperty.Register(nameof(TrimTextOnPaste), typeof(bool), typeof(NoteTextBoxControl));

    public PasteAction PasteAltAction
    {
        get => (PasteAction)GetValue(PasteAltActionProperty);
        set => SetValue(PasteAltActionProperty, value);
    }
    public static readonly DependencyProperty PasteAltActionProperty = DependencyProperty.Register(nameof(PasteAltAction), typeof(PasteAction), typeof(NoteTextBoxControl));

    public bool TrimTextOnAltPaste
    {
        get => (bool)GetValue(TrimTextOnAltPasteProperty);
        set => SetValue(TrimTextOnAltPasteProperty, value);
    }
    public static readonly DependencyProperty TrimTextOnAltPasteProperty = DependencyProperty.Register(nameof(TrimTextOnAltPaste), typeof(bool), typeof(NoteTextBoxControl));

    public bool MiddleClickPaste
    {
        get => (bool)GetValue(MiddleClickPasteProperty);
        set => SetValue(MiddleClickPasteProperty, value);
    }
    public static readonly DependencyProperty MiddleClickPasteProperty = DependencyProperty.Register(nameof(MiddleClickPaste), typeof(bool), typeof(NoteTextBoxControl));

    public RelayCommand<BackgroundSpellingSuggestion> ApplySpellingSuggestionCommand;
    public RelayCommand<string> IgnoreSpellingErrorCommand;
    public RelayCommand<string> AddWordToDictionaryCommand;
    public RelayCommand CopyCommand;
    public RelayCommand CutCommand;
    public RelayCommand PasteCommand;
    public RelayCommand ClearCommand;
    public RelayCommand<bool> SetReadOnlyCommand;

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_scrollViewer != null)
            return;

        _scrollViewer = GetTemplateChild("PART_ContentHost") as ScrollViewer;

        _scrollViewer?.ScrollChanged += OnScrollChanged;
    }

    public new int LineCount()
    {
        bool hasSelectedText = HasSelectedText;
        string text = hasSelectedText ? SelectedText : Text;
        int count = 1;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '\r' || (text[i] == '\n' && (i == 0 || text[i - 1] != '\r')))
                count++;
        }

        if (!hasSelectedText && NewLineAtEnd && text.EndsWith(Environment.NewLine, StringComparison.Ordinal))
            count--;

        return count;
    }

    public int WordCount()
    {
        string text = (HasSelectedText) ? SelectedText : Text;
        if (text.Length == 0)
            return 0;
        return text.Split((char[])[' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries).Length;
    }

    public int CharCount()
    {
        string text = (HasSelectedText) ? SelectedText : Text;
        if (text.Length == 0)
            return 0;
        return text.Length - text.Count(c => c == '\n' || c == '\r'); // Subtract new lines from count.
    }

    public bool HasSelectedText
        => (SelectionLength > 0);

    public string GetCurrentLineText()
        => GetLineText(GetLineIndexFromCharacterIndex(CaretIndex));

    public BackgroundSpellingError? GetBackgroundSpellingError(int caretIndex)
        => _currentErrors.FirstOrDefault(e => caretIndex >= e.StartIndex && caretIndex < e.StartIndex + e.Length);

    public List<string> GetSpellingSuggestions(string word)
        => _spellChecker.GetSuggestions(word);

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _adorner = new BackgroundSpellingErrorAdorner(this);

        AdornerLayer adornerLayer = AdornerLayer.GetAdornerLayer(this);
        adornerLayer.Add(_adorner);

        UpdateSpellCheckAsync();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        TextChanged -= OnTextChanged;
        Loaded -= OnLoaded;
        Unloaded -= OnUnloaded;
        ContextMenuService.RemoveContextMenuOpeningHandler(this, OnContextMenuOpening);

        _scrollViewer?.ScrollChanged -= OnScrollChanged;
        _scrollViewer = null;

        _updateTimer?.Stop();
        _updateTimer?.Tick -= OnUpdateTimerTick;
        _updateTimer = null;

        _checkCancellationToken?.Cancel();
        _checkCancellationToken?.Dispose();
        _checkCancellationToken = null;

        _spellChecker.Dispose();

        if (_adorner is null)
            return;

        AdornerLayer adornerLayer = AdornerLayer.GetAdornerLayer(this);
        adornerLayer?.Remove(_adorner);
        _adorner = null;
    }

    private void OnUpdateTimerTick(object? sender, EventArgs e)
    {
        _updateTimer?.Stop();
        UpdateSpellCheckAsync();
    }

    private void OnScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        _adorner?.InvalidateVisual();
    }

    private void ApplySpellingSuggestion(BackgroundSpellingSuggestion suggestion)
    {
        // Replace the misspelled word with the suggestion
        int startIndex = suggestion.Error.StartIndex;
        int length = suggestion.Error.Length;

        if (startIndex >= 0 && startIndex + length <= Text.Length)
        {
            string newText = Text.Remove(startIndex, length).Insert(startIndex, suggestion.Word);
            Text = newText;

            // Set caret position after the replaced word
            CaretIndex = startIndex + suggestion.Word.Length;
            Focus();
        }
    }

    private void IgnoreSpellingError(string word)
    {
        _spellChecker.IgnoreWord(word);

        // Trigger immediate recheck
        UpdateSpellCheckAsync();
    }

    private void AddWordToDictionary(string word)
    {
        _spellChecker.AddToDictionary(word);

        // Trigger immediate recheck
        UpdateSpellCheckAsync();
    }

    private static bool IsShiftPressed(bool exclusive = false)
        => (exclusive) ? (Keyboard.Modifiers == ModifierKeys.Shift) : Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);

    private void OnCopyExecuted(object sender, ExecutedRoutedEventArgs e)
        => Copy();
    private void OnCutExecuted(object sender, ExecutedRoutedEventArgs e)
        => Cut();
    private void OnPasteExecuted(object sender, ExecutedRoutedEventArgs e)
        => Paste();

    private new void Copy()
        => CopyText();

    private new void Cut()
        => CopyText(true);

    private void CopyText(bool cut = false)
    {
        string copiedText;

        if (IsShiftPressed())
            copiedText = GetTextForCopyAction(CopyAltAction, CopyAltFallbackAction, TrimTextOnAltCopy, TrimTextOnAltFallbackCopy, cut);
        else
            copiedText = GetTextForCopyAction(CopyAction, CopyFallbackAction, TrimTextOnCopy, TrimTextOnFallbackCopy, cut);

        if (string.IsNullOrEmpty(copiedText))
            return;

        Clipboard.SetDataObject(copiedText);
    }

    private string GetTextForCopyAction(CopyAction action, CopyFallbackAction fallbackAction, bool trim, bool fallbackTrim, bool cut)
    {
        string text;

        if (!HasSelectedText)
        {
            text = fallbackAction switch
            {
                CopyFallbackAction.CopyLine => HandleLineCopyOrCut(fallbackTrim, cut),
                CopyFallbackAction.CopyNote => HandleNoteCopyOrCut(fallbackTrim, cut),
                _ => string.Empty // Default, CopyFallbackActions.None
            };
            return text;
        }

        text = action switch
        {
            CopyAction.CopySelected => HandleSelectedTextCopyOrCut(trim, cut),
            CopyAction.CopyLine => HandleLineCopyOrCut(trim, cut),
            CopyAction.CopyAll => HandleNoteCopyOrCut(trim, cut),
            _ => string.Empty // Default, CopyActions.None
        };

        return text;
    }

    private string HandleSelectedTextCopyOrCut(bool trim, bool cut)
    {
        string text = SelectedText;

        if (trim)
            text = text.Trim();

        if (cut)
            SelectedText = string.Empty;

        return text;
    }

    private string HandleLineCopyOrCut(bool trim, bool cut)
    {
        int lineIndex = GetLineIndexFromCharacterIndex(CaretIndex);
        string lineText = GetLineText(lineIndex);

        string text = (trim) ? lineText.Trim() : lineText;

        if (cut)
        {
            int lineStart = GetCharacterIndexFromLineIndex(lineIndex);
            int lineLength = GetLineLength(lineIndex);

            Select(lineStart, lineLength);
            SelectedText = string.Empty;
        }

        return text;
    }

    private string HandleNoteCopyOrCut(bool trim, bool cut)
    {
        string text = (trim) ? Text.Trim() : Text;

        if (cut)
        {
            SelectAll();
            SelectedText = string.Empty;
        }

        return text;
    }

    private new void Paste()
    {
        bool trimText;
        PasteAction action;
        if (IsShiftPressed())
        {
            trimText = TrimTextOnAltPaste;
            action = PasteAltAction;
        }
        else
        {
            trimText = TrimTextOnPaste;
            action = PasteAction;
        }

        // Do nothing if action is None or clipboard does not contain text.
        if (action == PasteAction.None || !Clipboard.ContainsText())
            return;

        string clipboardString;
        try
        {
            clipboardString = Clipboard.GetText();
        }
        catch
        {
            return;
        }

        if (trimText)
            clipboardString = clipboardString.Trim();

        if (string.IsNullOrEmpty(clipboardString))
            return;

        // Conversion indentation
        if (ConvertIndentation)
        {
            string spaces = string.Empty.PadLeft(TabWidth, ' ');
            if (TabSpaces)
                clipboardString = clipboardString.Replace("\t", spaces);
            else
                clipboardString = clipboardString.Replace(spaces, "\t");
        }

        switch (action)
        {
            case PasteAction.Paste:
                HandelPaste(clipboardString);
                break;
            case PasteAction.PasteAndReplaceAll:
                HandelPasteAndReplaceAll(clipboardString);
                break;
            case PasteAction.PasteAtEnd:
                HandelPasteAtEnd(clipboardString);
                break;
        }
    }

    private void HandelPaste(string pasteText)
    {
        int originalCaretIndex = SelectionStart;

        SelectedText = pasteText;
        SelectionLength = 0;
        CaretIndex = originalCaretIndex + pasteText.Length;

        EnforceNewLineAtEnd();
    }

    private void HandelPasteAndReplaceAll(string pasteText)
    {
        SelectAll();
        SelectedText = pasteText;
        SelectionLength = 0;
        CaretIndex = pasteText.Length;

        EnforceNewLineAtEnd();
    }

    private void HandelPasteAtEnd(string pasteText)
    {
        // Find the position before trailing newline if NewLineAtEnd is active
        int insertPosition = Text.Length;
        if (NewLineAtEnd && Text.EndsWith(Environment.NewLine))
            insertPosition -= Environment.NewLine.Length;

        CaretIndex = insertPosition;
        SelectionLength = 0;
        SelectedText = pasteText;
        CaretIndex = insertPosition + pasteText.Length;

        EnforceNewLineAtEnd();
    }

    private void EnforceNewLineAtEnd()
    {
        if (!NewLineAtEnd || Text.Length == 0 || Text.EndsWith(Environment.NewLine))
            return;

        // Store caret position
        int caretPosition = CaretIndex;
        int selectionStart = SelectionStart;
        int selectionLength = SelectionLength;

        AppendText(Environment.NewLine);

        CaretIndex = caretPosition;
        SelectionStart = selectionStart;
        SelectionLength = selectionLength;
    }

    private void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        _updateTimer?.Stop();

        EnforceNewLineAtEnd();

        if (!BackgroundSpellCheck || Text.Length == 0)
            return;

        char lastChar = Text[^1];

        if (!char.IsLetterOrDigit(lastChar)) // Is space, period, etc.
        {
            _updateTimer?.Stop();
            UpdateSpellCheckAsync();
            return;
        }

        _updateTimer?.Start();
    }

    private void OnSelectionChanged(object sender, RoutedEventArgs e)
    {
        if (AutoCopy && HasSelectedText)
            Copy();
    }

    private void OnPreviewDragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Copy;
            e.Handled = true;
        }
    }

    private void OnPreviewDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            Text = File.ReadAllText(
                ((string[])e.Data.GetData(DataFormats.FileDrop))[0]
            );
        }
    }

    private void OnMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (HasSelectedText && (Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl)))
            Copy();
    }

    private void OnPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        // Triple click to select line, quadruple click to select entire wrapped line
        if (e.ClickCount < 3 || e.ClickCount > 4)
            return;

        TextBox textBox = (TextBox)sender;

        int lineIndex = textBox.GetLineIndexFromCharacterIndex(textBox.CaretIndex);
        int lineLength = textBox.GetLineLength(lineIndex);

        // If there was no new line and is not the last row, line must be wrapped.
        if (e.ClickCount == 4 && lineIndex < textBox.LineCount - 1 && !textBox.GetLineText(lineIndex).EndsWith(Environment.NewLine))
        {
            // Expand length until new line or last line found
            int nextLineIndex = lineIndex;
            do
            {
                nextLineIndex++;
                lineLength += textBox.GetLineLength(nextLineIndex);
            } while (nextLineIndex < textBox.LineCount - 1 && !textBox.GetLineText(nextLineIndex).EndsWith(Environment.NewLine));
        }

        textBox.SelectionStart = textBox.GetCharacterIndexFromLineIndex(lineIndex);
        textBox.SelectionLength = lineLength;

        // Don't select new line char(s)
        if (textBox.SelectedText.EndsWith(Environment.NewLine))
            textBox.SelectionLength -= Environment.NewLine.Length;

        OnMouseDoubleClick(sender, e);
    }

    private void OnMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Middle && MiddleClickPaste)
            Paste();
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Tab)
        {
            e.Handled = HandledTabPressed();
        }
        else if (e.Key == Key.Return && AutoIndent)
        {
            // If there is selected text remove it and set caret to correct position
            if (HasSelectedText)
            {
                int selectionStart = SelectionStart;
                Text = Text.Remove(selectionStart, SelectionLength);
                CaretIndex = selectionStart;
            }

            // Store caret position for positioning later
            int caretIndex = CaretIndex;

            // Get the current line of text, trimming any new lines
            string line = GetLineText(GetLineIndexFromCharacterIndex(caretIndex)).TrimEnd(Environment.NewLine.ToCharArray());

            // Get the whitespace from the beginning of the line and create our indent string
            string precedingWhitespace = new([..line.TakeWhile(char.IsWhiteSpace)]);
            string indent = Environment.NewLine + precedingWhitespace;

            // Add the indent and restore caret position
            Text = Text.Insert(caretIndex, indent);
            CaretIndex = caretIndex + indent.Length;

            e.Handled = true;
        }
    }

    private void OnContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        _contextMenu.Update();
    }

    private bool HandledTabPressed()
    {
        if ((!HasSelectedText || !SelectedText.Contains(Environment.NewLine)) && !IsShiftPressed() && TabSpaces)
        {
            int spaceCount = TabWidth;
            int caretIndex = (HasSelectedText) ? SelectionStart : CaretIndex;

            int lineStart = GetCharacterIndexFromLineIndex(
                GetLineIndexFromCharacterIndex(caretIndex)
            );
            if (lineStart != caretIndex)
            {
                int lineCaretIndex = caretIndex - lineStart;
                int tabWidth = lineCaretIndex % spaceCount;
                if (tabWidth > 0)
                    spaceCount -= tabWidth;
            }
            string spaces = "".PadLeft(spaceCount, ' ');

            if (!HasSelectedText)
            {
                Text = Text.Insert(caretIndex, spaces);
                CaretIndex = caretIndex + spaceCount;
            }
            else
            {
                SelectedText = spaces;
                SelectionLength = 0;
                CaretIndex = caretIndex + spaceCount;
            }
            return true;
        }
        else if (!HasSelectedText && IsShiftPressed(true))
        {
            int caretIndex = CaretIndex;
            if (caretIndex > 0)
            {
                int tabLength = 0;
                int charIndex = caretIndex - 1; 

                if (Text[charIndex] == '\t')
                {
                    tabLength = 1;
                }
                else if (Text[charIndex] == ' ')
                {
                    while (charIndex >= 0 && Text[charIndex] == ' ' && tabLength < TabWidth)
                    {
                        tabLength++;
                        charIndex--;
                    }
                }

                if (tabLength > 0)
                {
                    Text = Text.Remove(caretIndex - tabLength, tabLength);
                    CaretIndex = caretIndex - tabLength;
                }
            }
            return true;
        }
        else if (HasSelectedText && SelectedText.Contains(Environment.NewLine))
        {
            int selectionStart = SelectionStart;
            int selectionEnd = SelectionStart + SelectionLength;

            // Fix the selection so full lines, not wrapped lines, are selected
            // Find the starting line by making sure the previous line ends with a new line
            int startLineIndex = GetLineIndexFromCharacterIndex(selectionStart);
            while (startLineIndex > 0 && !GetLineText(startLineIndex - 1).Contains(Environment.NewLine))
                startLineIndex--;
            selectionStart = GetCharacterIndexFromLineIndex(startLineIndex);

            // Find the end line by making sure it ends with a new line
            int endLineIndex = GetLineIndexFromCharacterIndex(selectionEnd);
            int lineCount = base.LineCount;
            while (endLineIndex < lineCount - 1 && !GetLineText(endLineIndex).Contains(Environment.NewLine))
                endLineIndex++;
            selectionEnd = GetCharacterIndexFromLineIndex(endLineIndex) + GetLineLength(endLineIndex) - Environment.NewLine.Length;

            // Select the full lines so we can now easily get the required selected text
            Select(selectionStart, selectionEnd - selectionStart);

            // Loop though each line adding or removing the indentation where required
            string indentation = (TabSpaces) ? "".PadLeft(TabWidth, ' ') : "\t";
            string[] lines = SelectedText.Split(Environment.NewLine);
            for (int i = 0; i < lines.Length; i++)
            {
                if (IsShiftPressed(true))
                {
                    if (lines[i].Length > 0)
                    {
                        if (lines[i][0] == '\t')
                            lines[i] = lines[i][1..];
                        else if (lines[i][0] == ' ')
                        {
                            int concurrentSpaces = 0;
                            foreach (char character in lines[i])
                            {
                                if (character != ' ')
                                    break;
                                concurrentSpaces++;
                            }

                            switch (concurrentSpaces)
                            {
                                case >= 4:
                                    lines[i] = lines[i][4..];
                                    break;
                                case 1:
                                    lines[i] = lines[i][concurrentSpaces..];
                                    break;
                            }
                        }
                    }
                }
                else
                {
                    lines[i] = $"{indentation}{lines[i]}";
                }
            }

            SelectedText = string.Join(Environment.NewLine, lines);

            return true;
        }

        return false;
    }

    private static void OnFontPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NoteTextBoxControl control)
            control.UpdateFont();
    }

    private void UpdateFont()
    {
        this.FontFamily = new(
            (UseMonoFont) ? MonoFontFamily : StandardFontFamily
        );
    }

    private static void OnWrapTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NoteTextBoxControl control)
            control.UpdateTextWrapping();
    }

    private void UpdateTextWrapping()
    {
        TextWrapping = (WrapText) ? TextWrapping.Wrap : TextWrapping.NoWrap;
    }

    private void SetReadOnly(bool isReadOnly)
    {
        IsReadOnly = isReadOnly;
    }

    private async void UpdateSpellCheckAsync()
    {
        if (_adorner == null || !BackgroundSpellCheck)
            return;

        // Cancel any previous running check
        _checkCancellationToken?.Cancel();
        _checkCancellationToken?.Dispose();
        _checkCancellationToken = new CancellationTokenSource();
        CancellationToken token = _checkCancellationToken.Token;

        string text = Text; // Cant access .Text from another thread, so add to variable.

        try
        {
            List<BackgroundSpellingError> errors = await Task.Run(
                () => FindSpellingErrors(text), token
            );

            if (token.IsCancellationRequested)
            {
                return;
            }

            _currentErrors = errors;
            _adorner.UpdateErrors(errors);
        }
        catch (OperationCanceledException)
        {
            // If new check was started Task will throw this exception to discard this result
        }
    }

    private List<BackgroundSpellingError> FindSpellingErrors(string text)
    {
        if (string.IsNullOrEmpty(text))
            return [];

        return _spellChecker.CheckText(text);
    }

    private static void OnBackgroundSpellCheckChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NoteTextBoxControl control)
            control.UpdateSpellCheckState();
    }

    private void UpdateSpellCheckState()
    {
        if (BackgroundSpellCheck)
        {
            UpdateSpellCheckAsync();
        }
        else
        {
            _updateTimer?.Stop();
            _checkCancellationToken?.Cancel();
            _currentErrors = [];
            _adorner?.UpdateErrors([]);
        }
    }
}
