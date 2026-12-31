using System.Windows.Media;

namespace PinnyNotes.WpfUi.Themes;

public class ColourScheme(string name, string iconColourHex, Palette light, Palette dark)
{
    public string Name { get; set; } = name;
    public Color IconColour { get; set; } = (Color)ColorConverter.ConvertFromString(iconColourHex);
    public Palette Light { get; set; } = light;
    public Palette Dark { get; set; } = dark;
}
