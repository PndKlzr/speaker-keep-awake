using NAudio.Wave;
using SpeakerKeepAwake.Core;

namespace SpeakerKeepAwake.Audio;

/// <summary>
/// O teste inteiro num fluxo só: o sinal fica ligado e os dois sons são somados a ele,
/// como um vídeo tocando por cima. Reabrir o áudio para o segundo som poderia cortá-lo sozinho.
/// </summary>
public sealed class ProtectionTestSampleProvider : ISampleProvider
{
    private readonly KeepAliveSampleProvider _signal;
    private readonly int _channels;
    private readonly int _sampleRate;
    private long _position;

    public ProtectionTestSampleProvider(int sampleRate, int channels, float amplitude)
    {
        _signal = new KeepAliveSampleProvider(sampleRate, channels, amplitude);
        _sampleRate = sampleRate;
        _channels = channels;
    }

    public WaveFormat WaveFormat => _signal.WaveFormat;

    public int Read(float[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    public int Read(Span<float> buffer)
    {
        var read = _signal.Read(buffer);
        var second = ProtectionTestTimeline.SecondSoundAt.TotalSeconds;
        for (var index = 0; index < read; index++, _position++)
        {
            var seconds = _position / _channels / (double)_sampleRate;
            buffer[index] += ConfirmationChimeSampleProvider.SampleAt(seconds >= second ? seconds - second : seconds);
        }

        return read;
    }
}
