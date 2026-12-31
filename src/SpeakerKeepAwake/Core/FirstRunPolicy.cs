namespace SpeakerKeepAwake.Core;

public static class FirstRunPolicy
{
    public static bool ShouldShowSettings(bool settingsExist, AppSettings settings) =>
        !settingsExist ||
        (!settings.OnlyWhenDefault && string.IsNullOrWhiteSpace(settings.SelectedDeviceId));
}
