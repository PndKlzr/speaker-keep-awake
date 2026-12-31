using Microsoft.Win32;

namespace SpeakerKeepAwake.UI;

/// <summary>Neutros de grafite e um único destaque âmbar, que sempre quer dizer "acordada".</summary>
public sealed record ThemePalette(
    bool IsDark,
    Color WindowBackground,
    Color CardBackground,
    Color FieldBackground,
    Color PrimaryText,
    Color SecondaryText,
    Color Border,
    Color Accent,
    Color ToggleOff)
{
    public Color OnAccent => Color.FromArgb(27, 29, 34);
    public Color Danger => IsDark ? Color.FromArgb(255, 122, 110) : Color.FromArgb(186, 38, 25);

    public static ThemePalette Create(bool isDark) => isDark
        ? new(
            true,
            Color.FromArgb(23, 25, 30),
            Color.FromArgb(33, 36, 43),
            Color.FromArgb(46, 50, 59),
            Color.FromArgb(242, 243, 245),
            Color.FromArgb(163, 169, 182),
            Color.FromArgb(52, 57, 68),
            Color.FromArgb(255, 181, 71),
            Color.FromArgb(93, 99, 112))
        : new(
            false,
            Color.FromArgb(241, 242, 245),
            Color.White,
            Color.FromArgb(236, 238, 242),
            Color.FromArgb(27, 29, 34),
            Color.FromArgb(92, 98, 113),
            Color.FromArgb(227, 229, 234),
            Color.FromArgb(222, 126, 0),
            Color.FromArgb(144, 150, 163));

    public static ThemePalette FromSystem()
    {
        const string key = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        var value = Registry.GetValue(key, "AppsUseLightTheme", 1);
        return Create(value is int intValue && intValue == 0);
    }
}
