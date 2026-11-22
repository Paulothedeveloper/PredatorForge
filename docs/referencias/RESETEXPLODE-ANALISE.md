# ResetExplode: o que reaproveitar no PredatorForge e no FrameForge

Análise de 2026-11-22. Alvo: `github.com/GustavoReset/ResetExplode` (MIT, C#/WPF .NET 8, v0.16, 17,6 mil linhas, commit `ce1d9b3`).
Só leitura de código-fonte (análise comum, não engenharia reversa). Nada foi executado, compilado ou instalado; a pasta `Drivers` do zip não foi extraída.
Nenhum código foi copiado para os repositórios. Citações: `arquivo:linha` do zip `ResetExplode-latest`.

## 0. Veredito de confiança

| Pergunta | Resposta | Evidência |
|---|---|---|
| Há proibição de cópia/reuso/engenharia reversa? | Não. O oposto: convida a fazer fork. | `README.md:5-7` ("fork... mantenha o aviso de copyright"); `LICENSE:1-3` |
| O código lido é malicioso ou tem telemetria? | Não encontrei. Sem analytics, sem upload de dados da máquina, sem token embutido. | greps de rede (seção 4) |
| O `.exe` baixado é o que o GitHub serve? | Sim. SHA-256 do `.exe` e do `.zip` iguais ao `digest` do asset da release `latest`. | comparado via `gh api` |
| O `.exe` foi compilado deste código-fonte? | **Não provado.** O zip de código tem o SHA `ce1d9b3` no comentário e a release aponta o mesmo commit, e o CI compila do repo (`publicar.yml:28-29`), mas o build não é reproduzível e a release `latest` é apagada e recriada a cada push (`publicar.yml:38-41`). | `gh api`, `publicar.yml` |
| Dá para recomendar rodar o `.exe`? | **Não como está.** Sem assinatura, `requireAdministrator` (`app.manifest:6`), 197 MB autoextraível, autor solo (conta de out/2025, 1 repositório, 22 commits), instala o driver de kernel PawnIO. | `app.manifest`, `gh api users/` |
| Dá para ler e tirar ideias? | Sim. O código é legível, comentado e honesto no que faz. | seção 2 |

Se o Paulo quiser testar mesmo assim: compilar o commit `ce1d9b3` a partir do fonte (não usar o `.exe` pronto), numa VM, sem instalar o PawnIO no notebook. Não vale a pena para o Predator: o app não controla ventoinha nem teclado da Acer.

Observações de qualidade:
- O projeto é assistido por IA (o último commit termina com `Co-Authored-By: Claude Opus 5.5`). `MainWindow.Oc.cs` tem estilo de código descompilado (variáveis `num3`, `text3`, `valueOrDefault2`, `nint`, 66 ocorrências, só neste arquivo). Isso não é problema de segurança; indica que o fonte desse arquivo pode ter sido recuperado de binário, e por isso ele é pior de manter.
- cerca de 99 blocos `catch {}` vazios e 39 métodos `async void` (manipuladores de evento). Erros somem em silêncio; pior em código que escreve no sistema.
- Sem testes automatizados no repositório.
- O pedido do administrador é exigido sempre (`app.manifest:6`), até para ler o catálogo de jogos. Não há modo sem privilégio.

## 1. Licença, atribuição e terceiros

### 1.1 O que a MIT de ResetExplode exige

Manter o aviso de copyright e o texto da licença em todas as cópias ou partes substanciais (`LICENSE:3`, `LICENSE:11-12`). Isso vale para cópia literal e para trecho adaptado. Ideia sem código copiado não exige nada.

Compatibilidade: o PredatorForge já é GPL-3.0-or-later (`THIRD_PARTY_NOTICES.md`, por causa do RaptorSense). Código MIT entra em GPL sem problema. O FrameForge é MIT (`LICENSE`, "Neko-chan (WindowsVideoOptimizer)"); código MIT entra, **código vindo do RaptorSense/GPL não pode ir para o FrameForge**.

Bloco para colar em `THIRD_PARTY_NOTICES.md` do PredatorForge quando houver cópia (não alterei o arquivo agora):

> ## ResetExplode
> `<arquivos copiados/adaptados>` adaptam trechos de ResetExplode (https://github.com/GustavoReset/ResetExplode, commit ce1d9b3).
> Licença: MIT. Copyright (c) 2026 Gustavo (GustavoReset).
> (texto integral da licença MIT abaixo, igual ao `LICENSE` do projeto de origem)

No FrameForge não existe `THIRD_PARTY_NOTICES.md`; criar um com o mesmo bloco. Colocar também o cabeçalho de atribuição no topo de cada arquivo que receber código. Texto integral da licença: copiar `LICENSE` do zip.

### 1.2 Terceiros: a MIT do projeto NÃO cobre

| Terceiro | Uso no ResetExplode | Licença (fonte) | Trava algo? |
|---|---|---|---|
| LibreHardwareMonitorLib 0.9.6 | sensores (`SensorMonitor.cs:16-28`, `csproj:31`) | MPL-2.0 (`gh api`; `README.md:134`) | Não trava. **O PredatorForge já usa a mesma lib (`PredatorForge.csproj`) e `THIRD_PARTY_NOTICES.md` não a lista.** Pendência de conformidade independente desta análise: incluir aviso MPL-2.0 e link do código-fonte. |
| PawnIO (driver de kernel, namazso) | CPU temp/consumo via LHM (`SensorMonitor.cs:89-102`, `MainWindow.xaml.cs:236-239`) | GPL-2.0 (`gh api` mostra `GPL-2.0`; não verifiquei se é "ou posterior"). Módulos: LGPL-2.1 | **Não embutir nem redistribuir.** Detectar e deixar o usuário instalar pelo winget. Binário de kernel, assinado pelo autor; amplia a superfície de ataque. |
| TraceEvent 3.2.8 (Microsoft) | FPS via ETW (`FrameMonitor.cs`) | MIT (`gh api microsoft/perfview`) | Livre, com aviso. |
| Vortice.* 3.8.3 | stress/bench Direct3D | MIT | Irrelevante para os dois apps (bench de GPU). |
| System.Management, ProtectedData | WMI, DPAPI | MIT (Microsoft) | Livre. |
| Corsair iCUE SDK (DLL) | luz Corsair (`CorsairSdkInstaller.cs`) | Repositório `CorsairOfficial/cue-sdk` sem licença declarada no GitHub; a DLL é proprietária | **Não usar.** Sem licença clara para redistribuir. |
| Drivers CH340/CP210x/FTDI/Arduino embutidos | RESET MAKER | O próprio autor diz que "não fazem parte da licença MIT" e pertencem aos fabricantes (`Drivers/LEIA-ME.md:7-8`). Termos de cada um **não verificados** por mim. | Irrelevante para os dois apps (placas Arduino). Não copiar a pasta. |
| winget, NVIDIA/AMD/Cloudflare/HowManyFPS (serviços) | consultados em tempo de execução | termos de cada serviço | O endpoint da NVIDIA (`gfwsl.geforce.com/.../AjaxDriverService.php`, `DriverManager.cs:179`) é interno do site, não documentado; pode mudar ou ser bloqueado. |

## 2. Mapa de módulos

Linhas entre parênteses = tamanho do arquivo. Hardware que cada um toca está na última coluna.

| Arquivo | O que faz, como | Escreve em hardware/sistema? |
|---|---|---|
| `SensorMonitor.cs` (137) | Encapsula `Computer` do LHM com todos os tipos ligados, `OpenAsync` fora da thread de UI, `Refresh` varre hardware e sub-hardware e atualiza `SensorRow` (`:16-64`). Temp da CPU = Package/Tctl/Tdie ou maior núcleo (`:67-77`). Diagnóstico de por que a CPU não dá temperatura: não-admin / PawnIO ausente (chave de desinstalação `PawnIO`, `:93-102`) / leitura falhou (`:111-131`). | Só lê (LHM carrega o driver) |
| `Nvml.cs` (168) | P/Invoke mínimo de `nvml.dll` (`:26-55`); leitura de memória, clocks, PCIe, limites de energia, P-state, **motivos de throttle** (`:160-165`); tolera DLL/função ausente (`:70-75`). Escrita: `SetPowerLimit`, `LockGpuClocks`, `ResetGpuClocks` (`:89-91`). | Leitura: não. Escrita: **sim** (limite de energia e clock da GPU, vale até reiniciar) |
| `GpuInfoCollector.cs` (350) | Monta "GPU-Z": NVML + DXGI + WMI + registro + `GpuSpecDb.cs`. Consultas WMI com string interpolada de `DeviceID` (`:276`, `:324`), vinda do próprio WMI e com barras escapadas; risco baixo. | Só lê |
| `LightBackends.cs` (370) | Interface `ILightBackend` (`:10-23`) e 3 pontes: Corsair (`CorsairSdk.cs`), OpenRGB por TCP 127.0.0.1:6742 com protocolo binário v3 (`:70-270`), Razer Chroma por REST local 54235 (`:275-370`). Efeitos: cor fixa, respiração, onda, cor por temperatura/carga (`MainWindow.Integ.cs`, timer de 33 ms `:74`). Não há Acer, WMI da Acer nem HID. | Envia cor a software de terceiros |
| `Optimizer.cs` (211) | Lista processos agrupados com uma lista de proteção (`:35-44`) e uma de "seguros de fechar" (`:47-65`); fecha pedindo `CloseMainWindow` (`:110-133`); "limpa memória" com `EmptyWorkingSet` em todos os processos e `NtSetSystemInformation(80, MemoryPurgeStandbyList)` (`:140-169`). | Mata processos; esvazia cache de RAM |
| `WindowsTweaks.cs` (233) | 6 ajustes com Read/Write/Restore e backup do valor original, "<ausente>" quando a chave não existia (`:40-143`): plano Alto desempenho, Modo de Jogo, Game DVR, HAGS, otimizações de janela (SwapEffectUpgrade), aceleração do mouse. | Registro HKCU/HKLM, powercfg |
| `StartupManager.cs` (225) | Lista Run (HKCU, HKLM 64 e 32 bits) e pastas Inicializar (`:45-99`); ativa/desativa pelas mesmas chaves `StartupApproved` do Gerenciador de Tarefas (`:101-125`); remove com cópia (`:129-155`); restaura (`:157-170`). | Registro, move atalhos |
| `AppInstaller.cs` (128) | Catálogo de 7 apps e `winget install --silent` com mapeamento de códigos de saída (`:48-57`, `:98-122`). | Instala software |
| `ThemeManager.cs` (46) + `Theme.xaml` (≈34 KB) | Troca claro/escuro substituindo pincéis congelados na `Application.Resources`, com `DynamicResource` no XAML (`ThemeManager.cs:34-45`); também troca `SystemColors.ControlBrushKey`/`HighlightBrushKey` (`:29-31`). Tema preto e branco com cantos 16 px. | Não |
| `OverlayWindow.xaml(.cs)` (8 KB) | Janela transparente: `WS_EX_TRANSPARENT|LAYERED|TOOLWINDOW|NOACTIVATE` (`:29-31`), hook de janela ativa (`:38`), cola no canto do monitor do jogo e volta ao topo (`:56-79`), gráfico de frametime em `Polyline` (`:125-138`). | Não |
| `OverlayMetrics.cs` (48) | Catálogo declarativo de 26 itens por grupo (`:12-45`); seleção salva em `AppSettings.OverlayItems`. | Não |
| `FrameMonitor.cs` (130) | FPS sem injeção: sessão ETW com os provedores DXGI e D3D9 (`:18-22`, `:33-57`), evento Present (`:59-74`), FPS do último segundo e 1% low pelo percentil 99 do frametime em 10 s (`:77-104`). | Cria sessão ETW (exige admin) |
| `StressTester.cs` (153) | Carga de CPU em todos os threads (FMA, sqrt, sin, xorshift num buffer de 32 KB, `:68-91`) e de RAM com escrita e verificação (`:93-140`); prioridade BelowNormal (`:60-66`). O limite de temperatura que para o teste fica na janela, não aqui. | Gera calor |
| `GpuBurn.cs` (21 KB), `GpuGameBench.cs` (32 KB), `GpuRtBench.cs` (42 KB), `BenchRenderer.cs`, `GameSimBench.cs`, `MemoryBench.cs`, `DiskBench.cs` | Benchmarks e stress de GPU/CPU/RAM/disco (Direct3D 11/12 via Vortice, path tracer próprio). | Carga pesada; `DiskBench` grava arquivo temporário |
| `BatteryInfo.cs` (153) | WMI `Win32_Battery` e `root\WMI` (`BatteryStaticData`, `BatteryFullChargedCapacity`, `BatteryCycleCount`, `BatteryStatus`); desgaste = 1 − atual/projeto, selos em 15/30/50% e ciclos ≥ 800/1000 (`:59-125`). | Só lê |
| `DiskHealth.cs` (284) | `MSFT_PhysicalDisk`, `MSFT_StorageReliabilityCounter`, `MSStorageDriver_FailurePredictStatus` + complemento do LHM (`:38`, `:87-121`, `:134-160`). | Só lê |
| `ReportBuilder.cs` (176) | Relatório HTML/JSON da máquina; usa `HtmlEncode` (`:80`). | Grava arquivo |
| `UsbCleaner.cs` (220), `MakerDrivers.cs` | SetupAPI: remove dispositivos USB/serial ausentes (`DIF_REMOVE`, só fantasmas, `:93-114`); reescreve o ComDB das portas COM (`:150-160`); pnputil para exportar/remover/instalar drivers (`MakerDrivers.cs:143-186`, `:227-250`). | **Registro HKLM e driver store** |
| `DriverManager.cs` (454) | Inventário WMI de drivers; consulta o site da NVIDIA (`:173-198`) e da AMD por regex em HTML (`:205-231`); baixa o instalador, confere assinatura e fabricante (`:325-347`), cria ponto de restauração por PowerShell (`:349-362`), abre o instalador (`:321`); instala drivers pelo Windows Update (`:405-433`); `pnputil /export-driver` (`:438-453`). | Baixa e executa instaladores |
| `GameLibrary.cs` / `GameLauncher.cs` / `Vdf.cs` | Detecta jogos Steam/Epic/GOG/Ubisoft; perfil por jogo aplica plano de energia, prioridade, preferência de GPU por `.exe` e FSO (`GameLauncher.cs:76-93`, `:137-228`); grava opções de inicialização no `localconfig.vdf` da Steam com cópia `.bak` (`GameLibrary.cs:231-247`). | HKCU, powercfg, arquivo da Steam |
| `NetworkTest.cs` (≈12 KB) | Ping, DNS e velocidade contra Cloudflare (`:70`, `:100`, `:167`). | Tráfego de teste |
| `HowManyFpsClient.cs` (95) | POST para `howmanyfps.com/api` com CPU, GPU, jogo, resolução (`:47-84`); chave cifrada por DPAPI (`AppSettings.cs:79-98`); cache de 7 dias. | Rede |
| `MainWindow.*.cs` (≈9 arquivos, 80 KB `.xaml.cs`) | Todo o código de tela e orquestração; `MainWindow.xaml` tem 240 KB. Gráficos do painel: `Polyline`/`Polygon` recriados a cada segundo (`MainWindow.Dash.cs:242-267`), sem animação nem suavização. | — |

Honesto: **não há tween nem easing** no projeto (a única animação é o fade de 180 ms do `ToastWindow.xaml.cs:47`), nem controle de ventoinha, nem Acer/WMI/HID. A parte "ventoinha" é só leitura de RPM pelo LHM (`MainWindow.Overlay.cs:108-109`).

## 3. Candidatos a reaproveitamento

Legenda: (a) copiar com atribuição, (b) adaptar, (c) só ideia, (d) NÃO usar. Hardware: o que escreve na máquina. Esforço: P (horas), M (1-2 dias), G (mais).

### 3.1 PredatorForge

O PredatorForge já tem LHM com fallback ACPI quando a CPU não dá temperatura (`src/Sensors.cs:30-43`), bateria por WMI e BatteryControl da Acer (`src/BatteryInfo.cs`, `src/BatteryHealth.cs`), autostart por tarefa agendada elevada (`src/Autostart.cs`) e `SystemInfo`. **Não recomendo trocar nada disso**; o `BatteryInfo.cs` do ResetExplode lê as mesmas classes WMI.

| # | Ideia | Origem | Classe | Escreve no hardware? | Motivo / risco | Esforço |
|---|---|---|---|---|---|---|
| P1 | Motivos de throttle, P-state, limite de energia e PCIe da GPU por NVML, só leitura | `Nvml.cs:26-55`, `:160-165`, `GpuInfoCollector.cs:25-32` | (b) | Não | Diz ao usuário se a GPU está limitada por térmica ou potência, que é o dado que valida a curva de ventoinha. Sensores do LHM já dão carga/clock/hotspot, mas não o motivo do limite. **Não testado**: se consultar o NVML mantém a dGPU acordada no modo híbrido (o LHM já a consulta, então o risco é baixo). Copiar só os imports de leitura; deixar de fora `:77-98`. | P |
| P2 | Diagnóstico "por que a CPU não dá temperatura" (admin / PawnIO / falha) | `SensorMonitor.cs:89-131` | (b) | Não | `Sensors.cs:30-31` diz que o driver ring0 do LHM é bloqueado no Windows 11 e cai no ACPI. O LHM 0.9.6 (mesma versão) usa o PawnIO em vez do driver antigo (`README.md:142-143`), então a causa pode ser PawnIO ausente. **Verificar na máquina do Paulo antes de afirmar.** Só detectar e explicar; **não** embutir nem instalar PawnIO sem OK explícito (driver de kernel, GPL-2.0). | P |
| P3 | Teste de estresse de CPU com parada por limite de temperatura, para validar curvas de ventoinha | `StressTester.cs:21-91` (+ lógica de limite em `MainWindow.xaml.cs`, a localizar) | (b) | Gera calor (CPU) | Útil para provar uma curva do `FanCurveController`. Risco real: estressar com curva mal feita. Só rodar com `SafetyGuard` ativo e limite padrão conservador. Não toca modo de GPU nem logo de boot. O worker usa FMA escalar, não AVX: carga moderada, não "power virus". | M |
| P4 | Overlay sobre o jogo (temperatura, RPM, perfil de ventoinha ativo) com a técnica de janela clique-através | `OverlayWindow.xaml.cs:29-31`, `:38`, `:56-79`; `OverlayMetrics.cs` | (b) | Não | O truque de estilos estendidos + hook de janela ativa + `HWND_TOPMOST` a cada troca de foreground é a parte reaproveitável; a aparência é do outro app (preto e branco) e não serve. Não aparece sobre tela cheia exclusiva (`OverlayWindow.xaml.cs:10-13`). | M |
| P5 | FPS por ETW (sem injetar no jogo) para correlacionar FPS × temperatura × RPM | `FrameMonitor.cs:18-104` | (b) | Cria sessão ETW | Mesmo princípio do PresentMon. Exige admin (o PF já exige). Depende de `Microsoft.Diagnostics.Tracing.TraceEvent` (MIT). Anti-cheat: o autor afirma "sem injetar nada" (`README.md:47-48`); não verifiquei se algum anti-cheat reclama de consumidor ETW. | M |
| P6 | Estrutura de "veredito + motivos + métricas" para saúde de bateria | `BatteryInfo.cs:85-96` (limiares 15/30/50% e 800/1000 ciclos) | (c) | Não | Só os limiares e o texto; o PF já lê tudo. | P |
| P7 | Troca de tema por pincéis congelados + `DynamicResource`, e sobrescrita de `SystemColors` para matar o azul do Windows | `ThemeManager.cs:14-45` | (c) | Não | Técnica, não aparência (o design do Paulo é próprio: Chakra Petch, chanfros). O PF pode já ter equivalente; conferir antes. | P |
| P8 | Exportar relatório HTML/JSON de diagnóstico para suporte | `ReportBuilder.cs:80` (HtmlEncode) | (c) | Grava arquivo | Escrever do zero com `WebUtility.HtmlEncode`; o PF não tem. | P |
| P9 | OpenRGB / Razer / Corsair | `LightBackends.cs` | (d) para o teclado | Envia cores a software de terceiros | O teclado do Predator PHN16-72 é controlado pelo `KbZones/KbRgb` do PF por Acer WMI/HID, que o ResetExplode não tem. **Se o OpenRGB suporta o teclado de 4 zonas da Acer: não verifiquei.** Só faria sentido para periféricos externos; adaptar o protocolo (`:70-270`) seria (c). OpenRGB pode escrever em SMBus (RAM, placa); num notebook isso não deve ser ligado sem decisão do Paulo. | — |
| P10 | `Nvml.SetPowerLimit`, `LockGpuClocks`, "RESET OC" | `Nvml.cs:77-98`, `MainWindow.Oc.cs:150-215` | **(d)** | **Sim** (GPU) | O limite de energia da GPU de notebook é gerido por Acer/NVIDIA (Dynamic Boost); escrever aqui conflita e pode ser recusado ou revertido. Fora do escopo e perigoso. Também é o arquivo com estilo descompilado. | — |
| P11 | Limpar lista de espera da RAM, `EmptyWorkingSet` | `Optimizer.cs:140-169` | (d) | Memória | Placebo ou piora: a lista de espera é cache de arquivo útil; esvaziar força releitura do disco. | — |
| P12 | Remover drivers, ComDB, `pnputil /delete-driver /force` | `UsbCleaner.cs`, `MakerDrivers.cs` | (d) | Sim (driver store) | Específico para placas Arduino; risco desnecessário. | — |

### 3.2 FrameForge

Comparação com `optimizer.ps1`, `lib/journal.ps1` e `hardware-detect.ps1`. O FrameForge já cobre: plano de energia + índices AC, hibernação, vários valores de registro (VisualFX, prioridade, responsividade, throttling de rede, atraso de inicialização), HAGS opcional, serviços, telemetria e tarefas, rede (`netsh`), temporários, disco, SSD, pagefile, Defender, Update, GPU (NVTweak/AMD), prioridade por tarefa agendada, boot (`bcdedit`), tudo sob diário com desfazer por item e lista fechada de alvos (`lib/journal.ps1:34-60`, `Test-RegTargetAllowed` `:245-257`). **Itens abaixo são o que o FrameForge ainda não tem** (grep no `optimizer.ps1` e `lib/*.ps1` por `GameDVR_Enabled`, `AppCaptureEnabled`, `AutoGameModeEnabled`, `SwapEffectUpgradeEnable`, `MouseSpeed`, `StartupApproved`, `UserGpuPreferences`: só `HwSchMode` aparece).

| # | Ajuste | Origem | Classe | Reversível? | Risco | Que mudar no FrameForge | Esforço |
|---|---|---|---|---|---|---|---|
| F1 | **Desativar item de inicialização pelo `StartupApproved`** (byte 3 + FILETIME) em vez de apagar o valor da chave `Run` | `StartupManager.cs:101-125`; padrão completo `:56-99` | (b) | Sim, trivial: grava 2 de volta. O comando original **não** é apagado. | Baixo. É o mecanismo do próprio Gerenciador de Tarefas. | Hoje o módulo `startup` (`optimizer.ps1`, ≈ linhas 395-420) usa `Remove-RegTracked` na `Run`. Trocar por escrita Binary em `...\Explorer\StartupApproved\Run` (HKCU e HKLM, mais `Run32`), nomes limitados a `FFStartupNames`. Exige linha nova em `FFAllowedReg`/regex em `Test-RegTargetAllowed` (tipo `Binary` já aceito em `FFRegKinds`). Reduz a dependência do diário confiável para restaurar uma linha de comando. | M |
| F2 | **Desligar gravação em segundo plano do Game Bar** (`GameDVR_Enabled`, `AppCaptureEnabled`) | `WindowsTweaks.cs:68-85` | (a) ou (b) | Sim: valor anterior volta; ausência vira "não existia" | Baixo. Perde o "gravar o que aconteceu" do Game Bar; no uso com OBS é irrelevante. Sem reinício. | Dois valores HKCU: `System\GameConfigStore` e `Software\Microsoft\Windows\CurrentVersion\GameDVR`; incluir na lista fechada do `journal.ps1` e como opção desmarcada por padrão. Relevante para transmissão: evita captura duplicada. | P |
| F3 | **Preferência de GPU por aplicativo** (`UserGpuPreferences` → `GpuPreference=2`) para DaVinci Resolve, Premiere, OBS em notebook híbrido | `GameLauncher.cs:76-81`; `WindowsTweaks.cs:184-197` (leitura/gravação preservando outras opções) | (b) | Sim (apagar o valor ou restaurar o texto anterior) | Baixo a médio. Em PC só com uma GPU não faz nada. Em notebook híbrido, forçar dGPU gasta bateria. Nome do valor é o **caminho do exe**, portanto a lista fechada precisa de padrão (`HKCU:\Software\Microsoft\DirectX\UserGpuPreferences` + nome absoluto terminando em exe conhecido) em vez de nomes fixos; manter a rejeição de curingas (`journal.ps1:245-250`). | Ganho real para edição: o Windows manda o app de vídeo para a iGPU por engano em muitos notebooks. Só aplicar se o `hardware-detect.ps1` detectar duas GPUs. | M |
| F4 | Perfil por aplicativo que **desfaz sozinho ao fechar o processo** (plano de energia durante o app) | `GameLauncher.cs:137-228` (aplica, espera o processo, desfaz no `finally`) | (c) | Sim, por construção | Baixo. Conceito para o módulo `priority` (hoje tarefa agendada `VideoAppsOptimizer`). | Só ideia; reimplementar em PowerShell com o diário. | M |
| F5 | Mapeamento de códigos de saída do winget (`0x8A15002B` já instalado, `0x8A150014` não achado, `0x8A150008` falha de download) | `AppInstaller.cs:114-121` | (a) | n/a | Nenhum | Só se o FrameForge passar a instalar OBS/ferramentas pelo winget; hoje não. Baixa prioridade. | P |
| F6 | Aviso de ordem: "nada que reduza a segurança (Defender, VBS, UAC, Update)" como princípio | `WindowsTweaks.cs:11` | (c) | n/a | O FrameForge adiciona **exclusões do Defender** para CapCut/OBS e mexe em política de telemetria (HKLM). É decisão própria dele e está no diário; registrar apenas que o ResetExplode adotou a postura oposta. | Nenhuma mudança. | — |

Ajustes do ResetExplode que **não** recomendo para o FrameForge:

| Ajuste | Origem | Por quê |
|---|---|---|
| Limpar lista de espera + `EmptyWorkingSet` | `Optimizer.cs:140-169` | Edição de vídeo depende do cache de arquivos; esvaziar força releitura de mídia. Efeito temporário e sem ganho medido. Não tem "volta" a desfazer, e o diário não tem tipo para isso. |
| Fechar programas pré-marcados (OneDrive, Teams, Adobe, Drive, Dropbox) | `Optimizer.cs:47-65`, `:110-133` | Matar processos de nuvem durante edição pode corromper sincronização; ação sem desfazer. A lista de proteção (`:35-44`) serve só como referência. |
| Aceleração do mouse | `WindowsTweaks.cs:114-133` | Não afeta edição/transmissão. |
| Otimizações de jogos em janela (SwapEffectUpgrade) | `WindowsTweaks.cs:91-113` | Pode alterar a captura de janela do OBS; sem ganho para vídeo. |
| Modo de Jogo | `WindowsTweaks.cs:64-67` | Já é padrão ligado no Windows 11. |
| HAGS | `WindowsTweaks.cs:86-90` | O FrameForge já tem, opcional e desmarcado; fica como está. |
| Instalador "pós-formatação", drivers, ComDB, Maker, Integração | `AppInstaller.cs`, `DriverManager.cs`, `UsbCleaner.cs`, `LightBackends.cs` | Fora do escopo do otimizador. |
| Guardar backup de reversão em `settings.json` | `AppSettings.cs:60-64`, `StartupManager.cs:157-170` | O diário protegido do FrameForge (dono admin, verificação de confiança, `lib/journal.ps1:99-235`) é mais forte. Em ResetExplode, um processo comum pode editar `settings.json` e fazer o app elevado restaurar valores no HKLM e mover arquivos (`StartupManager.cs:157-170`). Não portar esse padrão. |

## 4. Qualidade e segurança do código

### 4.1 O que exige administrador e o que escreve

`app.manifest:6` exige administrador sempre. `SensorMonitor.IsElevated` e `RequireAdmin()` (`MainWindow.xaml.cs:947`) existem, mas o processo já nasce elevado.

| Ação | Onde | Onde escreve |
|---|---|---|
| Driver PawnIO por `cmd /k winget install` | `MainWindow.xaml.cs:236-239` | Instala driver de kernel; só após confirmação |
| Plano de energia, HAGS, Game DVR, FSO, GPU por exe, mouse | `WindowsTweaks.cs`, `GameLauncher.cs:76-93` | HKCU e `HKLM\SYSTEM\...\GraphicsDrivers` |
| Inicialização | `StartupManager.cs` | HKCU/HKLM `Run`, `StartupApproved`, pastas Inicializar |
| ComDB e dispositivos fantasmas | `UsbCleaner.cs:93-114`, `:150-160` | `HKLM\...\COM Name Arbiter`, `DIF_REMOVE` |
| Drivers seriais | `MakerDrivers.cs:176-186`, `:227-250` | Driver store (`pnputil /delete-driver /uninstall /force`) |
| Limite de energia/clock da GPU | `Nvml.cs:89-91`, `MainWindow.Oc.cs:150-215` | NVML (até reiniciar) |
| Opções de inicialização da Steam | `GameLibrary.cs:231-247` | `localconfig.vdf` (com `.bak`) |
| Instaladores baixados e abertos | `DriverManager.cs:289-322`, `CorsairSdkInstaller.cs:36-89` | `%TEMP%`, `%APPDATA%\ResetExplode` |

Execução de comandos: powercfg, pnputil, winget, `powershell -Command Checkpoint-Computer` (`DriverManager.cs:353-354`); argumentos fixos ou vindos de listas internas, sem string de usuário concatenada no PowerShell. `Process.Start` do jogo usa argumentos do perfil do próprio usuário (`GameLauncher.cs:176-182`); iniciar sem argumentos usa `explorer.exe` para **não** herdar elevação (`:181`), cuidado bom.

### 4.2 Rede e telemetria

Busquei construtores de rede (`HttpClient`, `WebClient`, `TcpClient`, `Ping`, `Dns`) em `*.cs` e `*.xaml` e verifiquei os pontos de chamada.

- **Sem telemetria, analytics ou envio de dados da máquina.** Não achei nenhum endpoint do autor.
- Tráfego existente: HowManyFPS (envia nome de CPU, GPU, jogo, resolução; `HowManyFpsClient.cs:47-61`) **só se o usuário configurou a chave** (`MainWindow.xaml.cs:521-528`) e, quando configurada, dispara ao carregar a aba de jogos; NVIDIA/AMD ao **abrir a página Drivers** (`MainWindow.xaml.cs:277`, `MainWindow.Driver.cs:59-60`), com o nome da GPU; Cloudflare só ao clicar no teste de rede (`MainWindow.Net.cs:56`); GitHub API e download do SDK Corsair só ao clicar (`MainWindow.Integ.cs:286`); OpenRGB (127.0.0.1:6742) e Razer (localhost:54235) ao abrir a aba Integração (`MainWindow.Integ.cs:74-79`), só loopback.
- Chave do HowManyFPS cifrada por DPAPI (usuário atual) e nunca gravada em texto (`AppSettings.cs:79-98`). Boa prática.
- Pontos de atenção:
  - **DLL nativa carregada de pasta gravável pelo usuário em processo elevado**: `CorsairSdk.cs:85-93` procura `iCUESDK.x64_2019.dll` em `AppContext.BaseDirectory`, `x64` e `%APPDATA%\ResetExplode` e carrega com `NativeLibrary.TryLoad`. A assinatura só é verificada na instalação (`CorsairSdkInstaller.cs:110-133`), a DLL **sem assinatura é aceita com um aviso** (`:118`), e a checagem não revalida na hora de carregar. Qualquer processo do usuário pode trocar o arquivo e ganhar execução como administrador. É a falha mais concreta que achei.
  - Download de instalador: assinatura e fabricante conferidos antes de executar (`DriverManager.cs:325-347`), sem revogação (`CorsairSdkInstaller.cs:176-182`, flags de revogação desligadas); o endpoint NVIDIA é não documentado.
  - A release `latest` é apagada e recriada a cada push (`publicar.yml:38-41`): quem baixa "latest" hoje pode receber outro binário amanhã; sem versão fixa nem assinatura, o hash da release muda.
  - `.exe` autoextraível e não assinado: o Windows mostrará o aviso do SmartScreen (`LEIA-ME.txt`).

### 4.3 Persistência

Salva em `%APPDATA%\ResetExplode` (`AppSettings.cs:49-51`): `settings.json`, `fps-cache.json`, backups de inicialização, drivers e ComDB (bytes). **Não cria tarefa agendada nem entrada de inicialização própria**. Instância única por mutex (`App.xaml.cs:17-22`).

### 4.4 Más práticas

cerca de 99 `catch {}` vazios; 39 `async void`; `MainWindow.xaml.cs` com 79 KB e `MainWindow.xaml` com 240 KB (arquivo único de interface); `Optimizer.CloseApps` mata processos sem janela pré-marcados (`:122`); WMI com interpolação (`GpuInfoCollector.cs:276`, `:324`); estilo descompilado em `MainWindow.Oc.cs`; sem testes. Nenhum comportamento oculto ou ofuscado nos arquivos lidos.

### 4.5 O que não li

`GpuBurn.cs`, `GpuGameBench.cs`, `GpuRtBench.cs`, `BenchRenderer.cs`, `GameSimBench.cs`, `MemoryBench.cs`, `DiskBench.cs` (benchmarks de GPU/CPU: só confirmei, por grep, que não abrem rede nem processos), `CorsairSdk.cs` além do carregamento da DLL, `GpuSpecDb.cs`, `GameCatalog.cs`, `Dxgi.cs`, `Vdf.cs`, `SystemInfoCollector.cs`, `DriveMap.cs`, e a maior parte de `MainWindow.xaml` e `MainWindow.xaml.cs`. A conclusão "sem telemetria" vem de greps de construtores de rede e URL em todos os `.cs` e `.xaml`, mais leitura dos pontos de chamada.

## 5. Plano de aproveitamento priorizado

Impacto × esforço. Em tudo: atribuição MIT no cabeçalho do arquivo e em `THIRD_PARTY_NOTICES.md` quando houver cópia; nenhuma escrita em modo de GPU nem logo de boot; nenhuma dependência nova de driver.

### 5.1 PredatorForge

| Ordem | Item | Destino | Que mudar | Risco para o hardware | Impacto | Esforço |
|---|---|---|---|---|---|---|
| 1 | P1: throttle/P-state/limites da GPU por NVML (leitura) | novo `src/GpuNvml.cs`, consumo em `ThermalBrain`/tela de ventoinhas | Copiar só imports de leitura de `Nvml.cs:26-55` e wrappers `:133-165`; nada de `Set*` | Nenhum de escrita. Testar se acorda a dGPU em modo híbrido | Alto: explica por que a GPU está limitada | P |
| 2 | P2: diagnóstico de CPU sem temperatura (PawnIO) | `src/Sensors.cs` | Detectar chave `...\Uninstall\PawnIO` e `IsElevated` e mostrar a causa; manter o fallback ACPI | Nenhum (só leitura de registro). **Antes de propor instalar PawnIO, medir na máquina se ele devolve temperatura de pacote** | Médio | P |
| 3 | P3: estresse de CPU com limite de temperatura | novo `src/StressRun.cs` + botão na tela de ventoinhas | Adaptar `StressTester.cs:21-91`; integrar com `SafetyGuard` (a curva é abortada pelo guard se passar do limite) | Só gera calor na CPU; exigir curva e `SafetyGuard` ativos | Médio: prova curva | M |
| 4 | P4/P5: overlay e FPS por ETW | novo `Ui/Overlay*.cs`, `src/FrameMonitor.cs` | Técnica de janela clique-através e ETW | Nenhum | Médio (recurso novo, não essencial) | M cada |
| 5 | P6-P8: limiares de bateria, tema por pincel, relatório | `BatteryInfo.cs`, `Themes`, novo `src/Report.cs` | Só ideias | Nenhum | Baixo | P |

Não fazer: P9-P12.

### 5.2 FrameForge

| Ordem | Item | Destino | Que mudar | Risco | Impacto | Esforço |
|---|---|---|---|---|---|---|
| 1 | F2: Game DVR off | `optimizer.ps1` (módulo `gamedvr` ou dentro de `background`), `lib/journal.ps1` (`FFAllowedReg`), `lib/rules.ps1` | 2 valores HKCU na lista fechada; opção desmarcada por padrão; teste antes (reversão) | Baixo; sem reinício | Médio (streaming) | P |
| 2 | F1: `StartupApproved` no lugar de apagar `Run` | `optimizer.ps1` módulo `startup`, `lib/journal.ps1` | Escrever Binary e registrar o estado anterior no diário; manter só nomes de `FFStartupNames`; cobrir HKLM e `Run32`; teste de desfazer | Baixo | Médio: desfazer mais simples e seguro | M |
| 3 | F3: preferência de GPU por app (só em máquina híbrida) | `hardware-detect.ps1` (detectar 2 GPUs), `optimizer.ps1`, `lib/rules.ps1` (pular se só uma) | Regra "pula se leitura falhar" já existe (`CLAUDE.md` do FrameForge §5) | Baixo/médio (bateria) | Alto em notebook híbrido | M |
| 4 | F4: perfil que desfaz ao fechar o app | módulo `priority` | Só reaproveitar a ideia | Baixo | Baixo | M |
| 5 | F5: códigos de saída do winget | só se instalar apps | Copiar tabela com atribuição | Nenhum | Baixo | P |

Seguir as regras do `CLAUDE.md` do FrameForge: teste que falha antes (`lib/rules.ps1`, `lib/journal.ps1`), revisor separado, nunca rodar o otimizador de verdade na máquina de desenvolvimento, nunca com o DaVinci Resolve aberto, build só com OK do dono.

## 6. O que NÃO recomendo

1. Rodar o `.exe` pronto no notebook do Paulo (não assinado, sempre administrador, PawnIO, release mutável).
2. Instalar PawnIO sem teste prévio e sem decisão do Paulo: é driver de kernel GPL-2.0, não embutir.
3. Qualquer escrita de NVML (`SetPowerLimit`, `LockGpuClocks`) no Predator.
4. Os módulos de iluminação para o teclado do Predator (a Acer não está em nenhum backend) e o SDK da Corsair (sem licença clara e com falha de carga de DLL).
5. Limpeza da lista de espera/`EmptyWorkingSet`, fechar processos em massa, remover drivers, mexer em ComDB.
6. Copiar a pasta `Drivers` ou o estilo visual (preto e branco, cantos 16 px). O design do Paulo é próprio.
7. Portar o padrão "backup de reversão em `settings.json`" para o FrameForge.

## Apêndice: pendências abertas

- Confirmar na máquina do Paulo se PawnIO devolve temperatura de pacote da CPU Intel e se a causa do fallback ACPI é driver ausente ou bloqueio (P2).
- Medir se NVML read-only acorda a dGPU em modo híbrido (P1).
- Verificar se o OpenRGB lista o teclado do Predator (P9), caso o Paulo queira periféricos externos.
- Termos de licença dos drivers FTDI/CH340/CP210x/Arduino (`Drivers/LEIA-ME.md`) e do iCUE SDK não foram verificados.
- A lógica do limite de temperatura do stress está em `MainWindow.xaml.cs`; localizar as linhas exatas antes de adaptar (P3).
- Incluir `LibreHardwareMonitorLib` (MPL-2.0) em `THIRD_PARTY_NOTICES.md` do PredatorForge, independente desta análise.
