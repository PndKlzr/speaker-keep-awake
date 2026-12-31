using SpeakerKeepAwake.Services;

namespace SpeakerKeepAwake;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var instance = SingleInstance.Acquire(@"Local\SpeakerKeepAwake-8E5352C7");
        if (instance is null) return;

        ApplicationConfiguration.Initialize();
        Application.SetColorMode(SystemColorMode.System);
        using var context = new TrayApplicationContext();
        instance.OnActivationRequested(context.RequestShowSettings);
        Application.Run(context);
    }
}
