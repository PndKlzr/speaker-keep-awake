namespace SpeakerKeepAwake.Core;

public sealed class MonotonicClock
{
    private readonly TimeProvider _timeProvider;
    private readonly DateTimeOffset _originUtc;
    private readonly long _originTimestamp;

    public MonotonicClock(TimeProvider? timeProvider = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
        _originUtc = _timeProvider.GetUtcNow();
        _originTimestamp = _timeProvider.GetTimestamp();
    }

    public DateTimeOffset Now => _originUtc + _timeProvider.GetElapsedTime(_originTimestamp);
}
