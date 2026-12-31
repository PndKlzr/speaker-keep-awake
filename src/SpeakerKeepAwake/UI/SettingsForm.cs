using System.Runtime.InteropServices;
using SpeakerKeepAwake.Audio;
using SpeakerKeepAwake.Core;

namespace SpeakerKeepAwake.UI;

public sealed class SettingsForm : Form
{
    private const int DwmUseImmersiveDarkMode = 20;
    private const int DwmCaptionColor = 35;
    private const int DwmTextColor = 36;

    // Medidas em 96 DPI; o WinForms escala tudo junto.
    private const int WindowWidth = 420;
    private const int WindowHeight = 640;
    private const int Margin24 = 24;
    private const int ContentWidth = WindowWidth - Margin24 * 2;
    private const int LowerTop = 326;

    private readonly IAudioDeviceCatalog _catalog;
    private readonly ThemePalette _theme;
    private readonly SpeakerDial _dial;
    private readonly Label _statusTitle = new() { Name = "statusTitle" };
    private readonly Label _statusDetail = new() { Name = "statusDetail" };
    private readonly PillButton _protection;
    private readonly Panel _settingsView = new();
    private readonly Card _calibrationView;
    private readonly DevicePicker _target;
    private readonly SegmentedControl _timeout;
    private readonly ToggleSwitch _startWithWindows = new() { Name = "startup", AccessibleName = "Iniciar com o Windows" };
    private readonly SegmentedControl _signalLevel;
    private readonly Label _testMessage = new() { Name = "testMessage" };
    private readonly PillButton _test;
    private readonly PillButton _heard;
    private readonly PillButton _notHeard;
    private readonly Label _savedHint = new();
    private readonly ToolTip _tooltip = new();

    private IReadOnlyList<AudioDeviceInfo> _devices = [];
    private AppSettings _settings;
    private bool _allowClose;
    private bool _applyingSettings;
    private bool _calibrationOpen;
    private bool _testing;
    private string? _effectiveDeviceId;

    public SettingsForm(IAudioDeviceCatalog catalog, AppSettings settings, ThemePalette? theme = null)
    {
        _theme = theme ?? ThemePalette.FromSystem();
        _catalog = catalog;
        _settings = settings;
        _dial = new SpeakerDial(_theme);
        _protection = new PillButton(_theme, PillStyle.Switch) { Name = "protection" };
        _calibrationView = new Card(_theme);
        _target = new DevicePicker(_theme) { Name = "target", AccessibleName = "Qual caixa proteger" };
        _timeout = new SegmentedControl(_theme) { Name = "timeout", AccessibleName = "Segurar depois que o som parar" };
        _signalLevel = new SegmentedControl(_theme) { Name = "level", AccessibleName = "Força do sinal" };
        _test = new PillButton(_theme, PillStyle.Primary);
        _heard = new PillButton(_theme, PillStyle.Primary) { Text = "Sim, inteiro" };
        _notHeard = new PillButton(_theme) { Text = "Não, aumentar" };

        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "Speaker Keep Awake";
        ClientSize = new Size(WindowWidth, WindowHeight);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScroll = true;
        BackColor = _theme.WindowBackground;
        ForeColor = _theme.PrimaryText;
        Font = Drawing.TextFont(9.75f);
        Icon = AppIcon.Create(32);

        BuildHero();
        BuildSettings();
        BuildCalibration();
        Place(this, _savedHint, Margin24, 606, ContentWidth, 22);
        _savedHint.Text = "As mudanças são salvas sozinhas.";
        _savedHint.TextAlign = ContentAlignment.MiddleCenter;
        _savedHint.Font = Drawing.TextFont(8.5f);
        _savedHint.ForeColor = _theme.SecondaryText;
        ResumeLayout(performLayout: false);

        _protection.Click += (_, _) =>
        {
            Commit(_settings with { Enabled = !_settings.Enabled });
            UpdateProtectionButton();
        };
        _startWithWindows.CheckedChanged += (_, _) => Commit(_settings with { StartWithWindows = _startWithWindows.Checked });
        _timeout.SelectedIndexChanged += (_, _) =>
        {
            if (_timeout.SelectedItem is Option<int> option) Commit(_settings with { IdleTimeoutSeconds = option.Value });
        };
        _signalLevel.SelectedIndexChanged += (_, _) =>
        {
            if (_signalLevel.SelectedItem is Option<SignalLevel> option) Commit(_settings with { SignalLevel = option.Value });
        };
        _target.SelectedIndexChanged += (_, _) =>
        {
            if (_target.SelectedItem is not Option<string?> option) return;
            Commit(option.Value is null
                ? _settings with { OnlyWhenDefault = true }
                : _settings with { OnlyWhenDefault = false, SelectedDeviceId = option.Value });
        };
        _target.DropDownOpening += (_, _) => ReloadDevices();
        _test.Click += (_, _) =>
        {
            if (_testing) StopTestRequested?.Invoke();
            else RequestTest();
        };
        _heard.Click += (_, _) => AnswerTest(true);
        _notHeard.Click += (_, _) => AnswerTest(false);

        Activated += (_, _) => ReloadDevices();
        FormClosing += HandleFormClosing;

        ApplySettings(settings);
        SetCalibrationOpen(false);
    }

