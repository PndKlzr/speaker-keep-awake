using SpeakerKeepAwake.Core;

namespace SpeakerKeepAwake.Tests.Core;

public sealed class FirstRunPolicyTests
{
    [Theory]
    [InlineData(false, true, null, true)]     // primeira execução
    [InlineData(true, true, null, false)]     // modo saída padrão não precisa de dispositivo
    [InlineData(true, false, null, true)]     // modo fixo sem dispositivo
    [InlineData(true, false, "speaker", false)]
    public void ShowsSettingsOnlyWhenTheUserHasSomethingToDo(
        bool settingsExist, bool onlyWhenDefault, string? deviceId, bool expected)
    {
        var settings = AppSettings.Default with { OnlyWhenDefault = onlyWhenDefault, SelectedDeviceId = deviceId };

        Assert.Equal(expected, FirstRunPolicy.ShouldShowSettings(settingsExist, settings));
    }
}
