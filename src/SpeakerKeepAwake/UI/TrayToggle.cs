namespace SpeakerKeepAwake.UI;

/// <summary>Um clique no ícone abre a janela; outro, com ela à vista, a esconde.</summary>
public static class TrayToggle
{
    public static bool ShouldHide(bool visible, bool minimized, bool inView) =>
        visible && !minimized && inView;
}
