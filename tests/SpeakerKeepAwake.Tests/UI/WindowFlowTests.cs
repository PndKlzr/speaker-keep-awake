using System.Windows.Forms;
using SpeakerKeepAwake.Audio;
using SpeakerKeepAwake.Core;
using SpeakerKeepAwake.UI;

namespace SpeakerKeepAwake.Tests.UI;

public sealed class WindowFlowTests
{
    [Theory]
    [InlineData(false, false, false, false)] // escondida: abre
    [InlineData(true, true, false, false)]   // minimizada: restaura
    [InlineData(true, false, false, false)]  // atrás de outra: traz para a frente
    [InlineData(true, false, true, true)]    // à vista: esconde
    public void TrayClickHidesOnlyAWindowThatIsInView(bool visible, bool minimized, bool inView, bool hides) =>
        Assert.Equal(hides, TrayToggle.ShouldHide(visible, minimized, inView));

    [Fact]
    public void ClosingHidesAndMinimizingStaysOnTheTaskbar()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var catalog = new FakeCatalog();
                using var form = new SettingsForm(catalog, AppSettings.Default);
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new(-3000, -3000);

                form.Show();
                form.WindowState = FormWindowState.Minimized;
                Assert.True(form.Visible);

                form.WindowState = FormWindowState.Normal;
                form.Close();
                Assert.False(form.Visible);
                Assert.False(form.IsDisposed);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.Null(failure);
    }

    private sealed class FakeCatalog : IAudioDeviceCatalog
    {
        public IReadOnlyList<AudioDeviceInfo> GetActiveDevices() => [new("speaker", "Speaker")];
        public string? GetDefaultDeviceId() => "speaker";
        public bool IsDevicePresent(string? deviceId) => true;
        public void Dispose() { }
    }
}
