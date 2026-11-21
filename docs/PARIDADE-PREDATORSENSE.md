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
| Voltar a Auto ao sair, recuperar apos crash | sim (servico) | sim (servico) | sim ao sair; **morte forcada so na proxima abertura** | guarda externo | baixo |
| Monitor de temperatura, carga, rpm | sim | sim | sim | GetGamingSysInfo + LHM | nenhum |
| Teclado 4 zonas, cor fixa | sim | sim (Nitro AN515-57) | **nao** | SetGamingLED -> SetGamingKBBacklight -> SetGamingRgbKb por zona | baixo (so cor) |
| Teclado, efeitos (respirar, onda, neon, zoom) e brilho | sim | sim (Nitro) | **nao** | SetGamingKBBacklight no mesmo ciclo | baixo |
| Teclado por tecla | nao neste modelo | sim (PH16-71, HID Chicony) | nao se aplica | este PC nao tem o teclado 04F2 | - |
| Barra de luz / logo | a conferir neste modelo | sim (PH16-71) | nao | SetGamingLED* | baixo |
| Tecla Predator (abrir o app) e tecla de modo | sim | sim (HID 0x88, PH16-71) | **nao** | sondar HID e AcerGenericEvent | nenhum na leitura |
| Limite de carga 80 % | sim | nao | sim | BatteryControl | baixo |
| Calibracao de bateria | sim | nao | codigo existe, sem tela | SetBatteryFunctionData | medio (ciclo completo) |
| LCD Overdrive | sim | nao | **nao** | um dos misc 0x01-0x10 | baixo (reversivel) |
| Som e animacao de boot | sim | nao | **nao** | misc | baixo |
| Carga USB com o PC desligado | sim | nao | **nao** | misc | baixo |
| Trava da tecla Windows / teclas de aderencia | sim | nao | **nao** | misc ou AcerGenericMethod | baixo |
| Modo de GPU (Optimus / so dedicada) | sim, pede reinicio | nao | **nao** | AcerBiosConfigurationTool ou NVAPI | **alto**: erro pode deixar sem video |
| Overclock de CPU / GPU | sim (Turbo) | marcado "nao tocar" | nao | SetCPUOverclockingProfile / NVAPI | **alto**, e este PC ja reinicia sozinho |
| Perfil por aplicativo | sim | sim (automacoes) | parcial ("Brain") | proprio | nenhum |
| Bluelight Shield | sim | nao | nao | fora do firmware (cor do Windows) | nenhum |
| Efeitos de teclado por audio / digitacao | parcial | sim | nao | proprio, sobre o caminho de zonas | baixo |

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
