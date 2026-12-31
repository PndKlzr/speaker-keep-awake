# Speaker Keep Awake

Utilitário leve para impedir que uma saída Bluetooth entre em repouso durante pausas curtas de áudio.

![Janela do Speaker Keep Awake: segurando a caixa acordada e tocando](docs/img/tela.png)

## Como usar

1. Extraia o ZIP para uma pasta permanente.
2. Abra `SpeakerKeepAwake.exe`.
3. Em **Qual caixa proteger**, deixe **Automático** para acompanhar a saída atual do Windows, ou escolha **Sempre: nome da caixa** para fixar uma.
4. Escolha por quanto tempo segurar depois que o som parar. As mudanças são salvas sozinhas.
5. Feche a janela (ou aperte Esc); o aplicativo continua na bandeja. Um clique no ícone abre a janela e outro a esconde. Minimizar a mantém na barra de tarefas, e abrir o `.exe` de novo a traz para a frente.

Se você clonou o repositório em vez de baixar um ZIP pronto, instale o SDK do .NET 10 e gere o executável no PowerShell:

```powershell
dotnet publish .\src\SpeakerKeepAwake\SpeakerKeepAwake.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o .\publish\win-x64
```

Depois, copie `publish\win-x64\SpeakerKeepAwake.exe` para uma pasta permanente e abra-o. Suas preferências ficam em `%LOCALAPPDATA%\SpeakerKeepAwake\settings.json`.

O padrão é 1 minuto. A opção **Iniciar com o Windows** registra o caminho atual do executável no seu perfil, sem exigir administrador. Se mover o programa, abra-o novamente para que o caminho seja corrigido.

O interruptor no topo liga e desliga a proteção imediatamente. A janela acompanha o tema claro ou escuro do Windows e mostra o que está acontecendo, incluindo quanto falta para o sinal desligar. A detecção ignora a sessão de processamento do FxSound para que o próprio sinal de manutenção não seja confundido com áudio real.

## A caixa ainda corta o começo?

Clique em **Ajustar o sinal** e em **Tocar teste**. O aplicativo toca um som, fica 12 segundos em silêncio (com o sinal ligado) e toca de novo. Depois responda se o segundo som saiu inteiro; se não, ele aumenta um nível e repete.

## Encerrar ou remover

Clique com o botão direito no ícone da bandeja e escolha **Sair**. Para impedir a inicialização automática, desligue **Iniciar com o Windows** antes de excluir a pasta.

O executável é portátil e não instala componentes do .NET. Como esta versão não possui assinatura digital, o Windows pode mostrar um aviso do SmartScreen na primeira abertura.

## Licença

[MIT](LICENSE).