    public event Action<AppSettings>? SettingsChanged;
    public event Action<string, SignalLevel>? TestRequested;
    public event Action? StopTestRequested;

    public void ApplySettings(AppSettings settings)
    {
        _applyingSettings = true;
        try
        {
            _settings = settings;
            _startWithWindows.Checked = settings.StartWithWindows;
            Select(_timeout, settings.IdleTimeoutSeconds);
            Select(_signalLevel, settings.SignalLevel);
            UpdateProtectionButton();
        }
        finally
        {
            _applyingSettings = false;
        }

        ReloadDevices();
    }

    public void UpdateEffectiveDevice(string? deviceId)
    {
        if (string.Equals(_effectiveDeviceId, deviceId, StringComparison.Ordinal)) return;

        _effectiveDeviceId = deviceId;
        if (deviceId is not null && _devices.All(device => device.Id != deviceId)) ReloadDevices();
    }

    public void UpdateStatus(KeepAliveStatus status, string? error, TimeSpan? remaining = null)
    {
        var presentation = StatusPresentation.Create(status, error, remaining);
        var name = _devices.FirstOrDefault(device => device.Id == _effectiveDeviceId)?.Name;
        var showName = name is not null && presentation.Tone != StatusTone.Error
            && status is not (KeepAliveStatus.Disabled or KeepAliveStatus.Waiting);

        if (presentation.Tone == StatusTone.Error) _dial.Show(DialState.Error);
        else if (status == KeepAliveStatus.KeepingAwake && remaining is { } left)
            _dial.Show(DialState.Holding,
                (float)(left.TotalSeconds / _settings.IdleTimeoutSeconds),
                Countdown((int)Math.Ceiling(left.TotalSeconds)));
        else _dial.Show(status switch
        {
            KeepAliveStatus.RealAudio or KeepAliveStatus.KeepingAwake => DialState.Playing,
            KeepAliveStatus.Disabled => DialState.Off,
            KeepAliveStatus.Waiting => DialState.Waiting,
            _ => DialState.Resting
        });

        // A contagem já está no mostrador; aqui vai o motivo dela.
        var detail = presentation.Tone != StatusTone.Error && status == KeepAliveStatus.KeepingAwake
            ? "O som parou, mas o sinal continua ligado"
            : presentation.Detail;
        ShowStatus(presentation.Title, showName ? $"{detail}\nSaída: {name}" : detail,
            presentation.Tone == StatusTone.Error ? _theme.Danger : _theme.PrimaryText);
    }

    public void ShowSaved() => _savedHint.Text = "✓ Salvo";

    public void SetTesting(bool testing, int secondsRemaining = 0)
    {
        var wasTesting = _testing;
        _testing = testing;
        _test.Text = testing
            ? secondsRemaining > 0 ? $"Cancelar teste ({secondsRemaining} s)" : "Cancelar teste"
            : "Tocar teste";
        _test.Style = testing ? PillStyle.Secondary : PillStyle.Primary;

        if (testing) ShowAnswers(false);
        else if (wasTesting) _testMessage.Text = "Teste interrompido.";
    }

