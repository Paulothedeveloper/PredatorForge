# Paridade com o PredatorSense (PHN16-72)

Meta do dono (21/11/2026): o PredatorForge deve ter tudo o que o RaptorSense tem **e** tudo o que o
PredatorSense original tem neste notebook.

Como esta lista foi feita: metodos que o firmware deste PC expoe (`AcerGamingFunction`, lidos em
21/11), leitura so com `Get*` do que ele responde, o protocolo documentado no RaptorSense e o que o
projeto ja tinha mapeado. **Nao** foi feita engenharia reversa do app da Acer. A lista de recursos do
PredatorSense vem de conhecimento geral do produto e precisa ser conferida com capturas das abas
do app neste PC (pendente).

## O que o firmware respondeu (so leitura, 21/11)

- Teclado por zona `GetGamingRgbKb`: as quatro zonas (0x1, 0x2, 0x4, 0x8) respondem `0xC7AE0000`.
  O caminho WMI esta vivo neste modelo, ao contrario do que `RGB.md` concluiu com uma chamada so.
- `GetGamingKBBacklight` slots 0-1: `03 05 00 FF 01 ...` (efeito 3, velocidade 5).
- `GetGamingMiscSetting`: respondem 0x01, 0x02, 0x06, 0x08, 0x09, 0x0A (perfis suportados, 0x73),
  0x0B (perfil ativo), 0x0C, 0x0D-0x10. O resto devolve 0xFF (sem uso). Significado de cada um, fora
  0x0A e 0x0B, ainda nao provado.
- Bateria: classe `BatteryControl` com `SetBatteryHealthControl` e `SetBatteryFunctionData`.
- Outras classes: `AcerGenericMethod` (SetFunction/GetFunction), `AcerBiosConfigurationTool`.

## Matriz

| Recurso | PredatorSense | RaptorSense | PredatorForge hoje | Caminho | Risco do teste |
|---|---|---|---|---|---|
| Perfis (Silencioso, Equilibrado, Performance, Turbo, Eco) | sim | sim (PH16-71) | sim, provado | misc 0x0B | baixo |
| Ventoinha Auto / Max / Personalizada | sim | sim | sim, provado | SetGamingFanBehavior / FanSpeed | baixo |
| Voltar a Auto ao sair, recuperar apos crash | sim (servico) | sim (servico) | sim; morte forcada coberta pelo guarda externo (provado 21/11); arvore inteira morta so na proxima abertura | guarda externo | baixo |
| Monitor de temperatura, carga, rpm | sim | sim | sim | GetGamingSysInfo + LHM | nenhum |
| Teclado 4 zonas, cor fixa | sim | sim (Nitro AN515-57) | sim, provado (leitura das 4 zonas e a olho pelo dono) | SetGamingLED -> SetGamingKBBacklight -> SetGamingRgbKb por zona | baixo (so cor) |
| Teclado, efeitos (respirar, onda, neon, zoom) e brilho | sim | sim (Nitro) | sim: os 5 do teclado, provados por leitura; dono confirmou a olho que funciona | SetGamingKBBacklight no mesmo ciclo | baixo |
| Teclado por tecla | nao neste modelo | sim (PH16-71, HID Chicony) | nao se aplica | este PC nao tem o teclado 04F2 | - |
| Barra de luz / logo | a conferir neste modelo | sim (PH16-71) | nao: o servico informa lightbar_type 1, sem mapa de gravacao; fica para sondagem com o dono olhando | SetGamingLED* | baixo |
| Tecla Predator (abrir o app) e tecla de modo | sim | sim (HID 0x88, PH16-71) | nao: precisa de sondagem HID com o dono apertando a tecla | sondar HID e AcerGenericEvent | nenhum na leitura |
| Limite de carga 80 % | sim | nao | sim | BatteryControl | baixo |
| Calibracao de bateria | sim | nao | codigo existe, sem tela: leva um ciclo completo de carga, nao foi exercitada | SetBatteryFunctionData | medio (ciclo completo) |
| LCD Overdrive | sim | nao | sim, gravacao provada e restaurada (servico da Acer) | um dos misc 0x01-0x10 | baixo (reversivel) |
| Som e animacao de boot | sim | nao | sim, gravacao provada e restaurada | misc | baixo |
| Carga USB com o PC desligado | sim | nao | nao existe neste modelo (o servico responde result 3) | misc | baixo |
| Trava da tecla Windows / teclas de aderencia | sim | nao | sim, as duas, gravacao provada e restaurada | misc ou AcerGenericMethod | baixo |
| Modo de GPU (Optimus / so dedicada) | sim, pede reinicio | nao | so leitura (valor atual 1); gravar exige OK do dono | AcerBiosConfigurationTool ou NVAPI | **alto**: erro pode deixar sem video |
| Overclock de CPU / GPU | sim (Turbo) | marcado "nao tocar" | nao existe neste modelo (result 3) | SetCPUOverclockingProfile / NVAPI | **alto**, e este PC ja reinicia sozinho |
| Perfil por aplicativo | sim | sim (automacoes) | sim: regras explicitas por processo (`AppProfileRules`) com prioridade sobre a heuristica do Cerebro Auto, configuraveis em Ajustes | proprio (`ThermalBrain.MatchAppRule`, provado em `--selftest`; troca real de perfil no hardware pendente de teste com o dono) | nenhum |
| Bluelight Shield | sim | nao | nao: e ajuste de cor do Windows (Luz noturna), fora do firmware | fora do firmware (cor do Windows) | nenhum |
| Efeitos de teclado por audio / digitacao | parcial | sim | sim: 2 de musica e 4 de digitacao, gravacao provada | proprio, sobre o caminho de zonas | baixo |

