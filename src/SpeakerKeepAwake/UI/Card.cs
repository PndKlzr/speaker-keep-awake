using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace SpeakerKeepAwake.UI;

/// <summary>Superfície arredondada; as linhas separam os ajustes agrupados nela.</summary>
internal sealed class Card : Panel
{
    private readonly ThemePalette _theme;

    public Card(ThemePalette theme)
    {
        _theme = theme;
        BackColor = theme.CardBackground;
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int[] Separators { get; set; } = [];

    protected override void OnPaint(PaintEventArgs eventArgs)
    {
        var graphics = eventArgs.Graphics;
        var scale = DeviceDpi / 96f;
        graphics.Clear(Parent?.BackColor ?? _theme.WindowBackground);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var bounds = new RectangleF(0, 0, Width - 1, Height - 1);
        Drawing.Fill(graphics, bounds, 12 * scale, _theme.CardBackground);
        Drawing.Outline(graphics, bounds, 12 * scale, _theme.Border, scale);

        using var line = new Pen(_theme.Border, scale);
        foreach (var y in Separators)
            graphics.DrawLine(line, 16 * scale, y * scale, Width - 16 * scale, y * scale);
    }
}
