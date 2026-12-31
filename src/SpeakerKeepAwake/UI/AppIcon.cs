using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace SpeakerKeepAwake.UI;

public static class AppIcon
{
    public static Icon Create() => Create(32);

    public static Icon Create(int size)
    {
        if (size is < 16 or > 256) throw new ArgumentOutOfRangeException(nameof(size));

        using var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        graphics.Clear(Color.Transparent);

        var scale = size / 32f;
        var tile = new RectangleF(1.5f * scale, 1.5f * scale, 29f * scale, 29f * scale);
        using var tilePath = RoundedRectangle(tile, 7f * scale);
        using var background = new LinearGradientBrush(
            tile,
            Color.FromArgb(255, 193, 92),
            Color.FromArgb(244, 140, 30),
            LinearGradientMode.ForwardDiagonal);
        graphics.FillPath(background, tilePath);
        using var highlight = new Pen(Color.FromArgb(90, 255, 255, 255), Math.Max(1f, scale));
        graphics.DrawPath(highlight, tilePath);

        // Desenho contido: sobra pelo menos 1/8 de margem em volta, em qualquer tamanho.
        PointF[] speaker =
        [
            new(7f * scale, 13f * scale), new(11f * scale, 13f * scale), new(15.5f * scale, 9f * scale),
            new(15.5f * scale, 23f * scale), new(11f * scale, 19f * scale), new(7f * scale, 19f * scale)
        ];
        var ink = Color.FromArgb(27, 29, 34);
        using var foreground = new SolidBrush(ink);
        graphics.FillPolygon(foreground, speaker);

        using var wave = new Pen(ink, Math.Max(1.3f, 2.1f * scale))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        if (size < 24) // uma onda só, maior, para não sumir em 16 px
            graphics.DrawArc(wave, 13.5f * scale, 10f * scale, 10f * scale, 12f * scale, -55, 110);
        else
            graphics.DrawArc(wave, 13.5f * scale, 12f * scale, 7f * scale, 8f * scale, -55, 110);
        if (size >= 24)
            graphics.DrawArc(wave, 12f * scale, 8.5f * scale, 13f * scale, 15f * scale, -52, 104);

        var handle = bitmap.GetHicon();
        try
        {
            using var borrowed = Icon.FromHandle(handle);
            return (Icon)borrowed.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    private static GraphicsPath RoundedRectangle(RectangleF bounds, float radius)
    {
        var diameter = radius * 2f;
        var path = new GraphicsPath();
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr handle);
}
