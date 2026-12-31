using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace SpeakerKeepAwake.UI;

internal enum PillStyle
{
    Primary,
    Secondary,
    Link,
    Switch,
    Row
}

internal sealed class PillButton : Button
{
    private readonly ThemePalette _theme;
    private PillStyle _style;
    private bool _hover;
    private bool _pressed;

    public PillButton(ThemePalette theme, PillStyle style = PillStyle.Secondary)
    {
        _theme = theme;
        _style = style;
        Cursor = Cursors.Hand;
        Font = Drawing.StrongFont(9.5f);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public PillStyle Style
    {
        get => _style;
        set { _style = value; Invalidate(); }
    }

    /// <summary>Posição da chave no estilo <see cref="PillStyle.Switch"/>.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool On { get; set; }

    /// <summary>Segunda linha do estilo <see cref="PillStyle.Row"/>.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Detail { get; set; } = string.Empty;

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = _pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _pressed = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs eventArgs)
    {
        var graphics = eventArgs.Graphics;
        var scale = DeviceDpi / 96f;
        var surface = Parent?.BackColor ?? _theme.WindowBackground;
        graphics.Clear(surface);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        var bounds = new RectangleF(0, 0, Width - 1, Height - 1);
        var shade = _pressed ? 0.12f : _hover ? 0.06f : 0f;
        var radius = _style == PillStyle.Row ? 12 * scale : Height / 2f;
        var fill = _style switch
        {
            PillStyle.Primary => Drawing.Mix(_theme.Accent, _theme.PrimaryText, shade),
            PillStyle.Link => Drawing.Mix(surface, _theme.PrimaryText, shade),
            PillStyle.Secondary => Drawing.Mix(surface, _theme.PrimaryText, shade),
            _ => Drawing.Mix(_theme.CardBackground, _theme.PrimaryText, shade)
        };
        Drawing.Fill(graphics, bounds, radius, fill);
        if (_style is PillStyle.Secondary or PillStyle.Switch or PillStyle.Row)
            Drawing.Outline(graphics, bounds, radius, _theme.Border, scale);
        if (Focused && ShowFocusCues)
            Drawing.Outline(graphics, bounds, radius, _theme.PrimaryText, 2 * scale);

        if (_style == PillStyle.Switch) { PaintSwitch(graphics, scale); return; }
        if (_style == PillStyle.Row) { PaintRow(graphics, scale); return; }

        var text = _style switch
        {
            PillStyle.Primary => _theme.OnAccent,
            PillStyle.Link => _theme.SecondaryText,
            _ => _theme.PrimaryText
        };
        TextRenderer.DrawText(graphics, Text, Font, ClientRectangle, text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    private void PaintSwitch(Graphics graphics, float scale)
    {
        var track = new RectangleF(Width - 46 * scale, (Height - 20 * scale) / 2f, 36 * scale, 20 * scale);
        Drawing.Fill(graphics, track, track.Height / 2f, On ? _theme.Accent : _theme.ToggleOff);
        var knob = 14 * scale;
        using var brush = new SolidBrush(Color.White);
        graphics.FillEllipse(brush,
            On ? track.Right - knob - 3 * scale : track.Left + 3 * scale, track.Top + 3 * scale, knob, knob);

        TextRenderer.DrawText(graphics, Text, Font,
            new Rectangle((int)(16 * scale), 0, (int)(track.Left - 20 * scale), Height), _theme.PrimaryText,
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
    }

    private void PaintRow(Graphics graphics, float scale)
    {
        var badge = new RectangleF(12 * scale, (Height - 34 * scale) / 2f, 34 * scale, 34 * scale);
        var tint = Drawing.Mix(_theme.CardBackground, _theme.Accent, 0.16f);
        using (var brush = new SolidBrush(tint)) graphics.FillEllipse(brush, badge);

        const TextFormatFlags centered =
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
        using var icons = Drawing.IconFont(11f);
        TextRenderer.DrawText(graphics, "\uE9E9", icons, Rectangle.Round(badge), _theme.Accent, tint, centered);
        using var chevron = Drawing.IconFont(9f);
        TextRenderer.DrawText(graphics, "\uE76C", chevron,
            new Rectangle((int)(Width - 36 * scale), 0, (int)(24 * scale), Height), _theme.SecondaryText, centered);

        var left = (int)(58 * scale);
        var width = Width - left - (int)(40 * scale);
        const TextFormatFlags line =
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
            TextFormatFlags.NoPadding;
        TextRenderer.DrawText(graphics, Text, Font,
            new Rectangle(left, Height / 2 - (int)(20 * scale), width, (int)(20 * scale)), _theme.PrimaryText, line);
        using var small = Drawing.TextFont(8.5f);
        TextRenderer.DrawText(graphics, Detail, small,
            new Rectangle(left, Height / 2 + (int)(1 * scale), width, (int)(18 * scale)), _theme.SecondaryText, line);
    }
}
