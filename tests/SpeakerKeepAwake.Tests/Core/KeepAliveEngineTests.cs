using SpeakerKeepAwake.Audio;
using SpeakerKeepAwake.Core;

namespace SpeakerKeepAwake.Tests.Core;

public sealed class KeepAliveEngineTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.Parse("2026-09-30T12:00:00Z");

    [Fact]
    public void DefaultOnlyModeDoesNotInspectNonDefaultDevice()
    {
        var catalog = new FakeCatalog { DefaultId = "other" };
        var monitor = new FakeMonitor { Active = true };
        using var renderer = new FakeRenderer();
        using var engine = new KeepAliveEngine(catalog, monitor, renderer);
        engine.UpdateSettings(AppSettings.Default with { SelectedDeviceId = "speaker" });

        engine.Tick(Start);

        Assert.Equal(0, monitor.Calls);
        Assert.False(renderer.IsPlaying);
        Assert.Equal(KeepAliveStatus.Waiting, engine.Status);
    }

    [Fact]
    public void DefaultOnlyModeMovesProtectionToChangedDefaultEndpoint()
    {
        var catalog = new FakeCatalog { DefaultId = "speaker", OtherPresent = true };
        var monitor = new FakeMonitor { Active = true };
        using var renderer = new FakeRenderer();
        using var engine = new KeepAliveEngine(catalog, monitor, renderer);
        engine.UpdateSettings(AppSettings.Default with { OnlyWhenDefault = true, SelectedDeviceId = "speaker" });

        engine.Tick(Start);
        catalog.DefaultId = "other";
        engine.Tick(Start.AddMilliseconds(600));

        Assert.Equal("other", engine.EffectiveDeviceId);
        Assert.Equal("other", renderer.LastDeviceId);
        Assert.True(renderer.IsPlaying);
    }

    [Fact]
    public void ManualModeKeepsSelectedEndpointWhenDefaultChanges()
    {
        var catalog = new FakeCatalog { DefaultId = "other" };
        var monitor = new FakeMonitor { Active = true };
        using var renderer = new FakeRenderer();
        using var engine = new KeepAliveEngine(catalog, monitor, renderer);
        engine.UpdateSettings(AppSettings.Default with { OnlyWhenDefault = false, SelectedDeviceId = "speaker" });

        engine.Tick(Start);

        Assert.Equal(0, catalog.DefaultCalls);
        Assert.Equal("speaker", engine.EffectiveDeviceId);
        Assert.Equal("speaker", renderer.LastDeviceId);
        Assert.True(renderer.IsPlaying);
    }

    [Fact]
    public void DisabledProtectionDoesNotQueryAudioDevicesOrActivity()
    {
        var catalog = new FakeCatalog { DefaultId = "speaker" };
        var monitor = new FakeMonitor { Active = true };
        using var renderer = new FakeRenderer();
        using var engine = new KeepAliveEngine(catalog, monitor, renderer);
        engine.UpdateSettings(AppSettings.Default with { Enabled = false });

        engine.Tick(Start);

        Assert.Equal(0, catalog.DefaultCalls);
        Assert.Equal(0, catalog.PresenceCalls);
        Assert.Equal(0, monitor.Calls);
        Assert.Equal(KeepAliveStatus.Disabled, engine.Status);
        Assert.False(renderer.IsPlaying);
    }

    [Fact]
    public void ActiveMediaSessionStartsRendererImmediatelyAndKeepsItRunningThroughSilence()
    {
        var catalog = new FakeCatalog { DefaultId = "speaker" };
        var monitor = new FakeMonitor { Active = true };
        using var renderer = new FakeRenderer();
        using var engine = new KeepAliveEngine(catalog, monitor, renderer);
        engine.UpdateSettings(AppSettings.Default with { SelectedDeviceId = "speaker" });
        engine.Tick(Start);

        Assert.True(renderer.IsPlaying);
        Assert.Equal("speaker", renderer.LastDeviceId);

        monitor.Active = false;
        engine.Tick(Start.AddMilliseconds(100));

        Assert.True(renderer.IsPlaying);
        Assert.Equal(KeepAliveStatus.KeepingAwake, engine.Status);
    }

    [Fact]
    public void ProcessedCopyOfOwnSignalDoesNotKeepEngineInRealAudioForever()
    {
        var catalog = new FakeCatalog { DefaultId = "speaker" };
        using var renderer = new FakeRenderer();
        var realAudio = true;
        var monitor = new FakeMonitor
        {
            ActiveProvider = () =>
            {
                AudioSessionSample[] sessions = realAudio
                    ? [new(7, true, 0.8f)]
                    : [new(42, true, 0.8f), new(7, true, 0.8f, IsFxSoundProcessor: true)];
                return AudioActivityPolicy.AnyOtherSessionAudible(
                    sessions,
                    currentProcessId: 42,
                    threshold: 0.0005f);
            }
        };
        using var engine = new KeepAliveEngine(catalog, monitor, renderer);
        engine.UpdateSettings(AppSettings.Default with { SelectedDeviceId = "speaker" });

        engine.Tick(Start);
        realAudio = false;
        engine.Tick(Start.AddMilliseconds(100));
        engine.Tick(Start.AddMilliseconds(400));
        engine.Tick(Start.AddMilliseconds(700));

        Assert.Equal(KeepAliveStatus.KeepingAwake, engine.Status);
        Assert.True(renderer.IsPlaying);
    }

    [Fact]
    public void FailedRendererUsesRetryBackoff()
    {
        var catalog = new FakeCatalog { DefaultId = "speaker" };
        var monitor = new FakeMonitor { Active = true };
        using var renderer = new FakeRenderer { FailuresRemaining = 1 };
        using var engine = new KeepAliveEngine(catalog, monitor, renderer, TimeSpan.FromSeconds(5));
        engine.UpdateSettings(AppSettings.Default with { SelectedDeviceId = "speaker" });
        engine.Tick(Start);
        Assert.Equal("simulated", engine.LastError);

        engine.Tick(Start.AddSeconds(1));
        Assert.Equal("simulated", engine.LastError);
        engine.Tick(Start.AddSeconds(2));
        engine.Tick(Start.AddSeconds(6));

        Assert.Equal(2, renderer.StartCalls);
        Assert.True(renderer.IsPlaying);
        Assert.Null(engine.LastError);
    }

    [Fact]
    public void RepeatedMonitorFailureUsesRetryBackoff()
    {
        var catalog = new FakeCatalog { DefaultId = "speaker" };
        var monitor = new FakeMonitor { Exception = new InvalidOperationException("simulated") };
        using var renderer = new FakeRenderer();
        using var engine = new KeepAliveEngine(catalog, monitor, renderer, TimeSpan.FromSeconds(5));
        engine.UpdateSettings(AppSettings.Default with { SelectedDeviceId = "speaker" });

        engine.Tick(Start);
        engine.Tick(Start.AddSeconds(1));
        engine.Tick(Start.AddSeconds(5));

        Assert.Equal(2, monitor.Calls);
        Assert.False(renderer.IsPlaying);
        Assert.Equal("simulated", engine.LastError);
    }

    [Fact]
    public void SuccessfulMonitorPollClearsPreviousError()
    {
        var catalog = new FakeCatalog { DefaultId = "speaker" };
        var monitor = new FakeMonitor { Exception = new InvalidOperationException("simulated") };
        using var renderer = new FakeRenderer();
        using var engine = new KeepAliveEngine(catalog, monitor, renderer, TimeSpan.FromSeconds(5));
        engine.UpdateSettings(AppSettings.Default with { SelectedDeviceId = "speaker" });

        engine.Tick(Start);
        monitor.Exception = null;
        engine.Tick(Start.AddSeconds(6));

        Assert.Null(engine.LastError);
        Assert.Equal(KeepAliveStatus.Monitoring, engine.Status);
    }

    [Fact]
    public void MonitorFailureBackoffSkipsRepeatedDeviceQueries()
    {
        var catalog = new FakeCatalog { DefaultId = "speaker" };
        var monitor = new FakeMonitor { Exception = new InvalidOperationException("simulated") };
        using var renderer = new FakeRenderer();
        using var engine = new KeepAliveEngine(catalog, monitor, renderer, TimeSpan.FromSeconds(5));
        engine.UpdateSettings(AppSettings.Default with { SelectedDeviceId = "speaker" });

        engine.Tick(Start);
        engine.Tick(Start.AddSeconds(1));

        Assert.Equal(1, catalog.PresenceCalls);
        Assert.Equal(1, monitor.Calls);
    }

    private sealed class FakeCatalog : IAudioDeviceCatalog
    {
        public string? DefaultId { get; set; }
        public bool OtherPresent { get; init; }
        public int DefaultCalls { get; private set; }
        public int PresenceCalls { get; private set; }
        public IReadOnlyList<AudioDeviceInfo> GetActiveDevices() => [new("speaker", "Speaker")];
        public string? GetDefaultDeviceId()
        {
            DefaultCalls++;
            return DefaultId;
        }

        public bool IsDevicePresent(string? deviceId)
        {
            PresenceCalls++;
            return deviceId == "speaker" || (deviceId == "other" && OtherPresent);
        }
        public void Dispose() { }
    }

    private sealed class FakeMonitor : IAudioActivityMonitor
    {
        public bool Active { get; set; }
        public Func<bool>? ActiveProvider { get; init; }
        public Exception? Exception { get; set; }
        public int Calls { get; private set; }
        public bool IsRealAudioActive(string deviceId)
        {
            Calls++;
            if (Exception is not null) throw Exception;
            return ActiveProvider?.Invoke() ?? Active;
        }
    }

    private sealed class FakeRenderer : IKeepAliveRenderer
    {
        public bool IsPlaying { get; private set; }
        public int FailuresRemaining { get; set; }
        public int StartCalls { get; private set; }
        public string? LastDeviceId { get; private set; }

        public void Start(string deviceId, SignalLevel level)
        {
            StartCalls++;
            LastDeviceId = deviceId;
            if (FailuresRemaining-- > 0) throw new InvalidOperationException("simulated");
            IsPlaying = true;
        }

        public void Stop() => IsPlaying = false;
        public void Dispose() { }
    }
}
