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
        var samples = new float[rate * 15];

        provider.Read(samples.AsSpan());

        float Peak(double from, double to) =>
            samples.Skip((int)(from * rate)).Take((int)((to - from) * rate)).Max(Math.Abs);

        var second = ProtectionTestTimeline.SecondSoundAt.TotalSeconds;
        Assert.InRange(Peak(0, 0.7), 0.1f, 0.13f);
        Assert.InRange(Peak(1, second), 0.0009f, 0.0011f); // silêncio para o ouvido, sinal ligado
        Assert.InRange(Peak(second, second + 0.7), 0.1f, 0.13f);
    }
}