## Ordem proposta

1. Corrigir os achados da revisao e o guarda externo (seguranca primeiro).
2. Teclado 4 zonas: cor fixa, brilho, efeitos. E a maior lacuna visivel e o teste so muda cor.
3. Descobrir os misc: ler todos, o dono muda UM ajuste no PredatorSense, ler de novo, anotar a
   diferenca. Um por vez: LCD Overdrive, som de boot, carga USB, trava de tecla.
4. Teclas Predator e de modo: escuta passiva de HID e de `AcerGenericEvent` enquanto o dono aperta.
5. Calibracao de bateria e barra de luz.
6. Modo de GPU e overclock: so com decisao explicita do dono, por ultimo, com plano de recuperacao.

## Limites honestos

- Itens 3 e 4 precisam do dono na frente do PC por alguns minutos, com o PredatorSense aberto.
- Nenhum teste de escrita com o DaVinci Resolve aberto.
- Overclock num i9-14900HX que ja mede 96-100 C em Performance e teve 8 desligamentos em 8 dias
  nao e recomendado; fica na matriz para paridade, nao como prioridade.

## Engenharia reversa estatica do PredatorSense 5.0.1463 (21/11, autorizada pelo dono)

Alvo: `ULICTekInc.PredatorSenseforNotebook` (Electron). Raiz do pacote sem termo proibindo engenharia
reversa (so licencas de terceiros). Nada foi executado; so leitura de arquivos do pacote copiado para
`D:\_ref\predatorsense-pkg`. A analise automatica do app inteiro (REA, 5.101 arquivos) estourou o
limite de 300 s por arquivo; o que segue veio de leitura dirigida de quatro arquivos.

**Arquitetura (lido em `dist/main/main.js`):** a interface nao fala com o firmware. Ela fala com
servicos locais da Acer:
- `127.0.0.1:51779`, socket, marcado `[ADES]` no codigo. Hoje quem escuta e o servico `ADESv2Svc`.
- `https://localhost:54433/api/v1` ("driver API") e `https://localhost:6888/`.
- porta 15150 (janela propria) e MQTT local (`mqtt_ddsc.js`).
O formato das mensagens ainda NAO foi mapeado.

**Modelo:** `PHN16-72` consta em `SupportedModel.txt`.

