# RGB do teclado — mecanismo reversado (PHN16-72)

Estado: **mecanismo mapeado, controle confiável pendente.** A cor mudou uma vez em teste
(azul), provando que é possível, mas a aplicação não é determinística ainda.

## Arquitetura real

O teclado do PHN16-72 **não** é controlável por HID direto nem é LampArray:

- Device = `AcerECKeyboard` (4 zonas), dirigido pelo **Embedded Controller (EC)**.
- Quem escreve = o serviço Win32 **`AcerLightingService.exe`**
  (`C:\Windows\System32\DriverStore\FileRepository\predatorservice.inf_amd64_*\`), que tem
  **backend OpenRGB bundlado** (strings "Acer OpenRGB Client", "startupOpenRGB", magic `ORGB`;
  logs em `C:\ProgramData\OEM\AcerLightingService\Log\SISTEMA_AcerOpenRGB_*.log`).
- PredatorSense é **UWP** (`ULICTekInc.PredatorSenseforNotebook`), sandboxed → fala com o
  serviço por IPC (pipe/ALPC) → serviço escreve o EC.
- Config persistida em **`C:\ProgramData\OEM\AcerLightingService\LightingProfile\LightingProfile.ini`**:
  - `[AcerECKeyboard Device] ActiveMode=2` (STATIC)
  - `[AcerECKeyboard Device_STATIC] color=0Xrrggbb` (ordem **RGB** confirmada), `brightness`, `color_mode=2`.

## O que foi descartado (com prova)

- **HID vendor** (`PIXA3807` COL04, feature 0x42/257B): é o **touchpad** PixArt, não o teclado.
- **LampArray WinRT** (`Windows.Devices.Lights`): `0 devices` neste SKU (o teclado não expõe o padrão).
- **WMI** (`SetGamingKBBacklight`): não mexe.
- **OpenRGB server standalone** (porta 6742): enumera o `AcerECKeyboard` (modos Direct/STATIC/WAVE/...)
  mas **não escreve o HW** — o AcerLightingService é autoritativo (pará-lo → teclado apaga).
- **frida** (hook dos serviços, não são PPL): a cor é ALPC/NDR-marshalled + EC, não aparece em
  WriteFile/DeviceIoControl/send userspace.

## Pista para fechar

O caminho é pela **config + gatilho do próprio serviço** (INI STATIC + reaplicar), ou reverter
o protocolo IPC pipe→serviço. Precisa de RE em ambiente isolado — **não** brute-force no PC em
uso (reiniciar o AcerPixyService reseta o perfil térmico; reiniciar serviços prende a cor num estado).

Scripts de investigação: `scratchpad/rgb-ini.py`, `rgb-hook.js`, `rgb-capture.py` (frida por PID).
