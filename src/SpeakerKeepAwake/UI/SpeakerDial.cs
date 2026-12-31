using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace SpeakerKeepAwake.UI;

public enum DialState
{
    Off,
    Resting,
    Playing,
    Holding,
    Waiting,
    Error
}

/// <summary>
/// Um alto-falante visto de frente. O anel em volta é o tempo que ainda resta
/// antes de a caixa poder dormir; âmbar quer dizer que o sinal está ligado.
/// </summary>
public sealed class SpeakerDial : Control
{
    private readonly ThemePalette _theme;
    private DialState _state = DialState.Resting;
    private float _fraction;
    private string? _countdown;
    private readonly System.Windows.Forms.Timer _animation = new() { Interval = 33 };
    private readonly Stopwatch _clock = new();
    private readonly Func<bool> _animationsAllowed;

    public SpeakerDial(ThemePalette theme, Func<bool>? animationsAllowed = null)
    {
        _theme = theme;
        _animationsAllowed = animationsAllowed ?? WindowsAnimationsEnabled;
        _animation.Tick += (_, _) => Invalidate();
        AccessibleRole = AccessibleRole.Graphic;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
    }

    public bool IsAnimating => _animation.Enabled;

    public void Show(DialState state, float fraction = 0f, string? countdown = null)
    {
        fraction = Math.Clamp(fraction, 0f, 1f);
        if (state == _state && countdown == _countdown && Math.Abs(fraction - _fraction) < 0.002f) return;

        _state = state;
        _fraction = fraction;
        _countdown = countdown;
        SyncAnimation();
        Invalidate();
    }

    protected override void OnVisibleChanged(EventArgs eventArgs)
    {
        base.OnVisibleChanged(eventArgs);
        SyncAnimation();
    }

    // Esconder a janela não avisa os controles filhos, então o mostrador escuta a própria janela.
    protected override void OnParentChanged(EventArgs eventArgs)
    {
        base.OnParentChanged(eventArgs);
        if (FindForm() is not { } form) return;
        form.VisibleChanged += (_, _) => SyncAnimation();
        form.Resize += (_, _) => SyncAnimation();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _animation.Dispose();
        base.Dispose(disposing);
    }

    // Só gasta CPU quando há o que mostrar: tocando, na tela e com animações ligadas no Windows.
    private void SyncAnimation()
    {
        var animate = _state == DialState.Playing && Visible && _animationsAllowed()
            && FindForm()?.WindowState != FormWindowState.Minimized;
        if (animate == _animation.Enabled) return;

        _animation.Enabled = animate;
        if (animate) _clock.Restart();
        Invalidate();
    }

    private static bool WindowsAnimationsEnabled()
    {
        const uint getClientAreaAnimation = 0x1042;
        var enabled = true;
        return !SystemParametersInfo(getClientAreaAnimation, 0, ref enabled, 0) || enabled;
    }

