using SpeakerKeepAwake.Audio;
using SpeakerKeepAwake.Core;

namespace SpeakerKeepAwake.Tests.Core;

public sealed class MonotonicClockTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.Parse("2026-12-09T12:00:00Z");

    [Fact]
    public void WallClockAdjustmentsDoNotChangeControllerTimeoutOrRetryBackoff()
    {
        var time = new FakeTimeProvider(Start);
        var clock = new MonotonicClock(time);
        var controller = new KeepAliveController(TimeSpan.FromSeconds(60));
        var retry = new AudioRetryBackoff(TimeSpan.FromSeconds(5));
        var start = clock.Now;

        controller.Update(start, eligible: true, devicePresent: true, realAudioActive: true);
        retry.RecordFailure(start);
        time.SetWallClock(Start.AddHours(6));
        var afterWallClockJump = clock.Now;

        controller.Update(afterWallClockJump, eligible: true, devicePresent: true, realAudioActive: false);

        Assert.Equal(KeepAliveStatus.KeepingAwake, controller.Status);
        Assert.Equal(TimeSpan.FromSeconds(60), controller.RemainingKeepAliveTime);
        Assert.False(retry.CanAttempt(afterWallClockJump));

        time.AdvanceMonotonic(TimeSpan.FromSeconds(30));
        var halfTimeout = clock.Now;
        controller.Update(halfTimeout, eligible: true, devicePresent: true, realAudioActive: false);
        Assert.Equal(TimeSpan.FromSeconds(30), controller.RemainingKeepAliveTime);
        Assert.True(retry.CanAttempt(halfTimeout));

        time.AdvanceMonotonic(TimeSpan.FromSeconds(30));
        var fullTimeout = clock.Now;
        controller.Update(fullTimeout, eligible: true, devicePresent: true, realAudioActive: false);

        Assert.Equal(KeepAliveStatus.Monitoring, controller.Status);
        Assert.True(retry.CanAttempt(fullTimeout));
    }

    private sealed class FakeTimeProvider(DateTimeOffset wallClock) : TimeProvider
    {
        private DateTimeOffset _wallClock = wallClock;
        private long _timestamp;

        public override DateTimeOffset GetUtcNow() => _wallClock;
        public override long GetTimestamp() => _timestamp;

        public void SetWallClock(DateTimeOffset now) => _wallClock = now;

        public void AdvanceMonotonic(TimeSpan elapsed)
        {
            _timestamp += (long)(elapsed.TotalSeconds * TimestampFrequency);
            _wallClock += elapsed;
        }
    }
}
