using PinnyNotes.Core.Enums;
using PinnyNotes.WpfUi.Helpers;
using PinnyNotes.WpfUi.Models;
using System.Windows;

namespace PinnyNotes.WpfUi.Services;

public class NotePositionService(SettingsService settingsService)
{
    private readonly SettingsService _settingsService = settingsService;

    public void SetInitialPosition(NoteModel note, NoteModel? parent = null, Rect? currentScreenBounds = null)
    {
        int noteMargin = 45;

        Point position = new(0, 0);
        Rect screenBounds = currentScreenBounds ?? ScreenHelper.GetPrimaryScreenBounds();

        if (parent != null)
        {
            note.GravityX = parent.GravityX;
            note.GravityY = parent.GravityY;

            position.X = parent.X + (noteMargin * note.GravityX);
            position.Y = parent.Y + (noteMargin * note.GravityY);
        }
        else
        {
            int screenMargin = 78;

            switch (_settingsService.NoteSettings.StartupPosition)
            {
                case StartupPosition.TopLeft:
                case StartupPosition.MiddleLeft:
                case StartupPosition.BottomLeft:
                    position.X = screenBounds.Left + screenMargin;
                    note.GravityX = 1;
                    break;
                case StartupPosition.TopCentre:
                case StartupPosition.MiddleCentre:
                case StartupPosition.BottomCentre:
                    position.X = screenBounds.Left + screenBounds.Width / 2 - note.Width / 2;
                    note.GravityX = 1;
                    break;
                case StartupPosition.TopRight:
                case StartupPosition.MiddleRight:
                case StartupPosition.BottomRight:
                    position.X = screenBounds.Left + screenBounds.Width - screenMargin - note.Width;
                    note.GravityX = -1;
                    break;
            }

            switch (_settingsService.NoteSettings.StartupPosition)
            {
                case StartupPosition.TopLeft:
                case StartupPosition.TopCentre:
                case StartupPosition.TopRight:
                    position.Y = screenBounds.Top + screenMargin;
                    note.GravityY = 1;
                    break;
                case StartupPosition.MiddleLeft:
                case StartupPosition.MiddleCentre:
                case StartupPosition.MiddleRight:
                    position.Y = screenBounds.Top + screenBounds.Height / 2 - note.Height / 2;
                    note.GravityY = -1;
                    break;
                case StartupPosition.BottomLeft:
                case StartupPosition.BottomCentre:
                case StartupPosition.BottomRight:
                    position.Y = screenBounds.Top + screenBounds.Height - screenMargin - note.Height;
                    note.GravityY = -1;
                    break;
            }
        }

        // Apply noteMargin if another window is already in that position
        Point[] usedPositions = [..
            Application.Current.Windows
                .OfType<Window>()
                .Select(w => new Point(w.Left, w.Top))
        ];
        while (usedPositions.Contains(position))
        {
            double newX = position.X + (noteMargin * note.GravityX);
            if (newX < screenBounds.Left)
            {
                newX = screenBounds.Left;
            }
            else if (newX + note.Width > screenBounds.Right)
            {
                newX = screenBounds.Right - note.Width;
            }

            double newY = position.Y + (noteMargin * note.GravityY);
            if (newY < screenBounds.Top)
            {
                newY = screenBounds.Top;
            }
            else if (newY + note.Height > screenBounds.Bottom)
            {
                newY = screenBounds.Bottom - note.Height;
            }

            if (position.X == newX && position.Y == newY)
            {
                break;
            }

            position.X = newX;
            position.Y = newY;
        }

        note.X = position.X;
        note.Y = position.Y;
    }
}