**Recursos que o app conhece (1.420 textos de `en.json`, todos os modelos juntos):**
Modo de operacao (Quiet/Balanced/Performance/Turbo/Eco), tecla Turbo e tecla de troca de modo,
controle de ventoinha e CoolBoost, overclock de CPU e GPU (com "auto-overclock ao abrir"),
modo de GPU (Optimus / so NVIDIA), Pulsar Lighting por zona (1 a 7), efeitos, perfis de luz,
luz interativa e sincronia com audio, barra de luz e logo, LCD Overdrive, animacao e som de boot,
logo de boot personalizado, carga USB com o PC desligado, teclas de aderencia, trava das teclas
Windows e menu, limite e modos de carga (adaptativa, otimizada, cheia), calibracao e saude da
bateria, saude e limpeza de armazenamento, Scenario Manager (perfil por aplicativo), perfis de
atalho e macros, App Center, widget de monitoramento e sobreposicao em jogo, Bluelight Shield,
brilho adaptativo, modo de som, PurifiedVoice / PurifiedView (IA de microfone e camera), Planet9
ProClip, Live Update.

Quais destes aparecem neste modelo ainda depende de ver o app aberto: a lista acima e a uniao de
todos os notebooks.

**Fora do alcance razoavel do PredatorForge** (sao produtos a parte, nao controle do notebook):
Planet9, App Center, Live Update, PurifiedVoice/View, cadastro Acer ID.

**Proximo passo desta frente:** mapear as mensagens do socket 51779 (leitura do codigo da interface
e escuta passiva do trafego local enquanto o dono muda um ajuste por vez).

## Teclado de 4 zonas: o que ja esta provado (21/11)

- **Cor por zona, provado pela leitura de volta:** `SetGamingRgbKb(mask | R<<8 | G<<16 | B<<24)` na
  zona 1 com `FF 10 20` devolveu status 0 e `GetGamingRgbKb(1)` leu `0x2010FF00`. Restaurado para
  `00 AE C7`. E o empacotamento do Nitro AN515-57, nao o da barra de luz do Helios.
- **Exibir as cores: provado em 21/11.** O dono rodou o teste e as quatro zonas ficaram coloridas (sequencia do Nitro, com o gatilho enviado como 8 bytes).
  Comando de teste no build novo, como administrador:
  `PredatorForge.exe --kbzones FF0000,00FF00,0000FF,FFFFFF 100` e depois `--kbzones restore`.
  Log em `%TEMP%\predatorforge-kb\log.txt`. A primeira execucao salva o estado anterior.
- Neste firmware `SetGamingLED` e declarado como vetor de bytes (como no Helios), entao o gatilho
  do Nitro e enviado como seus 8 bytes. Se as cores nao aparecerem, a proxima tentativa e o gatilho
  do Helios (`10 00 00 00 00 00 FF FF FF 15 00 00`).

## Canal de controle da Acer mapeado e provado (21/11)

Corrige a secao anterior: o socket 51779 (`ADESv2Svc`) e so telemetria/consentimento. O controle
passa pelo **`AcerAgentService` em `127.0.0.1:46933`**.

- **Formato (lido em `dist/main/main.js`, classe `PSSdkAdapter`):** bytes `ACER` + uint32 LE com o
  tipo do pacote + JSON `{"Function": nome, "Parameter": {...}}`. Tipos: 0 inicializacao, 10 dados
  de monitor, 20 leitura, 30 dispositivos, 40 capacidades de luz, 100 gravacao. Sem cifra aqui.
- **Leitura provada** (saida literal em `docs/evidencias/agentservice-read-20261121.txt`),
  servico 1.2.2108.1.
- **Gravacao provada** em `BACKLIGHT_30S`: 1 -> 0 -> 1, cada passo confirmado por leitura
  (`docs/evidencias/agentservice-write-20261121.txt`).

**O que ESTE notebook tem, respondido pelo proprio servico:**

