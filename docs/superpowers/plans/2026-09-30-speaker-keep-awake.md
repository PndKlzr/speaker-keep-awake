# Speaker Keep Awake Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Entregar um aplicativo portátil de bandeja que mantenha a saída Bluetooth selecionada acordada durante pausas curtas e permita repouso após o tempo configurado.

**Architecture:** Um controlador testável implementa a máquina de estados, recebendo atividade de áudio, relógio e elegibilidade do dispositivo por interfaces. Adaptadores Windows baseados em NAudio/Core Audio observam sessões e reproduzem o sinal; WinForms expõe configurações e bandeja.

**Tech Stack:** C# 14, .NET 10 LTS, WinForms, NAudio 3.1.0, xUnit.

**Spec:** `docs/superpowers/specs/2026-09-30-speaker-keep-awake-design.md`

## Global Constraints

- Windows x64; publicação gráfica autocontida, portátil e sem console.
- Não alterar volume, saída padrão, pareamento ou conexão Bluetooth.
- Atuar somente na saída selecionada e, por padrão, apenas quando ela for a saída padrão.
- Sinal limitado a níveis conservadores e própria sessão excluída da atividade real.
- Configurações locais e inicialização automática sem privilégios administrativos.

## Review Focus

- Dispositivo some durante reprodução: parar imediatamente e não redirecionar áudio.
- Aplicativo inicia sem dispositivo: não produzir sinal até detectar áudio real após a disponibilidade.
- Própria sessão aparece no medidor: não reiniciar o temporizador.
- Configuração corrompida: recuperar padrões seguros sem encerrar.
- Falha repetida de WASAPI: liberar recursos e aplicar recuo sem consumir CPU.

---

### Task 1: Domínio, configurações e máquina de estados

**Files:**
- Create: `work/SpeakerKeepAwake/SpeakerKeepAwake.sln`
- Create: `work/SpeakerKeepAwake/src/SpeakerKeepAwake/Core/KeepAliveController.cs`
- Create: `work/SpeakerKeepAwake/src/SpeakerKeepAwake/Core/AppSettings.cs`
- Create: `work/SpeakerKeepAwake/src/SpeakerKeepAwake/Services/SettingsStore.cs`
- Test: `work/SpeakerKeepAwake/tests/SpeakerKeepAwake.Tests/Core/KeepAliveControllerTests.cs`
- Test: `work/SpeakerKeepAwake/tests/SpeakerKeepAwake.Tests/Services/SettingsStoreTests.cs`

**Interfaces:**
- Produces: `KeepAliveController.Update(DateTimeOffset now, bool eligible, bool devicePresent, bool realAudioActive) -> KeepAliveAction`; `AppSettings.Validate() -> AppSettings`; `ISettingsStore.Load()/Save(AppSettings)`.

- [ ] **Step 1:** Inicializar o repositório Git; criar solução, projetos WinForms/xUnit e testes falhando para transição áudio→silêncio, timeout de 60 s, retorno do áudio, dispositivo ausente e início sem áudio anterior.
- [ ] **Step 2:** Executar `dotnet test`; confirmar falhas por tipos inexistentes.
- [ ] **Step 3:** Implementar os tipos mínimos, os tempos permitidos e validação de intensidade/configuração corrompida.
- [ ] **Step 4:** Executar `dotnet test`; confirmar todos os testes verdes.
- [ ] **Step 5:** Commit `feat: add keep-alive state machine and settings`.

### Task 2: Integração de áudio do Windows

**Files:**
- Create: `work/SpeakerKeepAwake/src/SpeakerKeepAwake/Audio/AudioDeviceCatalog.cs`
- Create: `work/SpeakerKeepAwake/src/SpeakerKeepAwake/Audio/AudioActivityMonitor.cs`
- Create: `work/SpeakerKeepAwake/src/SpeakerKeepAwake/Audio/KeepAliveSampleProvider.cs`
- Create: `work/SpeakerKeepAwake/src/SpeakerKeepAwake/Audio/KeepAliveRenderer.cs`
- Test: `work/SpeakerKeepAwake/tests/SpeakerKeepAwake.Tests/Audio/KeepAliveSampleProviderTests.cs`
- Test: `work/SpeakerKeepAwake/tests/SpeakerKeepAwake.Tests/Audio/AudioActivityPolicyTests.cs`

**Interfaces:**
- Consumes: `AppSettings`, `KeepAliveAction`.
- Produces: `IAudioDeviceCatalog`, `IAudioActivityMonitor`, `IKeepAliveRenderer.Start(string deviceId, SignalLevel level)/Stop()`.

- [ ] **Step 1:** Escrever testes falhando para amplitude máxima, amostras não nulas, exclusão do PID atual e agregação das demais sessões.
- [ ] **Step 2:** Executar os testes específicos; confirmar falhas.
- [ ] **Step 3:** Implementar catálogo Core Audio, medição por sessão e renderização WASAPI compartilhada com NAudio 3.1.0.
- [ ] **Step 4:** Testar remoção simulada de dispositivo, descarte idempotente e recuo após falha; executar `dotnet test`.
- [ ] **Step 5:** Commit `feat: integrate Windows audio monitoring and keep-alive`.

### Task 3: Bandeja, configurações e inicialização

**Files:**
- Create: `work/SpeakerKeepAwake/src/SpeakerKeepAwake/Program.cs`
- Create: `work/SpeakerKeepAwake/src/SpeakerKeepAwake/TrayApplicationContext.cs`
- Create: `work/SpeakerKeepAwake/src/SpeakerKeepAwake/UI/SettingsForm.cs`
- Create: `work/SpeakerKeepAwake/src/SpeakerKeepAwake/Services/StartupRegistration.cs`
- Test: `work/SpeakerKeepAwake/tests/SpeakerKeepAwake.Tests/Services/StartupRegistrationTests.cs`

**Interfaces:**
- Consumes: serviços das Tasks 1–2.
- Produces: aplicativo de instância única, menu da bandeja, janela de configurações e `IStartupRegistration.SetEnabled(bool)`.

- [ ] **Step 1:** Escrever testes falhando para comando HKCU com caminho entre aspas, reparo após mudança do executável e remoção do registro.
- [ ] **Step 2:** Implementar inicialização, bandeja, estados visuais, formulário, teste de 10 s e salvamento imediato.
- [ ] **Step 3:** Executar `dotnet test` e iniciar o aplicativo; confirmar uma única instância, abertura/fechamento pela bandeja e saída explícita.
- [ ] **Step 4:** Commit `feat: add tray interface and Windows startup`.

### Task 4: Integração, hardware e entrega

**Files:**
- Create: `work/SpeakerKeepAwake/README.md`
- Create: `outputs/SpeakerKeepAwake-win-x64.zip`

**Interfaces:**
- Consumes: aplicativo completo das Tasks 1–3.
- Produces: pacote portátil e instruções curtas de uso.

- [ ] **Step 1:** Executar testes completos e análise de build Release sem avisos relevantes.
- [ ] **Step 2:** Publicar `win-x64` autocontido e sem console; iniciar o executável publicado.
- [ ] **Step 3:** Verificar troca de saída padrão, dispositivo ausente e teste de intensidade; registrar como pendente apenas o teste físico que exigir a caixa Bluetooth do usuário.
- [ ] **Step 4:** Compactar executável e arquivos necessários em `outputs/SpeakerKeepAwake-win-x64.zip`; verificar o conteúdo e o hash.
- [ ] **Step 5:** Commit `build: package Speaker Keep Awake for Windows x64`.
