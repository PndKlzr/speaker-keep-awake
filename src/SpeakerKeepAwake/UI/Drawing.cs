using System.Drawing.Drawing2D;

namespace SpeakerKeepAwake.UI;

internal static class Drawing
{
    private static readonly HashSet<string> Installed =
        new(FontFamily.Families.Select(family => family.Name), StringComparer.OrdinalIgnoreCase);

    // Segoe UI Variable e Fluent Icons só existem no Windows 11.
    public static Font TextFont(float size) =>
        new(Pick("Segoe UI Variable Text", "Segoe UI"), size);

    public static Font StrongFont(float size) =>
        new(Pick("Segoe UI Variable Text Semibold", "Segoe UI Semibold"), size);

    public static Font DisplayFont(float size) =>
        new(Pick("Segoe UI Variable Display Semib", "Segoe UI Semibold"), size);

    public static Font IconFont(float size) =>
        new(Pick("Segoe Fluent Icons", "Segoe MDL2 Assets"), size);

    public static GraphicsPath Rounded(RectangleF bounds, float radius)
    {
        var diameter = Math.Min(radius * 2f, Math.Min(bounds.Width, bounds.Height));
        var path = new GraphicsPath();
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void Fill(Graphics graphics, RectangleF bounds, float radius, Color color)
    {
        using var path = Rounded(bounds, radius);
        using var brush = new SolidBrush(color);
        graphics.FillPath(brush, path);
    }

    public static void Outline(Graphics graphics, RectangleF bounds, float radius, Color color, float width)
    {
        using var path = Rounded(RectangleF.Inflate(bounds, -width / 2f, -width / 2f), radius);
        using var pen = new Pen(color, width);
        graphics.DrawPath(pen, path);
    }

    public static Color Mix(Color from, Color to, float amount) => Color.FromArgb(
        (int)(from.R + (to.R - from.R) * amount),
        (int)(from.G + (to.G - from.G) * amount),
        (int)(from.B + (to.B - from.B) * amount));

    private static string Pick(string preferred, string fallback) =>
        Installed.Contains(preferred) ? preferred : fallback;
}
