using SpeakerKeepAwake.UI;

namespace SpeakerKeepAwake.Tests.UI;

public sealed class AppIconTests
{
    [Fact]
    public void CreatesCrispIconsForTrayAndWindow()
    {
        using var trayIcon = AppIcon.Create(16);
        using var windowIcon = AppIcon.Create(32);

        Assert.Equal(16, trayIcon.Width);
        Assert.Equal(16, trayIcon.Height);
        Assert.Equal(32, windowIcon.Width);
        Assert.Equal(32, windowIcon.Height);

        using var trayBitmap = trayIcon.ToBitmap();
        using var windowBitmap = windowIcon.ToBitmap();
        Assert.Equal(0, trayBitmap.GetPixel(0, 0).A);
        Assert.Equal(0, windowBitmap.GetPixel(0, 0).A);
        Assert.True(windowBitmap.GetPixel(16, 16).A > 0);
    }

    [Theory]
    [InlineData(16)]
    [InlineData(32)]
    [InlineData(64)]
    public void TheDrawingKeepsAMarginInsideTheTile(int size)
    {
        using var icon = AppIcon.Create(size);
        using var bitmap = icon.ToBitmap();

        // O desenho é escuro e o fundo é âmbar: nada escuro perto das bordas.
        var margin = size / 8;
        for (var x = 0; x < size; x++)
        for (var y = 0; y < size; y++)
        {
            if (x >= margin && x < size - margin && y >= margin && y < size - margin) continue;
            var pixel = bitmap.GetPixel(x, y);
            Assert.False(pixel.A > 200 && pixel.R < 90, $"desenho na borda em {x},{y}");
        }
    }
}
