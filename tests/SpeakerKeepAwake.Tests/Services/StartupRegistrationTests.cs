using SpeakerKeepAwake.Services;

namespace SpeakerKeepAwake.Tests.Services;

public sealed class StartupRegistrationTests
{
    [Fact]
    public void EnablingWritesQuotedExecutablePath()
    {
        var registry = new FakeStartupRegistry();
        var registration = new StartupRegistration(@"C:\Apps With Spaces\SpeakerKeepAwake.exe", registry);

        registration.SetEnabled(true);

        Assert.Equal("\"C:\\Apps With Spaces\\SpeakerKeepAwake.exe\"", registry.Value);
        Assert.True(registration.IsEnabled);
    }

    [Fact]
    public void EnablingRepairsMovedExecutablePath()
    {
        var registry = new FakeStartupRegistry { Value = "\"C:\\Old\\SpeakerKeepAwake.exe\"" };
        var registration = new StartupRegistration(@"D:\Portable\SpeakerKeepAwake.exe", registry);

        registration.SetEnabled(true);

        Assert.Equal("\"D:\\Portable\\SpeakerKeepAwake.exe\"", registry.Value);
    }

    [Fact]
    public void DisablingDeletesRegistration()
    {
        var registry = new FakeStartupRegistry { Value = "anything" };
        var registration = new StartupRegistration(@"C:\SpeakerKeepAwake.exe", registry);

        registration.SetEnabled(false);

        Assert.Null(registry.Value);
        Assert.False(registration.IsEnabled);
    }

    [Fact]
    public void EnsureEnabledDoesNotRewriteMatchingRegistration()
    {
        const string command = "\"C:\\Apps\\SpeakerKeepAwake.exe\"";
        var registry = new FakeStartupRegistry { Value = command };
        var registration = new StartupRegistration(@"C:\Apps\SpeakerKeepAwake.exe", registry);

        registration.EnsureEnabled(true);

        Assert.Equal(0, registry.WriteCalls);
        Assert.Equal(command, registry.Value);
    }

    [Fact]
    public void EnsureDisabledDeletesStaleRegistration()
    {
        var registry = new FakeStartupRegistry { Value = "\"C:\\Old\\SpeakerKeepAwake.exe\"" };
        var registration = new StartupRegistration(@"C:\Apps\SpeakerKeepAwake.exe", registry);

        registration.EnsureEnabled(false);

        Assert.Null(registry.Value);
        Assert.Equal(1, registry.DeleteCalls);
    }

    private sealed class FakeStartupRegistry : IStartupRegistry
    {
        public string? Value { get; set; }
        public int WriteCalls { get; private set; }
        public int DeleteCalls { get; private set; }
        public string? Read() => Value;
        public void Write(string value)
        {
            WriteCalls++;
            Value = value;
        }

        public void Delete()
        {
            DeleteCalls++;
            Value = null;
        }
    }
}
