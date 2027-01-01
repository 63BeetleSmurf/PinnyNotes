using CommunityToolkit.Mvvm.ComponentModel;
using PinnyNotes.Core.DataTransferObjects;
using System.ComponentModel;

namespace PinnyNotes.WpfUi.Models;

public class NoteModel : ObservableObject
{
    public NoteModel(NoteSettingsModel NoteSettings, string themeColourScheme)
    {

        Width = NoteSettings.DefaultWidth;
        Height = NoteSettings.DefaultHeight;

        IsPinned = NoteSettings.PinnedByDefault;

        ThemeColourScheme = themeColourScheme;
    }

    public NoteModel(NoteDto noteDto)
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

    public bool IsSaved { get; set => SetProperty(ref field, value); }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        if (e.PropertyName != nameof(IsSaved))
        {
            IsSaved = false;
        }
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
