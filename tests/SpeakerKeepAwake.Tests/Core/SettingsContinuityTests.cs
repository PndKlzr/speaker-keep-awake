using SpeakerKeepAwake.Audio;
using SpeakerKeepAwake.Core;

namespace SpeakerKeepAwake.Tests.Core;

public sealed class SettingsContinuityTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.Parse("2026-09-30T12:00:00Z");

    [Fact]
    public void ChangingASettingKeepsTheRunningCountdown()
    {
        var audio = new Fakes();
        using var engine = new KeepAliveEngine(audio, audio, audio);
        engine.UpdateSettings(AppSettings.Default);
        engine.Tick(Start);
        audio.Active = false;
        engine.Tick(Start.AddSeconds(10));

        engine.UpdateSettings(AppSettings.Default with { SignalLevel = SignalLevel.High, IdleTimeoutSeconds = 120 });
        engine.Tick(Start.AddSeconds(11));

        Assert.Equal(KeepAliveStatus.KeepingAwake, engine.Status);
        Assert.Equal(TimeSpan.FromSeconds(109), engine.RemainingKeepAliveTime);
        Assert.True(audio.IsPlaying);
        Assert.Equal(SignalLevel.High, audio.Level);
    }

    private sealed class Fakes : IAudioDeviceCatalog, IAudioActivityMonitor, IKeepAliveRenderer
    {
        public bool Active { get; set; } = true;
        public bool IsPlaying { get; private set; }
        public SignalLevel Level { get; private set; }
        public IReadOnlyList<AudioDeviceInfo> GetActiveDevices() => [];
        public string? GetDefaultDeviceId() => "speaker";
        public bool IsDevicePresent(string? deviceId) => true;
        public bool IsRealAudioActive(string deviceId) => Active;
        public void Start(string deviceId, SignalLevel level) { IsPlaying = true; Level = level; }
        public void Stop() => IsPlaying = false;
        public void Dispose() { }
    }
}
