# Speaker Keep Awake — Especificação de design

## Objetivo

Criar um utilitário leve para Windows que impeça uma caixa Bluetooth selecionada de entrar em repouso durante pausas curtas de áudio. O aplicativo deve começar a sustentar a conexão assim que o áudio real parar e encerrar essa sustentação depois de um intervalo configurável sem áudio, inicialmente 1 minuto.

O comportamento padrão será atuar somente quando a caixa selecionada também for a saída de áudio padrão do Windows. O usuário poderá permitir que o utilitário funcione quando ela estiver sendo usada como saída secundária.

## Critérios de sucesso

- Pausas curtas de fala ou música não fazem a caixa entrar em repouso nem cortam a retomada do conteúdo.
- Depois do tempo configurado sem áudio real, o utilitário deixa a caixa repousar normalmente.
- O fone, as demais saídas, o volume e o dispositivo padrão não são alterados.
- Trocas do dispositivo padrão e desconexões ou reconexões Bluetooth são tratadas automaticamente.
- O aplicativo funciona na bandeja e pode iniciar com o Windows sem privilégios administrativos.
- Em espera, o uso de CPU permanece próximo de zero e o consumo de memória é compatível com um pequeno aplicativo .NET.

## Limites de escopo

O aplicativo não fará pareamento, conexão ou reconexão Bluetooth à força. Ele não modificará firmware, políticas de energia do aparelho nem configurações globais de áudio. Também não eliminará o atraso normal de despertar depois que a caixa tiver sido autorizada a repousar.

A primeira versão será exclusiva para Windows em computadores x64. O executável não será assinado digitalmente na primeira versão, portanto o Windows poderá apresentar um aviso do SmartScreen na primeira execução.

## Tecnologia e distribuição

O aplicativo será escrito em C# com .NET 10 LTS e WinForms. A integração de áudio usará as APIs Core Audio e WASAPI do Windows. A publicação será um aplicativo gráfico `win-x64`, autocontido e sem janela de console, para não exigir a instalação prévia do runtime .NET.

A primeira versão será portátil, sem instalador. A própria opção “Iniciar com o Windows” registrará ou removerá a execução no perfil do usuário.

## Componentes

### Interface da bandeja

Mantém o ícone e os comandos rápidos: abrir configurações, ativar ou desativar a proteção e sair. O ícone representa quatro estados: desativado, aguardando dispositivo, monitorando e mantendo a caixa acordada. Fechar a janela de configurações apenas a oculta; somente “Sair” encerra o processo.

### Configurações

A janela contém:

- dispositivo de saída selecionado;
- opção “Somente quando for a saída padrão”, ligada inicialmente;
- tempo sem áudio: 15 segundos, 30 segundos, 1 minuto, 2 minutos ou 5 minutos, com 1 minuto como padrão;
- opção “Iniciar com o Windows”, ligada inicialmente;
- interruptor geral “Ativar proteção”;
- comando “Testar agora”;
- intensidade do sinal em uma área “Avançado”.

As preferências serão salvas em `%LocalAppData%\SpeakerKeepAwake\settings.json`. A gravação será atômica para evitar um arquivo parcial. Valores ausentes ou inválidos serão substituídos por padrões seguros.

### Catálogo de dispositivos

Usa `IMMDeviceEnumerator` para listar saídas ativas, localizar a saída padrão e receber notificações de mudanças. O dispositivo será persistido por seu identificador estável, além do nome usado apenas para exibição.

Se o dispositivo selecionado desaparecer, o aplicativo entra em “aguardando dispositivo”. Quando ele reaparecer, o monitoramento recomeça sem tentar forçar uma conexão.

### Monitor de áudio real

Usa `IAudioSessionManager2` para observar as sessões da saída selecionada e `IAudioMeterInformation` para medir atividade. A sessão pertencente ao próprio aplicativo será excluída da medição, impedindo que o sinal de manutenção reinicie seu próprio temporizador.

Uma amostragem leve, inicialmente a cada 100 ms, considera áudio real quando qualquer outra sessão ultrapassa um limiar baixo durante a janela de observação. Sessões do sistema também contam. O monitor só trabalha quando o dispositivo está disponível e o modo escolhido permite atuação nele.

### Gerador de manutenção

Usa WASAPI em modo compartilhado para renderizar diretamente na saída selecionada. O sinal será pseudoaleatório, de amplitude muito baixa, no formato de mixagem informado pelo dispositivo. Silêncio digital puro não será usado porque alguns aparelhos o descartam e entram em repouso mesmo assim.

