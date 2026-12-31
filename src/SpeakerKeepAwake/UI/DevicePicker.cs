using System.Drawing.Drawing2D;

namespace SpeakerKeepAwake.UI;

/// <summary>Campo de escolha da caixa, com menu no mesmo estilo do menu da bandeja.</summary>
public sealed class DevicePicker(ThemePalette theme) : ChoiceControl(theme)
{
    private ContextMenuStrip? _menu;
    private Font? _menuFont;
    private bool _hover;

    public event EventHandler? DropDownOpening;

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnClick(EventArgs e) { Focus(); Open(); base.OnClick(e); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Enter or Keys.Space) { Open(); e.Handled = true; }
        base.OnKeyDown(e);
    }

    private void Open()
    {
        DropDownOpening?.Invoke(this, EventArgs.Empty);
        _menu?.Dispose();
        _menu = new ContextMenuStrip
        {
            Renderer = new CheckRenderer(Theme),
            BackColor = Theme.CardBackground,
            ShowImageMargin = false,
            ShowCheckMargin = true,
            Font = _menuFont ??= Drawing.TextFont(9.75f)
        };
        for (var index = 0; index < Items.Count; index++)
        {
            var choice = index;
            var item = new ToolStripMenuItem(Items[index].ToString())
            {
                Checked = index == SelectedIndex,
                ForeColor = Theme.PrimaryText,
                AutoSize = false,
                Size = new Size(Width - 2, 32 * DeviceDpi / 96)
            };
            item.Click += (_, _) => SelectedIndex = choice;
            _menu.Items.Add(item);
        }

        _menu.Show(this, new Point(0, Height + 4));
    }

    protected override void OnPaint(PaintEventArgs eventArgs)
    {
        var graphics = eventArgs.Graphics;
        var scale = DeviceDpi / 96f;
        graphics.Clear(Parent?.BackColor ?? Theme.CardBackground);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        var bounds = new RectangleF(0, 0, Width - 1, Height - 1);
        var fill = _hover ? Drawing.Mix(Theme.FieldBackground, Theme.PrimaryText, 0.06f) : Theme.FieldBackground;
        Drawing.Fill(graphics, bounds, 10 * scale, fill);
        if (Focused && ShowFocusCues) Drawing.Outline(graphics, bounds, 10 * scale, Theme.PrimaryText, 2 * scale);

        var inset = (int)(12 * scale);
        var chevron = (int)(32 * scale);
        using var font = Drawing.TextFont(9.75f);
        TextRenderer.DrawText(graphics, SelectedItem?.ToString() ?? "Escolha a caixa", font,
            new Rectangle(inset, 0, Width - inset - chevron, Height), Theme.PrimaryText,
            TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPadding);
        using var icons = Drawing.IconFont(8f);
        TextRenderer.DrawText(graphics, "\uE70D", icons, new Rectangle(Width - chevron, 0, chevron, Height),
            Theme.SecondaryText, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    // A marca padrão do WinForms é uma caixa azul do sistema.
    private sealed class CheckRenderer(ThemePalette theme)
        : ToolStripProfessionalRenderer(new FluentMenuColorTable(theme))
    {
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            using var icons = Drawing.IconFont(9f);
            var area = new Rectangle(0, 0, e.ImageRectangle.Right + 4, e.Item.Height);
            TextRenderer.DrawText(e.Graphics, "\uE73E", icons, area, theme.Accent,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _menu?.Dispose();
            _menuFont?.Dispose();
        }

        base.Dispose(disposing);
    }
}