    // Ondas saindo dos dois lados; paradas quando a animação está desligada.
    private void PaintWaves(Graphics graphics, PointF center, float scale, float seconds)
    {
        const int waves = 3;
        for (var index = 0; index < waves; index++)
        {
            var progress = _animation.Enabled
                ? (seconds * 0.6f + index / (float)waves) % 1f
                : (index + 0.5f) / waves;
            var radius = (92f + 40f * progress) * scale;
            var alpha = (int)(230 * Math.Sin(Math.PI * Math.Min(0.95f, progress + 0.05f)));
            using var pen = new Pen(Color.FromArgb(alpha, _theme.Accent), 3 * scale)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            var circle = Circle(center, radius);
            graphics.DrawArc(pen, circle, -26, 52);
            graphics.DrawArc(pen, circle, 154, 52);
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(
        uint action, uint parameter, [MarshalAs(UnmanagedType.Bool)] ref bool value, uint update);

    protected override void OnPaint(PaintEventArgs eventArgs)
    {
        var graphics = eventArgs.Graphics;
        var scale = Height / 176f;
        var seconds = _animation.Enabled ? (float)_clock.Elapsed.TotalSeconds : 0f;
        // O cone "bate" de leve enquanto toca.
        var beat = _animation.Enabled ? 1f + 0.045f * (float)Math.Pow(Math.Sin(seconds * Math.PI * 1.7), 2) : 1f;
        graphics.Clear(Parent?.BackColor ?? _theme.WindowBackground);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

        var center = new PointF(Width / 2f, Height / 2f);
        var awake = _state is DialState.Playing or DialState.Holding;
        var signal = _state == DialState.Error ? _theme.Danger : _theme.Accent;
        var surface = _theme.CardBackground;

        // Anel: trilho e, por cima, o tempo restante.
        var ring = Circle(center, 82 * scale);
        using (var track = new Pen(_theme.IsDark ? _theme.FieldBackground : _theme.Border, 6 * scale))
        {
            if (_state == DialState.Waiting) track.DashPattern = [1.2f, 1.4f];
            graphics.DrawEllipse(track, ring);
        }

        var sweep = _state switch
        {
            DialState.Playing or DialState.Error => 360f,
            DialState.Holding => 360f * _fraction,
            _ => 0f
        };
        if (sweep > 0)
        {
            using var arc = new Pen(signal, 6 * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            if (sweep >= 360f) graphics.DrawEllipse(arc, ring);
            else graphics.DrawArc(arc, ring, -90f, sweep);
        }

        if (_state == DialState.Playing) PaintWaves(graphics, center, scale, seconds);

        // Borda de suspensão, cone e calota.
        FillCircle(graphics, center, 70 * scale, surface);
        StrokeCircle(graphics, center, 63 * scale, _theme.FieldBackground, 8 * scale);
        using (var cone = new GraphicsPath())
        {
            cone.AddEllipse(Circle(center, 55 * scale * beat));
            using var shade = new PathGradientBrush(cone)
            {
                CenterColor = Drawing.Mix(surface, _theme.PrimaryText, _theme.IsDark ? 0.02f : 0.12f),
                SurroundColors = [Drawing.Mix(surface, _theme.PrimaryText, _theme.IsDark ? 0.12f : 0.03f)]
            };
            graphics.FillPath(shade, cone);
        }

        var cap = awake ? Drawing.Mix(surface, _theme.Accent, _theme.IsDark ? 0.22f : 0.14f) : surface;
        FillCircle(graphics, center, 36 * scale * beat, cap);
        StrokeCircle(graphics, center, 36 * scale * beat, awake ? _theme.Accent : _theme.Border, 1.5f * scale);

        var ink = _state switch
        {
            DialState.Playing or DialState.Holding => _theme.IsDark ? _theme.Accent : _theme.PrimaryText,
            DialState.Error => _theme.Danger,
            _ => _theme.SecondaryText
        };
        var area = Rectangle.Round(Circle(center, 36 * scale));
        const TextFormatFlags centered =
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
        if (_countdown is not null)
        {
            using var digits = Drawing.DisplayFont(17f);
            TextRenderer.DrawText(graphics, _countdown, digits, area, ink, cap, centered);
            return;
        }

        var glyph = _state switch
        {
            DialState.Playing => "\uE767",
            DialState.Resting => "\uE708",
            DialState.Off => "\uE7E8",
            DialState.Error => "\uE7BA",
            _ => "\uE702"
        };
        using var icons = Drawing.IconFont(21f);
        TextRenderer.DrawText(graphics, glyph, icons, area, ink, cap, centered);
    }

    private static RectangleF Circle(PointF center, float radius) =>
        new(center.X - radius, center.Y - radius, radius * 2, radius * 2);

    private static void FillCircle(Graphics graphics, PointF center, float radius, Color color)
    {
        using var brush = new SolidBrush(color);
        graphics.FillEllipse(brush, Circle(center, radius));
    }

    private static void StrokeCircle(Graphics graphics, PointF center, float radius, Color color, float width)
    {
        using var pen = new Pen(color, width);
        graphics.DrawEllipse(pen, Circle(center, radius));
    }
}
