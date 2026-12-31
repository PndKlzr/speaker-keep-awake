using SpeakerKeepAwake.Core;

namespace SpeakerKeepAwake.Tests.Core;

public sealed class ProtectionTestTimelineTests
{
    private static readonly DateTimeOffset StartedAt = new(2026, 9, 30, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(0, ProtectionTestPhase.FirstSound, 16)]
    [InlineData(3, ProtectionTestPhase.FirstSound, 13)]
    [InlineData(5, ProtectionTestPhase.Pause, 11)]
    [InlineData(16, ProtectionTestPhase.SecondSound, 0)]
    [InlineData(18, ProtectionTestPhase.Complete, 0)]
    public void GoesFromSoundToPauseToSound(int seconds, ProtectionTestPhase phase, int remaining)
    {
        var state = new ProtectionTestTimeline(StartedAt).GetState(StartedAt.AddSeconds(seconds));

        Assert.Equal(phase, state.Phase);
        Assert.Equal(remaining, state.SecondsRemaining);
    }
}