| Funcao | Resposta | Leitura |
|---|---|---|
| `SUPPORT_OPERATING_MODE_CAPABILITY` | 0, 1, 4, 5, 6 | Silencioso, Equilibrado, Performance, Turbo, Eco |
| `OPERATING_MODE` | mode 4 | Performance |
| `SUPPORT_FAN_CONTROL` | CPU e GPU, 0 a 100 | ventoinha personalizada |
| `SUPPORT_KEYBOARD_INFO` | led_type 4, lightbar_type 1 | teclado de 4 zonas |
| `LCD_OVERDRIVE` | suportado, status 1 | ligado |
| `BOOT_SOUND` | status 1 | ligado |
| `STICKY_KEY` | status 0 | desligado |
| `WIN_KEY` | status 1 | ligado |
| `BACKLIGHT_30S` | status 1 | ligado |
| `BATTERY_BOOST` | status 1 | ligado |
| `GPU_MODE` | mode 1, capacidade 7 | existe; significado dos valores nao provado |
| `SUPPORT_CUSTOM_BOOT_LOGO` | 1, 3840x2160 | logo de boot personalizado existe |
| `SUPPORT_AUDIO_MODE` | 8 modos | modos de som |
| `OVERCLOCKING_MODE`, `USB_CONTROL`, `TURBO_BUTTON_STATUS` | result 3 | **nao existem neste modelo** |

Consequencia: overclock e carga USB desligado saem da matriz deste notebook. `src/AcerAgent.cs`
implementa leitura e gravacao dos seis ajustes liga/desliga com lista fechada e leitura de
confirmacao. So `BACKLIGHT_30S` teve a gravacao exercitada.

## Iluminação do teclado de 4 zonas: RaptorSense × PredatorForge (21/11/2026, noite)

Fonte do lado RaptorSense: código em `D:\_ref\RaptorSense` (release 1.8.9), arquivos
`src/RaptorSense.Core/Lighting/Effects.cs` (lista `Nitro`), `NitroEffects.cs`,
`Hardware/FourZoneKeyboard.cs`, `App/ZoneStreamer.cs` e `docs/protocol.md`.
Prova do lado PredatorForge: `docs/evidencias/zonefx-20261121.txt` (gravação + leitura de volta
no PHN16-72, um por um). "Provado" = o firmware devolveu na leitura o que foi gravado; a
aparência de cada efeito só o olho confirma.

| Item | RaptorSense (4 zonas) | PredatorForge hoje | Prova no PHN16-72 |
|---|---|---|---|
| Cor fixa por zona | sim | sim | provado (leitura das 4 zonas) |
| Brilho 0-100 | sim | sim | provado (30 e 100 lidos de volta) |
| Efeito do teclado: Respirar | sim | sim | aceito, parâmetros lidos de volta |
| Efeito do teclado: Neon | sim | sim | aceito, parâmetros lidos de volta |
| Efeito do teclado: Onda | sim | sim | aceito; velocidade 1 e 9, direção 1 e 2 lidas de volta |
| Efeito do teclado: Shifting | sim | sim | aceito, parâmetros lidos de volta |
| Efeito do teclado: Zoom | sim | sim | aceito, parâmetros lidos de volta |
| Velocidade dos efeitos do teclado (1-9) | sim | sim | provado na Onda (1 e 9) |
| Direção (1 = direita para a esquerda, 2 = esquerda para a direita) | sim | sim | provado na leitura; sentido visual a olho |
| Deriva de cores | sim | sim | provado |
| Varredura de duas cores | sim | sim | provado |
| Scanner | sim | sim | provado |
| Encher e esvaziar | sim | sim | provado |
| Lâmpada de lava | sim | sim | provado |
| Festa | sim | sim | provado |
| Sirene | sim | sim | provado |
| Mar | sim | sim | provado |
| Brasas | sim | sim | provado |
| Dia e noite | sim | sim | provado |
| Zonas da música | sim | sim | gravação provada com nível sintético; com som real, a olho |
| Cor na batida | sim | sim | gravação provada com nível sintético; com som real, a olho |
| Clarão na zona (digitação) | sim | sim | gravação provada com tecla simulada |
| Onda da tecla (digitação) | sim | sim | gravação provada com tecla simulada |
| Calor da zona (digitação) | sim | sim | gravação provada com tecla simulada |
| Velocidade da digitação | sim | sim | gravação provada com tecla simulada |
| Cor 1, cor 2 e cor automática (arco-íris) | sim | sim | parâmetros do efeito (sem gravação própria) |
| Velocidade dos efeitos do app | sim (multiplicador) | sim (0,25 a 3) | parâmetro do efeito |
| Efeito de digitação por cima de outro efeito | sim | sim | mesma gravação dos efeitos |
| Perfis de luz salvos com nome | sim | sim (até 24) | só arquivo de preferências |
| Animação feita pelo usuário | editor quadro a quadro | sequência dos presets de cor fixa salvos, com transição | gravação igual à dos efeitos |
| Pintar tecla por tecla | vira média por zona | não se aplica: o teclado tem 4 zonas, a cor é por zona | - |
| Barra de luz traseira | só no Helios PH16-71 | não: o PHN16-72 informa `lightbar_type = 1`, ainda não mapeado | não testado |

