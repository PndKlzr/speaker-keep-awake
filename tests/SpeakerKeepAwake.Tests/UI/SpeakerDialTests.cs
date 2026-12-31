using System.Windows.Forms;
using SpeakerKeepAwake.UI;

namespace SpeakerKeepAwake.Tests.UI;

public sealed class SpeakerDialTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnimatesOnlyWhilePlayingAndVisible(bool animationsAllowed)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var form = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new(-3000, -3000) };
                var dial = new SpeakerDial(ThemePalette.Create(isDark: true), () => animationsAllowed);
                form.Controls.Add(dial);

                dial.Show(DialState.Playing);
                Assert.False(dial.IsAnimating); // janela ainda escondida

                form.Show();
                Assert.Equal(animationsAllowed, dial.IsAnimating);

                dial.Show(DialState.Resting);
                Assert.False(dial.IsAnimating);

                dial.Show(DialState.Playing);
                form.Hide();
                Assert.False(dial.IsAnimating);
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
}