    public void UpdateTestStatus(ProtectionTestState state)
    {
        _testMessage.Text = state.Phase switch
        {
            ProtectionTestPhase.FirstSound => "Primeiro som. Ele só serve para acordar a caixa.",
            ProtectionTestPhase.Pause => "Agora silêncio. O segundo som vem no fim da contagem.",
            _ => "Ouça agora: este é o segundo som."
        };
        if (state.Phase == ProtectionTestPhase.Pause)
            _dial.Show(DialState.Holding,
                (float)(state.SecondsRemaining / ProtectionTestTimeline.PauseDuration.TotalSeconds),
                Countdown(state.SecondsRemaining));
        else _dial.Show(DialState.Playing);
        ShowStatus("Testando o sinal", "Não toque mais nada até o fim do teste", _theme.PrimaryText);
    }

    /// <summary>Chamado quando o teste termina sozinho.</summary>
    public void AskTestResult()
    {
        _testMessage.Text = "O segundo som saiu inteiro, sem cortar o começo?";
        ShowAnswers(true);
    }

    public void AnswerTest(bool heardBothChimes)
    {
        ShowAnswers(false);
        if (heardBothChimes)
        {
            _testMessage.Text = "Pronto. O sinal ficou ajustado.";
        }
        else if (_settings.SignalLevel == SignalLevel.High)
        {
            _testMessage.Text = "O sinal já está no máximo. Confira o volume e a conexão da caixa.";
        }
        else
        {
            Select(_signalLevel, _settings.SignalLevel + 1);
            RequestTest();
        }
    }

    public void AllowClose() => _allowClose = true;

    private void Commit(AppSettings settings)
    {
        if (_applyingSettings || settings == _settings) return;
        _settings = settings;
        SettingsChanged?.Invoke(settings);
    }

    private void RequestTest()
    {
        string? deviceId;
        try
        {
            deviceId = _settings.OnlyWhenDefault ? _catalog.GetDefaultDeviceId() : _settings.SelectedDeviceId;
            if (deviceId is null || !_catalog.IsDevicePresent(deviceId))
            {
                _testMessage.Text = "Conecte a caixa antes de testar.";
                return;
            }
        }
        catch (Exception exception)
        {
            _testMessage.Text = $"Não foi possível acessar a caixa: {exception.Message}";
            return;
        }

        TestRequested?.Invoke(deviceId, _settings.SignalLevel);
    }

    private void ReloadDevices()
    {
        try
        {
            _devices = _catalog.GetActiveDevices();
        }
        catch (Exception exception)
        {
            UpdateStatus(KeepAliveStatus.Waiting, $"Não foi possível listar as saídas: {exception.Message}");
            return;
        }

        var options = new List<object> { new Option<string?>(null, "Automático: a saída atual do Windows") };
        options.AddRange(_devices.Select(device => new Option<string?>(device.Id, $"Sempre: {device.Name}")));
        var fixedId = _settings.OnlyWhenDefault ? null : _settings.SelectedDeviceId;
        if (fixedId is not null && _devices.All(device => device.Id != fixedId))
            options.Add(new Option<string?>(fixedId, "Sempre: caixa escolhida (desconectada)"));

        _applyingSettings = true;
        try
        {
            _target.SetItems(options);
            if (_settings.OnlyWhenDefault) _target.SelectedIndex = 0;
            else if (fixedId is not null) Select(_target, fixedId);
        }
        finally
        {
            _applyingSettings = false;
        }
    }

    private static void Select<T>(ChoiceControl control, T value) =>
        control.SelectedItem = control.Items.OfType<Option<T>>()
            .FirstOrDefault(option => EqualityComparer<T>.Default.Equals(option.Value, value));

    private static string Countdown(int seconds) => $"{seconds / 60}:{seconds % 60:00}";

