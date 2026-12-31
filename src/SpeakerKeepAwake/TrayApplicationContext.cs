using System.Drawing;
using System.Runtime.InteropServices;
using SpeakerKeepAwake.Audio;
using SpeakerKeepAwake.Core;
using SpeakerKeepAwake.Services;
using SpeakerKeepAwake.UI;

namespace SpeakerKeepAwake;

public sealed class TrayApplicationContext : ApplicationContext
{
    private readonly SettingsStore _settingsStore = new(SettingsStore.DefaultPath);
    private readonly AudioDeviceCatalog _catalog = new();
    private readonly KeepAliveEngine _engine;
    private readonly StartupRegistration _startup;
    private readonly MonotonicClock _clock = new();
    // No tamanho que a bandeja usa nesta tela, para não esticar um desenho de 16 px.
    private readonly Icon _appIcon = AppIcon.Create(Math.Max(16, SystemInformation.SmallIconSize.Width));
    private readonly NotifyIcon _trayIcon;
    private readonly TrayContextMenu _trayMenu;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 200 };
    private SettingsForm _form;
    private AppSettings _settings;
    private KeepAliveRenderer? _testRenderer;
    private ProtectionTestTimeline? _testTimeline;
    private string? _startupError;
    private string? _testError;
    private DateTimeOffset _nextOutputUiSync;
    private readonly SynchronizationContext _ui;
    private long _lastTrayClick;

    public TrayApplicationContext()
    {
        _settings = _settingsStore.Load();
        _engine = new KeepAliveEngine(_catalog, new AudioActivityMonitor(), new KeepAliveRenderer());
        _engine.UpdateSettings(_settings);
        _startup = new StartupRegistration(Application.ExecutablePath, new WindowsStartupRegistry());
        _form = CreateForm();
        _ui = SynchronizationContext.Current!;
        TryUpdateStartup(_settings.StartWithWindows);

        _trayMenu = new TrayContextMenu(ThemePalette.FromSystem(), _settings.Enabled);
        _trayMenu.OpenItem.Click += (_, _) => ShowSettings();
        _trayMenu.ProtectionItem.Click += (_, _) => ToggleEnabled(!_settings.Enabled);
        _trayMenu.ExitItem.Click += (_, _) => Exit();

        _trayIcon = new NotifyIcon
        {
            Visible = true,
            Icon = _appIcon,
            Text = "Speaker Keep Awake — iniciando",
            ContextMenuStrip = _trayMenu
        };
        _trayIcon.MouseClick += (_, args) =>
        {
            if (args.Button == MouseButtons.Left) ToggleSettings();
        };

        _timer.Tick += (_, _) => Tick();
        _timer.Start();

        var settingsExist = _settingsStore.Exists;
        if (FirstRunPolicy.ShouldShowSettings(settingsExist, _settings)) ShowSettings();
        if (!settingsExist)
        {
            // Grava os padrões para a janela não reabrir no próximo início.
            try { _settingsStore.Save(_settings); }
            catch (Exception exception) { _startupError = $"inicialização automática: {exception.Message}"; }
        }
    }

    private SettingsForm CreateForm()
    {
        var form = new SettingsForm(_catalog, _settings);
        form.SettingsChanged += SaveSettings;
        form.TestRequested += StartTest;
        form.StopTestRequested += StopTest;
        return form;
    }

    private void Tick()
    {
        var now = _clock.Now;
        if (_testTimeline is not null)
        {
            var state = _testTimeline.GetState(now);
            if (state.Phase == ProtectionTestPhase.Complete)
            {
                StopTest();
                _form.AskTestResult();
            }
            else
            {
                if (_testRenderer is { IsPlaying: false })
                {
                    StopTest();
                    _testError = "teste de áudio: a reprodução foi interrompida";
                    return;
                }

                _form.SetTesting(true, state.SecondsRemaining);
                _form.UpdateTestStatus(state);
                return;
            }
        }

        _engine.Tick(now);
        if (_form.Visible && now >= _nextOutputUiSync)
        {
            _form.UpdateEffectiveDevice(_engine.EffectiveDeviceId);
            _nextOutputUiSync = now.AddSeconds(1);
        }
        var error = _testError ?? _engine.LastError ?? _startupError;
        _form.UpdateStatus(_engine.Status, error, _engine.RemainingKeepAliveTime);
        UpdateTray(_engine.Status, error);
    }

    private void SaveSettings(AppSettings settings)
    {
        StopTest();
        _testError = null;
        try
        {
            _settingsStore.Save(settings);
            TryUpdateStartup(settings.StartWithWindows);
            _settings = settings;
            _engine.UpdateSettings(settings);
            _trayMenu.SetProtectionEnabled(settings.Enabled);
            _form.UpdateStatus(_engine.Status, _engine.LastError ?? _startupError);
            _form.ShowSaved();
        }
        catch (Exception exception)
        {
            MessageBox.Show(_form, $"Não foi possível salvar as configurações:\n{exception.Message}", "Speaker Keep Awake", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ToggleEnabled(bool enabled)
    {
        if (_settings.Enabled == enabled) return;
        SaveSettings(_settings with { Enabled = enabled });
        _form.ApplySettings(_settings);
    }

    private void StartTest(string deviceId, SignalLevel level)
    {
        StopTest();
        _testError = null;
        try
        {
            _engine.Pause();
            _testRenderer = new KeepAliveRenderer();
            _testRenderer.StartTest(deviceId, level);
            var now = _clock.Now;
            _testTimeline = new ProtectionTestTimeline(now);
            _form.SetTesting(true, (int)ProtectionTestTimeline.SecondSoundAt.TotalSeconds);
            _form.UpdateTestStatus(_testTimeline.GetState(now));
        }
        catch (Exception exception)
        {
            StopTest();
            MessageBox.Show(_form, $"Não foi possível iniciar o teste:\n{exception.Message}", "Speaker Keep Awake", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void StopTest()
    {
        _testRenderer?.Dispose();
        _testRenderer = null;
        _testTimeline = null;
        _form.SetTesting(false);
    }

    private void TryUpdateStartup(bool enabled)
    {
        try
        {
            _startup.EnsureEnabled(enabled);
            _startupError = null;
        }
        catch (Exception exception)
        {
            _startupError = $"inicialização automática: {exception.Message}";
        }
    }

    public void RequestShowSettings() => _ui.Post(_ => ShowSettings(), null);

    private void ToggleSettings()
    {
        // Quem dá clique duplo por hábito não deve abrir e fechar a janela em seguida.
        var now = Environment.TickCount64;
        if (now - _lastTrayClick < SystemInformation.DoubleClickTime) return;
        _lastTrayClick = now;

        if (!_form.IsDisposed && TrayToggle.ShouldHide(
                _form.Visible, _form.WindowState == FormWindowState.Minimized, _form.IsInView()))
        {
            _form.Hide();
            return;
        }

        ShowSettings();
    }

    private void ShowSettings()
    {
        if (_form.IsDisposed) _form = CreateForm();
        _form.UpdateEffectiveDevice(_engine.EffectiveDeviceId);
        _form.WindowState = FormWindowState.Normal;
        _form.Show();
        _form.Activate();
        _form.BringToFront();
        SetForegroundWindow(_form.Handle);
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr window);

    private void UpdateTray(KeepAliveStatus status, string? error)
    {
        var presentation = StatusPresentation.Create(status, error, remaining: null);
        _trayIcon.Text = $"Speaker Keep Awake — {presentation.Title}";
    }

    private void Exit()
    {
        _timer.Stop();
        StopTest();
        _engine.Dispose();
        _form.AllowClose();
        _form.Close();
        _form.Dispose();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _trayMenu.Dispose();
        _appIcon.Dispose();
        ExitThread();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}