Resumo: 5 efeitos do teclado + 16 efeitos tocados pelo app no RaptorSense; os 21 entraram e
nenhum foi recusado pelo firmware. Cada atualização das 4 zonas levou de 13 a 42 ms
(o RaptorSense manda 10 por segundo; aqui também).

Rótulos pendentes:
- **Direção:** os fontes do RaptorSense (que vêm do módulo Linux) dizem 1 = direita para a
  esquerda e 2 = esquerda para a direita; é o que a tela usa. No Nitro deles a direção ainda
  consta como "a conferir". Falta confirmar a olho neste teclado.
- **Velocidade 1-9:** os fontes não dizem qual ponta é a rápida no teclado de 4 zonas (no
  teclado por tecla do Helios, outro protocolo, 0 é o mais rápido; na Onda do Helios por WMI,
  10 pareceu mais rápido que 0). Só a olho.

## Ajustes do serviço da Acer: gravação (21/11/2026, noite)

`docs/evidencias/syscheck-20261121.txt`: cada ajuste foi lido, gravado com o valor oposto,
lido, devolvido ao original e lido de novo.

| Ajuste | Resultado |
|---|---|
| LCD Overdrive | gravação confirmada e restaurada |
| Som e animação de boot | gravação confirmada e restaurada |
| Teclas de aderência | gravação confirmada e restaurada |
| Tecla Windows e menu | gravação confirmada e restaurada |
| Apagar a luz do teclado após 30 s | gravação confirmada e restaurada |
| Battery Boost | o serviço respondeu, mas o valor não mudou (testado na tomada): tratado como só leitura |
| Modo de GPU, logo de boot | nunca gravados (risco de ficar sem vídeo) |

## Iluminação: paridade completa com o RaptorSense no PHN16-72 (22/11/2026)

Fonte do lado RaptorSense: `D:\_ref\RaptorSense` 1.8.9 (lista `Effects.Nitro`, `MainWindow.cs`, `Automation/`, `StartupShow.cs`).
Prova no hardware: `docs/evidencias/lightproof-20261122.txt` (`--lightproof`, 36 de 36; prefs temporário, ventoinha lida Auto antes e depois, teclado restaurado em cores fixas).
"Provado" = o firmware devolveu na leitura o que o app gravou. A aparência de cada efeito só o olho confirma.

