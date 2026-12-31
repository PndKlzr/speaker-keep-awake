using System.Runtime.ExceptionServices;
using System.Windows.Forms;
using SpeakerKeepAwake.Audio;
using SpeakerKeepAwake.Core;
using SpeakerKeepAwake.UI;

namespace SpeakerKeepAwake.Tests.UI;

public sealed class SettingsFormBehaviorTests
{
    [Fact]
    public void PickingADeviceSavesImmediatelyAndAutomaticGoesBack() => Sta(AppSettings.Default, (form, saved, _) =>
    {
        var target = Combo(form, "target");

        target.SelectedIndex = 1;
        Assert.False(saved[^1].OnlyWhenDefault);
        Assert.Equal("speaker", saved[^1].SelectedDeviceId);

        target.SelectedIndex = 0;
        Assert.True(saved[^1].OnlyWhenDefault);
    });

    [Fact]
    public void OpeningDoesNotSaveAnything() => Sta(AppSettings.Default, (_, saved, _) => Assert.Empty(saved));

    [Fact]
    public void DisconnectedFixedDeviceStaysSelected() => Sta(
        AppSettings.Default with { OnlyWhenDefault = false, SelectedDeviceId = "gone" },
        (form, saved, _) =>
        {
            Assert.Contains("desconectada", Combo(form, "target").SelectedItem!.ToString());
            Assert.Empty(saved);
        });

    [Fact]
    public void NotHearingTheChimesRaisesOneLevelAndTestsAgain() => Sta(AppSettings.Default, (form, saved, tests) =>
    {
        form.AnswerTest(heardBothChimes: false);

        Assert.Equal(SignalLevel.Low, saved[^1].SignalLevel);
        Assert.Equal(("speaker", SignalLevel.Low), Assert.Single(tests));
    });

    [Fact]
    public void AtTheHighestLevelItStopsRetrying() => Sta(
        AppSettings.Default with { SignalLevel = SignalLevel.High },
        (form, saved, tests) =>
        {
            form.AnswerTest(heardBothChimes: false);

            Assert.Empty(saved);
            Assert.Empty(tests);
        });

    [Fact]
    public void ADeviceFailureWhileStartingTheTestShowsAMessage() => Sta(AppSettings.Default, (form, _, tests) =>
    {
        FakeCatalog.Failing = true;
        try
        {
            form.AnswerTest(heardBothChimes: false);

            Assert.Empty(tests);
            Assert.Contains("Não foi possível", form.Controls.Find("testMessage", true).Single().Text);
        }
        finally
        {
            FakeCatalog.Failing = false;
        }
    });

    private static ChoiceControl Combo(Form form, string name) => (ChoiceControl)form.Controls.Find(name, true).Single();

    private static void Sta(
        AppSettings settings,
        Action<SettingsForm, List<AppSettings>, List<(string, SignalLevel)>> body)
    {
        ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var catalog = new FakeCatalog();
                using var form = new SettingsForm(catalog, settings);
                var saved = new List<AppSettings>();
                var tests = new List<(string, SignalLevel)>();
                form.SettingsChanged += saved.Add;
                form.TestRequested += (id, level) => tests.Add((id, level));
                body(form, saved, tests);
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        failure?.Throw();
    }

    private sealed class FakeCatalog : IAudioDeviceCatalog
    {
        public IReadOnlyList<AudioDeviceInfo> GetActiveDevices() => [new("speaker", "Speaker")];
        [ThreadStatic] public static bool Failing;
        public string? GetDefaultDeviceId() => Failing ? throw new InvalidOperationException("sumiu") : "speaker";
        public bool IsDevicePresent(string? deviceId) => deviceId == "speaker";
        public void Dispose() { }
    }
}
