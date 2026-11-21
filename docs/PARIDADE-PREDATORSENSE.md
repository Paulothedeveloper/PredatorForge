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
