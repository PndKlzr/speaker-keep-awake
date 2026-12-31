using System.Drawing.Drawing2D;

namespace SpeakerKeepAwake.UI;

/// <summary>Poucas opções curtas, todas visíveis e a um clique.</summary>
public sealed class SegmentedControl(ThemePalette theme) : ChoiceControl(theme)
{
    private int _hover = -1;

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var index = IndexAt(e.X);
        if (index != _hover) { _hover = index; Invalidate(); }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e) { _hover = -1; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        if (e.Button == MouseButtons.Left) SelectedIndex = IndexAt(e.X);
        base.OnMouseDown(e);
    }

    protected override void OnPaint(PaintEventArgs eventArgs)
    {
        var graphics = eventArgs.Graphics;
        var scale = DeviceDpi / 96f;
        graphics.Clear(Parent?.BackColor ?? Theme.CardBackground);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        var track = new RectangleF(0, 0, Width - 1, Height - 1);
        Drawing.Fill(graphics, track, 10 * scale, Theme.FieldBackground);
        if (Focused && ShowFocusCues) Drawing.Outline(graphics, track, 10 * scale, Theme.PrimaryText, 2 * scale);
        if (Items.Count == 0) return;

        var width = (Width - 6 * scale) / Items.Count;
        using var strong = Drawing.StrongFont(9f);
        using var regular = Drawing.TextFont(9f);
        for (var index = 0; index < Items.Count; index++)
        {
            var cell = new RectangleF(3 * scale + index * width, 3 * scale, width, Height - 7 * scale);
            var selected = index == SelectedIndex;
            if (selected) Drawing.Fill(graphics, cell, 7 * scale, Theme.Accent);
            else if (index == _hover)
                Drawing.Fill(graphics, cell, 7 * scale, Drawing.Mix(Theme.FieldBackground, Theme.PrimaryText, 0.08f));

            TextRenderer.DrawText(graphics, Items[index].ToString(), selected ? strong : regular,
                Rectangle.Round(cell), selected ? Theme.OnAccent : Theme.PrimaryText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        }
    }

    private int IndexAt(int x) =>
        Items.Count == 0 ? -1 : Math.Clamp(x * Items.Count / Math.Max(1, Width), 0, Items.Count - 1);
}