    private void ShowStatus(string title, string detail, Color titleColor)
    {
        _statusTitle.ForeColor = titleColor;
        _statusTitle.Text = title;
        if (_statusDetail.Text == detail) return;
        _statusDetail.Text = detail;
        _tooltip.SetToolTip(_statusDetail, detail);
        _dial.AccessibleName = $"{title}. {detail}";
    }

    private void UpdateProtectionButton()
    {
        _protection.Text = _settings.Enabled ? "Proteção ligada" : "Proteção desligada";
        _protection.AccessibleName = _settings.Enabled ? "Desligar proteção" : "Ligar proteção";
        _protection.On = _settings.Enabled;
        _protection.Invalidate();
    }

    private void ShowAnswers(bool visible)
    {
        _heard.Visible = visible;
        _notHeard.Visible = visible;
        _test.Top = visible ? _heard.Bottom + _heard.Height / 4 : _heard.Top;
        if (visible)
        {
            _test.Text = "Tocar de novo";
            _test.Style = PillStyle.Secondary;
        }
    }

    private void SetCalibrationOpen(bool open)
    {
        if (!open && _testing) StopTestRequested?.Invoke();

        _calibrationOpen = open;
        _calibrationView.Visible = open;
        _settingsView.Visible = !open;
        if (!open) return;

        ShowAnswers(false);
        _test.Text = "Tocar teste";
        _test.Style = PillStyle.Primary;
        _testMessage.Text = "Toca um som, fica 12 segundos em silêncio e toca de novo.";
    }

    private void BuildHero()
    {
        Place(this, _dial, (WindowWidth - 272) / 2, 18, 272, 176);

        Place(this, _statusTitle, Margin24, 202, ContentWidth, 32);
        _statusTitle.Font = Drawing.DisplayFont(16f);
        _statusTitle.TextAlign = ContentAlignment.MiddleCenter;

        Place(this, _statusDetail, Margin24, 234, ContentWidth, 38);
        _statusDetail.ForeColor = _theme.SecondaryText;
        _statusDetail.TextAlign = ContentAlignment.TopCenter;
        _statusDetail.AutoEllipsis = true;

        Place(this, _protection, (WindowWidth - 196) / 2, 278, 196, 36);
    }

    private void BuildSettings()
    {
        Place(this, _settingsView, Margin24, LowerTop, ContentWidth, 276);

        var card = new Card(_theme) { Separators = [82, 164] };
        Place(_settingsView, card, 0, 0, ContentWidth, 210);

        Place(card, Caption("Caixa"), 16, 12, 200, 20);
        Place(card, _target, 16, 36, ContentWidth - 32, 36);

        Place(card, Caption("Segurar depois que o som parar"), 16, 94, ContentWidth - 32, 20);
        _timeout.SetItems(new object[]
        {
            new Option<int>(15, "15 s"), new Option<int>(30, "30 s"), new Option<int>(60, "1 min"),
            new Option<int>(120, "2 min"), new Option<int>(300, "5 min")
        });
        Place(card, _timeout, 16, 118, ContentWidth - 32, 34);

        Place(card, Caption("Iniciar com o Windows"), 16, 177, 240, 20);
        _startWithWindows.CheckedColor = _theme.Accent;
        _startWithWindows.UncheckedColor = _theme.ToggleOff;
        _startWithWindows.BackColor = _theme.CardBackground;
        Place(card, _startWithWindows, ContentWidth - 62, 175, 46, 24);

        var adjust = new PillButton(_theme, PillStyle.Row)
        {
            Name = "adjust",
            Text = "Ajustar o sinal",
            Detail = "Se o começo do som corta, teste aqui"
        };
        adjust.Click += (_, _) => SetCalibrationOpen(true);
        Place(_settingsView, adjust, 0, 218, ContentWidth, 58);
    }