A intensidade começa no nível mínimo. A área avançada oferecerá poucos níveis crescentes para aparelhos que ignorem amplitudes muito baixas. Todos os níveis terão um limite rígido conservador; o aplicativo nunca mudará o volume do Windows. O teste poderá ser interrompido imediatamente.

## Máquina de estados

1. **Desativado:** nenhuma monitoração nem sinal é produzido.
2. **Aguardando:** o dispositivo não está disponível ou não é a saída padrão quando o modo padrão está ativo.
3. **Monitorando:** o dispositivo está elegível, mas ainda não ocorreu uma transição de áudio real para silêncio. Nenhum sinal é produzido.
4. **Áudio real:** existe atividade de outra sessão. O sinal de manutenção fica desligado e o instante da última atividade é atualizado.
5. **Mantendo acordado:** após uma transição de áudio real para silêncio, o sinal começa imediatamente. Ele continua enquanto o tempo desde a última atividade for menor que o limite configurado.
6. **Repouso permitido:** ao atingir o limite sem áudio real, o sinal para. Nova atividade real reinicia o ciclo.

Ao abrir o aplicativo ou reconectar o dispositivo, ele não acordará a caixa sem motivo. O ciclo de manutenção começa apenas depois que áudio real tiver sido detectado, exceto durante “Testar agora”.

## Fluxos especiais

### Saída padrão

No modo inicial, a proteção fica suspensa sempre que o dispositivo escolhido não for a saída padrão. Ao voltar a ser padrão, o monitoramento recomeça sem reproduzir sinal até detectar áudio real.

### Saída secundária

Com a restrição de saída padrão desligada, o utilitário observa sessões encaminhadas explicitamente para o dispositivo escolhido. A manutenção só começa depois de detectar áudio real nesse dispositivo.

### Teste de intensidade

“Testar agora” reproduz o sinal no nível escolhido por até 10 segundos, com botão de interrupção. O teste só é iniciado em um dispositivo disponível e mostra claramente qual saída receberá o sinal.

### Inicialização automática

A preferência será implementada no contexto do usuário, sem elevação administrativa. Na inicialização, o aplicativo valida o registro e o corrige caso o executável tenha sido movido. Se a alteração falhar, a interface informa o problema sem interromper o monitoramento de áudio.

## Erros e segurança

- Falhas temporárias de WASAPI encerram o sinal, liberam os recursos e tentam reabrir o dispositivo somente após uma mudança relevante ou uma espera com recuo.
- A remoção do dispositivo interrompe o sinal imediatamente.
- Nenhuma falha inicia reprodução em outra saída como alternativa.
- A amplitude é limitada tanto na validação das configurações quanto no gerador.
- Não haverá notificações durante o uso normal. Problemas persistentes aparecerão no estado do ícone e na janela de configurações.
- Recursos de áudio, temporizadores e assinaturas de eventos serão descartados ao sair.

## Estrutura proposta

- `App`: ciclo de vida, instância única e integração com a bandeja.
- `Settings`: modelo, validação, persistência e inicialização automática.
- `AudioDevices`: descoberta e notificações de dispositivos.
- `AudioActivityMonitor`: sessões e detecção de áudio real.
- `KeepAliveRenderer`: geração segura do sinal para uma saída específica.
- `KeepAliveController`: máquina de estados e temporização, sem dependência direta da interface.
- `SettingsForm`: apresentação e comandos do usuário.

As interfaces entre o controlador, o relógio, o monitor e o renderizador permitirão testar a lógica sem hardware Bluetooth.

## Verificação

### Testes automatizados

- transições da máquina de estados com relógio simulado;
- início imediato do sinal após áudio real cessar;
- parada exatamente no limite configurado;
- reinício do contador quando áudio real retorna;
- exclusão lógica da própria sessão;
- suspensão no modo “somente saída padrão”;
- desconexão e reconexão do dispositivo;
- validação e recuperação de configurações inválidas;
- limite rígido de amplitude.

### Testes manuais no aparelho

- fala com pausas curtas em vídeos;
- música pausada por menos e por mais de 1 minuto;
- retomada depois de o repouso ser permitido;
- cada nível do teste de intensidade, confirmando eficácia e ausência de som perceptível;
- troca da saída padrão entre caixa, alto-falantes e fone;
- uso como saída secundária;
- desligamento e reconexão Bluetooth;
- inicialização junto com o Windows;
- execução prolongada, observando CPU e memória.

## Aceitação da primeira versão

A versão será considerada aceita quando, no aparelho Bluetooth do usuário, o menor nível eficaz impedir o repouso durante pausas curtas, o sinal não for perceptível em uso normal, o repouso ocorrer depois do período escolhido e nenhum outro dispositivo ou volume do Windows for modificado.
