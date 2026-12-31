using CommunityToolkit.Mvvm.ComponentModel;
using PinnyNotes.Core.DataTransferObjects;
using PinnyNotes.Core.Enums;
using PinnyNotes.WpfUi.Themes;
using System.ComponentModel;
using System.Windows.Media;

namespace PinnyNotes.WpfUi.Models;

public class NoteModel : ObservableObject
{
    public NoteModel(NoteSettingsModel NoteSettings, string themeColourScheme)
    {

        Width = NoteSettings.DefaultWidth;
        Height = NoteSettings.DefaultHeight;

        IsPinned = NoteSettings.PinnedByDefault;

        ThemeColourScheme = themeColourScheme;

        TransparencyEnabled = (NoteSettings.TransparencyMode != TransparencyMode.Disabled);
    }

    public NoteModel(NoteDto noteDto, NoteSettingsModel NoteSettings)
    {
        Id = noteDto.Id;

        Content = noteDto.Content;

        X = noteDto.X;
        Y = noteDto.Y;
        Width = noteDto.Width;
        Height = noteDto.Height;

        GravityX = noteDto.GravityX;
        GravityY = noteDto.GravityY;

        ThemeColourScheme = noteDto.ThemeColourScheme;

        IsPinned = noteDto.IsPinned;
        IsOpen = noteDto.IsOpen;

        ReminderTrigger = noteDto.ReminderTrigger;

        TransparencyEnabled = (NoteSettings.TransparencyMode != TransparencyMode.Disabled);
    }

    public int Id { get; set => SetProperty(ref field, value); }

    public string Content { get; set => SetProperty(ref field, value); } = "";

    public double X { get; set => SetProperty(ref field, value); }
    public double Y { get; set => SetProperty(ref field, value); }

    public double Width { get; set => SetProperty(ref field, value); }
    public double Height { get; set => SetProperty(ref field, value); }

    public int GravityX { get; set => SetProperty(ref field, value); }
    public int GravityY { get; set => SetProperty(ref field, value); }

    public string ThemeColourScheme { get; set => SetProperty(ref field, value); }

    public bool IsPinned { get; set => SetProperty(ref field, value); }
    public bool IsOpen { get; set => SetProperty(ref field, value); }

    public DateTime? ReminderTrigger { get; set => SetProperty(ref field, value); }


    public nint WindowHandle { get; set; }

    public bool IsFocused { get; set => SetProperty(ref field, value); }

    public bool TransparencyEnabled { get; set => SetProperty(ref field, value); }
    public double Opacity { get; set => SetProperty(ref field, value); }
    public bool ShowInTaskbar { get; set => SetProperty(ref field, value); }

    public Brush Background { get; set => SetProperty(ref field, value); } = Brushes.LightGray;
    public Brush BorderBrush { get; set => SetProperty(ref field, value); } = Brushes.DarkGray;
    public Brush TitleGridBackground { get; set => SetProperty(ref field, value); } = Brushes.Gray;
    public Brush TitleGridButtonForeground { get; set => SetProperty(ref field, value); } = Brushes.DarkGray;
    public Brush ContentTextBoxForeground { get; set => SetProperty(ref field, value); } = Brushes.Black;

    public bool IsSaved { get; set => SetProperty(ref field, value); }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        if (e.PropertyName != nameof(IsSaved))
        {
            IsSaved = false;
        }
    }

    public void UpdateBrushes(Palette palette)
    {
        Background = new SolidColorBrush(palette.Background);
        BorderBrush = new SolidColorBrush(palette.Border);
        TitleGridBackground = new SolidColorBrush(palette.Title);
        TitleGridButtonForeground = new SolidColorBrush(palette.Button);
        ContentTextBoxForeground = new SolidColorBrush(palette.Text);
    }

    public NoteDto ToDto()
    {
        NoteDto noteDto = new(
            Id,

            Content,

            X,
            Y,
            Width,
            Height,

            GravityX,
            GravityY,

            ThemeColourScheme,

            IsPinned,
            IsOpen,

            ReminderTrigger
        );

        return noteDto;
    }
}
