using SpeakerKeepAwake.Audio;
using SpeakerKeepAwake.Core;

namespace SpeakerKeepAwake.Tests.Audio;

public sealed class ProtectionTestSampleProviderTests
{
    [Fact]
    public void PlaysASoundThenOnlyTheSignalThenTheSoundAgain()
    {
        const int rate = 48_000;
        var provider = new ProtectionTestSampleProvider(rate, channels: 1, amplitude: 0.001f);
        var samples = new float[rate * 18];

        provider.Read(samples.AsSpan());

        float Peak(double from, double to) =>
            samples.Skip((int)(from * rate)).Take((int)((to - from) * rate)).Max(Math.Abs);

        var second = ProtectionTestTimeline.SecondSoundAt.TotalSeconds;
        // O primeiro som dura o bastante para uma caixa dormindo acordar.
        for (var start = 0; start < 4; start++) Assert.InRange(Peak(start, start + 0.7), 0.1f, 0.13f);
        Assert.InRange(Peak(4, second), 0.0009f, 0.0011f); // silêncio para o ouvido, sinal ligado
        Assert.InRange(Peak(second, second + 0.7), 0.1f, 0.13f);
    }
}
