namespace SpeakerKeepAwake.Core;

public enum ProtectionTestPhase
{
    FirstSound,
    Pause,
    SecondSound,
    Complete
}

public readonly record struct ProtectionTestState(ProtectionTestPhase Phase, int SecondsRemaining);

/// <summary>Som, pausa e som de novo: o mesmo que acontece quando um vídeo é pausado e retomado.</summary>
public sealed class ProtectionTestTimeline(DateTimeOffset startedAt)
{
    public static readonly TimeSpan FirstSoundDuration = TimeSpan.FromSeconds(4);
    public static readonly TimeSpan PauseDuration = TimeSpan.FromSeconds(12);
    public static readonly TimeSpan SecondSoundAt = FirstSoundDuration + PauseDuration;
    private static readonly TimeSpan End = SecondSoundAt + TimeSpan.FromSeconds(1.5);

    public ProtectionTestState GetState(DateTimeOffset now)
    {
        var elapsed = now - startedAt;
        if (elapsed >= End) return new ProtectionTestState(ProtectionTestPhase.Complete, 0);
        if (elapsed >= SecondSoundAt) return new ProtectionTestState(ProtectionTestPhase.SecondSound, 0);

        var phase = elapsed < FirstSoundDuration ? ProtectionTestPhase.FirstSound : ProtectionTestPhase.Pause;
        return new ProtectionTestState(phase, (int)Math.Ceiling((SecondSoundAt - elapsed).TotalSeconds));
    }
}
