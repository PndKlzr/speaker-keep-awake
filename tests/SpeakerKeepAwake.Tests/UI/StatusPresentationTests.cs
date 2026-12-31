using SpeakerKeepAwake.Core;
using SpeakerKeepAwake.UI;

namespace SpeakerKeepAwake.Tests.UI;

public sealed class StatusPresentationTests
{
    [Theory]
    [InlineData(KeepAliveStatus.Disabled, "Proteção desligada", StatusTone.Neutral)]
    [InlineData(KeepAliveStatus.Waiting, "Aguardando a saída de áudio", StatusTone.Waiting)]
    [InlineData(KeepAliveStatus.RealAudio, "Tocando agora", StatusTone.Active)]
    [InlineData(KeepAliveStatus.Monitoring, "Esperando o som", StatusTone.Neutral)]
    public void NonCountdownStatesHaveSpecificPresentation(
        KeepAliveStatus status,
        string expectedTitle,
        StatusTone expectedTone)
    {
        var presentation = StatusPresentation.Create(status, error: null, remaining: null);

        Assert.Equal(expectedTitle, presentation.Title);
        Assert.Equal(expectedTone, presentation.Tone);
    }

    [Fact]
    public void KeepingAwakeShowsRoundedUpCountdown()
    {
        var presentation = StatusPresentation.Create(
            KeepAliveStatus.KeepingAwake,
            error: null,
            remaining: TimeSpan.FromSeconds(42.1));

        Assert.Equal("Mantendo a caixa acordada", presentation.Title);
        Assert.Equal("O sinal será desligado em 43 s", presentation.Detail);
        Assert.Equal(StatusTone.Active, presentation.Tone);
    }

    [Fact]
    public void ErrorTakesPriorityOverRegularStatus()
    {
        var presentation = StatusPresentation.Create(
            KeepAliveStatus.RealAudio,
            error: "dispositivo indisponível",
            remaining: null);

        Assert.Equal("Não foi possível acessar a saída", presentation.Title);
        Assert.Equal("dispositivo indisponível", presentation.Detail);
        Assert.Equal(StatusTone.Error, presentation.Tone);
    }

    [Fact]
    public void StartupRegistrationErrorHasSpecificTitle()
    {
        var presentation = StatusPresentation.Create(
            KeepAliveStatus.Monitoring,
            error: "inicialização automática: acesso negado",
            remaining: null);

        Assert.Equal("Falha ao configurar a inicialização", presentation.Title);
        Assert.Equal("inicialização automática: acesso negado", presentation.Detail);
        Assert.Equal(StatusTone.Error, presentation.Tone);
    }
}
