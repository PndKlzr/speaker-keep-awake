using SpeakerKeepAwake.Services;

namespace SpeakerKeepAwake.Tests.Services;

public sealed class SingleInstanceTests
{
    [Fact]
    public void SecondLaunchAsksTheFirstToShowItsWindow()
    {
        var name = $@"Local\SpeakerKeepAwake-test-{Guid.NewGuid():N}";
        using var shown = new ManualResetEventSlim();
        using var first = SingleInstance.Acquire(name);
        first!.OnActivationRequested(shown.Set);

        SingleInstance? second = null;
        var thread = new Thread(() => second = SingleInstance.Acquire(name));
        thread.Start();
        thread.Join();

        Assert.Null(second);
        Assert.True(shown.Wait(TimeSpan.FromSeconds(5)));
    }
}
