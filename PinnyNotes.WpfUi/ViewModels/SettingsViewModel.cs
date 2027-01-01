using CommunityToolkit.Mvvm.ComponentModel;
using PinnyNotes.Core.Configurations;
using PinnyNotes.Core.Enums;
using PinnyNotes.WpfUi.Models;
using PinnyNotes.WpfUi.Services;
using System.Collections.ObjectModel;
using System.Drawing.Text;

namespace PinnyNotes.WpfUi.ViewModels;

public class SettingsViewModel : ObservableObject
{
    private readonly SettingsService _settingsService;

    public SettingsViewModel(ApplicationConfiguration applicationConfiguration, SettingsService settingsService)
    {
        _settingsService = settingsService;

        ApplicationSettings = _settingsService.ApplicationSettings;
        NoteSettings = _settingsService.NoteSettings;
        EditorSettings = _settingsService.EditorSettings;
        ToolSettings = _settingsService.ToolSettings;

        IsStartWithWindowsEnabled = (applicationConfiguration.Mode == ApplicationMode.Normal);

        LoadTitleBarItems();
    }

    public ApplicationSettingsModel ApplicationSettings { get; set; }
    public NoteSettingsModel NoteSettings { get; set; }
    public EditorSettingsModel EditorSettings { get; set; }
    public ToolSettingsModel ToolSettings { get; set; }

    public static KeyValuePair<StartupBehaviour, string>[] StartupBehaviourList { get; } = [
        new(StartupBehaviour.RestoreOpenNotes, "Restore open notes"),
        new(StartupBehaviour.CreateNewNote, "Create new note"),
        new(StartupBehaviour.ShowManagementWindow, "Show Management Window")
    ];

    public static KeyValuePair<NewInstanceBehaviour, string>[] NewInstanceBehaviourList { get; } = [
        new(NewInstanceBehaviour.CreateNewNote, "Create new note"),
        new(NewInstanceBehaviour.ShowManagementWindow, "Show Management Window")
    ];

    public static KeyValuePair<StartupPosition, string>[] StartupPositionsList { get; } = [
        new(StartupPosition.TopLeft, "Top left"),
        new(StartupPosition.TopCentre, "Top centre"),
        new(StartupPosition.TopRight, "Top right"),
        new(StartupPosition.MiddleLeft, "Middle left"),
        new(StartupPosition.MiddleCentre, "Middle centre"),
        new(StartupPosition.MiddleRight, "Middle right"),
        new(StartupPosition.BottomLeft, "Bottom left"),
        new(StartupPosition.BottomCentre, "Bottom centre"),
        new(StartupPosition.BottomRight, "Bottom right")
    ];

    public static KeyValuePair<MinimizeMode, string>[] MinimizeModeList { get; } = [
        new(MinimizeMode.Allow, "Yes"),
        new(MinimizeMode.Prevent, "No"),
        new(MinimizeMode.PreventIfPinned, "When not pinned")
    ];

    public static KeyValuePair<VisibilityMode, string>[] VisibilityModeList { get; } = [
        new(VisibilityMode.ShowInTaskbar, "Show in taskbar"),
        new(VisibilityMode.HideInTaskbar, "Hide in taskbar"),
        new(VisibilityMode.HideInTaskbarAndTaskSwitcher, "Hide in taskbar and task switcher")
    ];

    public static KeyValuePair<ColourMode, string>[] ColourModeList { get; } = [
        new(ColourMode.Light, "Light"),
        new(ColourMode.Dark, "Dark"),
        new(ColourMode.System, "System default")
    ];

    public static KeyValuePair<TransparencyMode, string>[] TransparencyModeList { get; } = [
        new(TransparencyMode.Disabled, "Disabled"),
        new(TransparencyMode.Enabled, "Enabled"),
        new(TransparencyMode.WhenPinned, "Only when pinned")
    ];

    public static KeyValuePair<string, string>[] FontFamilyList { get; } = [..
        new InstalledFontCollection().Families
                                     .Select(f => new KeyValuePair<string, string>(f.Name, f.Name))
    ];

    public static KeyValuePair<CopyAction, string>[] CopyActionList { get; } = [
        new(CopyAction.None, "None"),
        new(CopyAction.CopySelected, "Copy selected"),
        new(CopyAction.CopyLine, "Copy line"),
        new(CopyAction.CopyAll, "Copy all")
    ];

    public static KeyValuePair<PasteAction, string>[] PasteActionList { get; } = [
        new(PasteAction.None, "None"),
        new(PasteAction.Paste, "Paste"),
        new(PasteAction.PasteAndReplaceAll, "Paste and replace all"),
        new(PasteAction.PasteAtEnd, "Paste at end")
    ];

    public static KeyValuePair<CopyFallbackAction, string>[] CopyFallbackActionList { get; } = [
        new(CopyFallbackAction.None, "None"),
        new(CopyFallbackAction.CopyLine, "Copy line"),
        new(CopyFallbackAction.CopyNote, "Copy note")
    ];

    public static KeyValuePair<ToolState, string>[] ToolStateList { get; } = [
        new(ToolState.Disabled, "Disabled"),
        new(ToolState.Enabled, "Enabled"),
        new(ToolState.Favourite, "Favourite")
    ];

    public bool IsStartWithWindowsEnabled { get; }

    public ObservableCollection<TitleBarItemModel> SelectedTitleBarItems { get; } = [];
    public ObservableCollection<TitleBarItemModel> AvailableTitleBarItems { get; } = [];

    public void LoadTitleBarItems()
    {
        SelectedTitleBarItems.Clear();
        foreach (NoteTitleBarItem type in NoteSettings.TitleBarItems)
        {
            SelectedTitleBarItems.Add(new(type));
        }

        // The spacer is multi use so always kept available
        AvailableTitleBarItems.Clear();
        foreach (NoteTitleBarItem type in Enum.GetValues<NoteTitleBarItem>())
        {
            if (type == NoteTitleBarItem.Spacer || !NoteSettings.TitleBarItems.Contains(type))
            {
                AvailableTitleBarItems.Add(new(type));
            }
        }
    }

    public void SaveTitleBarItems()
    {
        NoteSettings.TitleBarItems = [.. SelectedTitleBarItems.Select(i => i.Type)];
    }

    public TitleBarItemModel MoveTitleBarItem(TitleBarItemModel item, ObservableCollection<TitleBarItemModel> target, int index)
    {
        if (target.Contains(item))
        {
            target.Move(target.IndexOf(item), Math.Min(index, target.Count - 1));
            return item;
        }

        if (item.Type == NoteTitleBarItem.Spacer)
        {
            if (target == AvailableTitleBarItems)
            {
                SelectedTitleBarItems.Remove(item);
                return AvailableTitleBarItems.First(i => i.Type == NoteTitleBarItem.Spacer);
            }

            item = new(NoteTitleBarItem.Spacer);
        }
        else
        {
            SelectedTitleBarItems.Remove(item);
            AvailableTitleBarItems.Remove(item);
        }

        target.Insert(Math.Min(index, target.Count), item);
        return item;
    }
}
