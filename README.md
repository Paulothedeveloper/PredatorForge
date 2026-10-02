# PredatorForge

Substituto leve e sem bloat do PredatorSense/NitroSense para Acer Predator/Nitro
(desenvolvido no **Helios Neo 16 PHN16-72**, i9-14900HX / RTX 4070 Laptop).
Controle de perfil térmico, ventoinhas, RGB e OC + telemetria ao vivo, direto pela
interface **ACPI-WMI oficial da Acer** — sem driver de kernel.

> "Predator" é marca da Acer. Nome de trabalho; renomear a casca antes de distribuir/vender.

## Estado (Fase 1 — motor provado no hardware real)

| Recurso | Via | Status |
|---|---|---|
| Ler modo das fans (CPU/GPU) | Acer WMI `GetGamingFanBehavior` | ✅ `CPU=Auto GPU=Auto` |
| Ler perfil térmico | Acer WMI `GetGamingMiscSetting` 0x0B | ✅ (valor cru ok) |
| **Escrever** (fans→Auto) | Acer WMI `SetGamingFanBehavior` | ✅ status 0 (teste idempotente) |
| Temp GPU | LibreHardwareMonitor (NVAPI) | ✅ ~60 C |
| Temp CPU/sistema | ACPI `MSAcpi_ThermalZoneTemperature` | ✅ ~60 C (sem driver) |
| Temp CPU por core | LHM ring0 | ❌ bloqueado pela *vulnerable-driver blocklist* do Win11 |
| Fan RPM | Acer WMI `GetGamingSysInfo` | 🔎 a decodificar (candidato cmd `0x0201`→4225) |

## Interface Acer WMI (reversada)

- Namespace `root\wmi`, classe `AcerGamingFunction`, GUID `7A4DDFE7-5B5D-40B4-8595-4408E0CC7F56`.
- **Métodos de INSTÂNCIA** (`ACPI\PNP0C14\APGe_0`) — chamada estática falha com "Invalid method parameter(s)".
- Encoding `gmInput`:
  - misc: `controlCode | (value << 8)` (perfil = control `0x0B`)
  - fan behavior: `fanBitmap | (cpuMode << 16) | (gpuMode << 22)` (CPU=0x1, GPU=0x8; modo 1=Auto 2=Turbo 3=Custom; both-auto=`0x410009`)
  - fan speed: `fanId | (percent << 8)` (CPU=1, GPU=4; firmware arredonda em bandas ~10%)
  - saída: byte 0 = status (0 = OK)

## Segurança

Todo WRITE passa pelo `SafetyGuard`: piso de RPM, watchdog de temperatura
(acima do crítico → fans em Turbo automático), e `ToAuto()` sempre disponível.
Teste de escrita real só com supervisão (risco térmico).

## Build / probe

```
dotnet build -c Debug
# self-check headless (elevado): lê estado + faz o write mais seguro (fans->Auto)
PredatorForge.exe --probe   # grava %TEMP%\predatorforge-probe.txt
```
Requer admin (manifest `requireAdministrator`): WMI Acer + sensores.

## Próximo

1. Decodificar fan RPM (`GetGamingSysInfo`) correlacionando com mudança de fan.
2. UI tray + dashboard (temps/RPM/perfil) + controles (perfil/fan/RGB) com clamps.
3. Integrar o cérebro EPP "Mentalidade-Mac" + watchdog anti-trava do PredatorSense.
4. Testar WRITE de perfil/fan com supervisão.