    private void BuildCalibration()
    {
        Place(this, _calibrationView, Margin24, LowerTop, ContentWidth, 276);

        var heading = Caption("Ajuste do sinal");
        heading.Font = Drawing.DisplayFont(12f);
        Place(_calibrationView, heading, 16, 16, 220, 26);
        var back = new PillButton(_theme, PillStyle.Link) { Text = "Voltar" };
        back.Click += (_, _) => SetCalibrationOpen(false);
        Place(_calibrationView, back, ContentWidth - 90, 13, 78, 32);

        _testMessage.ForeColor = _theme.SecondaryText;
        Place(_calibrationView, _testMessage, 16, 50, ContentWidth - 32, 44);

        Place(_calibrationView, Caption("Força do sinal"), 16, 102, 200, 20);
        _signalLevel.SetItems(new object[]
        {
            new Option<SignalLevel>(SignalLevel.Minimum, "Muito suave"),
            new Option<SignalLevel>(SignalLevel.Low, "Suave"),
            new Option<SignalLevel>(SignalLevel.Medium, "Forte"),
            new Option<SignalLevel>(SignalLevel.High, "Muito forte")
        });
        Place(_calibrationView, _signalLevel, 16, 126, ContentWidth - 32, 34);

        var half = (ContentWidth - 42) / 2;
        Place(_calibrationView, _notHeard, 16, 178, half, 38);
        Place(_calibrationView, _heard, 26 + half, 178, half, 38);
        Place(_calibrationView, _test, 16, 178, ContentWidth - 32, 38);
    }

    private static Label Caption(string text) => new()
    {
        Text = text,
        Font = Drawing.StrongFont(9.75f),
        TextAlign = ContentAlignment.MiddleLeft,
        UseMnemonic = false
    };

    private static void Place(Control parent, Control child, int x, int y, int width, int height)
    {
        child.Margin = Padding.Empty;
        child.SetBounds(x, y, width, height);
        parent.Controls.Add(child);
    }

    /// <summary>
    /// Se a janela está mesmo à vista. Não dá para perguntar se ela tem o foco: o próprio clique
    /// no ícone da bandeja já o tirou dela.
    /// </summary>
    public bool IsInView()
    {
        if (!Visible || WindowState == FormWindowState.Minimized) return false;
        return new[] { 4, 2 }.All(part =>
        {
            var point = PointToScreen(new Point(ClientSize.Width / 2, ClientSize.Height / part));
            return GetAncestor(WindowFromPoint(point), RootWindow) == Handle;
        });
    }

    protected override bool ProcessCmdKey(ref Message message, Keys keyData)
    {
        if (keyData != Keys.Escape) return base.ProcessCmdKey(ref message, keyData);
        Hide();
        return true;
    }

    // Guardar a janela encerra o ajuste, para nenhum teste ficar tocando escondido.
    protected override void OnVisibleChanged(EventArgs eventArgs)
    {
        base.OnVisibleChanged(eventArgs);
        if (!Visible && _calibrationOpen) SetCalibrationOpen(false);
    }

    private void HandleFormClosing(object? sender, FormClosingEventArgs eventArgs)
    {
        if (!_allowClose && eventArgs.CloseReason == CloseReason.UserClosing)
        {
            eventArgs.Cancel = true;
            Hide();
        }
    }

    protected override void OnLoad(EventArgs eventArgs)
    {
        base.OnLoad(eventArgs);
        var available = Screen.FromControl(this).WorkingArea.Height - 60;
        if (ClientSize.Height > available) ClientSize = new Size(ClientSize.Width, available);
    }

    protected override void OnHandleCreated(EventArgs eventArgs)
    {
        base.OnHandleCreated(eventArgs);
        var dark = _theme.IsDark ? 1 : 0;
        DwmSetWindowAttribute(Handle, DwmUseImmersiveDarkMode, ref dark, sizeof(int));
        var caption = ColorTranslator.ToWin32(_theme.WindowBackground);
        var text = ColorTranslator.ToWin32(_theme.PrimaryText);
        DwmSetWindowAttribute(Handle, DwmCaptionColor, ref caption, sizeof(int));
        DwmSetWindowAttribute(Handle, DwmTextColor, ref text, sizeof(int));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _tooltip.Dispose();
        base.Dispose(disposing);
    }

    private sealed record Option<T>(T Value, string Label)
    {
        public override string ToString() => Label;
    }

    private const uint RootWindow = 2;

    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(Point point);

    [DllImport("user32.dll")]
    private static extern IntPtr GetAncestor(IntPtr window, uint flags);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int valueSize);
}