| Item do RaptorSense | PredatorForge | Prova |
|---|---|---|
| 5 efeitos do próprio teclado (respirar, neon, onda, shifting, zoom), velocidade, direção, brilho | sim, na tela | gravação e leitura de volta (lightproof) |
| Cor fixa por zona (4 zonas) + "Paint zones" | sim: clique nas teclas marca zonas, paleta e hex pintam | lido de volta |
| 16 efeitos feitos para 4 zonas (7 animados, 3 natureza, 2 música, 4 digitação) | sim, todos na tela | cada um tocado e o último quadro enviado == leitura do firmware |
| Cor 1, cor 2, cor automática, velocidade, brilho | sim (só os controles que o efeito usa aparecem) | idem |
| Digitação por cima de outro efeito | sim | gravação confirmada |
| Animação do usuário | sequência dos perfis de cor fixa (não há editor quadro a quadro) | lido de volta |
| Perfis salvos com nome (salvar/carregar/apagar) | sim, até 24 | `Settings.Edit/Read` sob lock |
| Prévia ao vivo no teclado desenhado | sim; mesmo `ZoneStreamer` que escreve no teclado; efeitos do próprio teclado têm prévia aproximada (dito na tela) | tela == quadro enviado em 8 a 12 de 12 amostras por efeito; teste de igualdade em `--selftest` |
| "Controlling the keyboard / Preview only" | sim (interruptor "Controlar o teclado") | só prévia: teclado inalterado (lido) |
| Show de luzes ao abrir | sim (desligado por padrão) | show toca e devolve a luz salva (lido) |
| Botão "Hand back" (onda de fábrica) | sim | aceito |
| Apagar luzes (regra "Lights off") | sim | 4 zonas lidas como 000000 |
| Automações de luz: programa aberto, bateria, tomada, som, sem uso | sim, até 12 regras, a primeira que vale ganha | regra de energia aplicada e removida, lido |
| Automação "tela desligada" | sim: gatilho `screen_off` via `WM_POWERBROADCAST` (`GUID_CONSOLE_DISPLAY_STATE`) | lógica provada em `--selftest`; evento real de tela desligando pendente de observação a olho |
| Galeria com busca, favoritos e miniaturas | sim: busca ao vivo, filtros por categoria/favoritos, faixa de prévia de 4 zonas por efeito e chave física `RockerSwitch` de favorito (sem estrela) | UI implementada e compilada; aparência e uso a olho pendentes |
| Efeitos Ambient/Patterns/Space/Retro/Sci-fi/Celebrations/Handy | não se aplica: no RaptorSense são só do teclado por tecla (Helios); o teclado de 4 zonas tem a lista acima | - |
| Barra de luz | não: `lightbar_type = 1` sem mapa | não testado |
| Tecla Predator / tecla de modo | não: precisa do dono apertando a tecla | não testado |

Limites: o layout desenhado do teclado vem do PH16-71 (teclas e limites das zonas 315/630/950); neste PC isso só se confere a olho (zonas 1 a 3 no bloco principal, zona 4 = setas + bloco numérico). A direção (1 = direita para a esquerda) e qual ponta da velocidade é rápida seguem pendentes a olho.

### Teclado desenhado: ABNT2 e pendência das zonas (22/11/2026)

O desenho agora é ABNT2 por padrão (tecla `\ |` ao lado do Shift esquerdo, `/ ?` ao lado do Shift direito, `Ç`, `´`, `~`, `[`, `]`, Enter em L, Alt Gr, vírgula no bloco numérico), com ANSI como alternativa (seletor "Layout desenhado" na tela; `KeyboardLayoutName` em `prefs.json`).
Só o desenho muda; as 4 zonas do hardware são as mesmas.

**Pendente para validacao em hardware:**
1. Fronteira das zonas: o firmware não informa quais teclas cada zona acende, então não dá para confirmar sem olhar. Rode como administrador
   `PredatorForge.exe --kbzones FF0000,00FF00,0000FF,FFFFFF 100` e veja onde termina o vermelho, o verde, o azul e onde começa o branco; depois `--kbzones restore`. O desenho assume zonas 1 a 3 no bloco principal (cortes em 315, 630 e 950 unidades do layout) e zona 4 nas setas e no bloco numérico (`KeyboardLayout.ZoneStarts`). Se divergir, informe as teclas-limite e o valor é ajustado.
2. Bloco numérico: a vírgula está no lugar do ponto; a tecla extra de ponto do ABNT2 numérico não foi desenhada (posição não confirmada). A largura das teclas da fileira Z é um pouco menor para caber as 12 teclas entre os Shifts.
