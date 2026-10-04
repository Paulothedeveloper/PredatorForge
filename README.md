# PredatorForge

Substituto **livre e gratuito**, leve e sem bloat do **PredatorSense / NitroSense** para
notebooks **Acer Predator e Nitro**. Nascido no **Helios Neo 16 PHN16-72** (i9-14900HX /
RTX 4070 Laptop), feito para servir qualquer modelo da linha. Controle térmico completo +
telemetria ao vivo (CPU-Z + HWMonitor embutidos), direto pela interface **ACPI-WMI oficial
da Acer** — sem driver de kernel.

> "Predator" é marca da Acer. Nome de trabalho; renomear a casca antes de distribuir/vender.

C#/.NET 8 · WPF · `LibreHardwareMonitorLib` · `System.Management`. Requer admin
(manifest `requireAdministrator`) para a WMI Acer e sensores.

## Recursos

**Controle (via Acer WMI, provado no hardware)**
- Perfis térmicos: Quiet / Balanced / Performance / Turbo / Eco (só os suportados pelo SKU, via máscara `0x0A`).
- Ventoinhas: **Automático** (curva proporcional própria temp→duty, 3 presets + editor gráfico arrastável), Turbo, Personalizado (sliders CPU/GPU).
- `SafetyGuard`: piso de RPM + watchdog (temp crítica → fans Turbo) sempre ativo.
- `ThermalBrain` app-aware (perfil sobe com app pesado/carga; opcional).
- Bateria: limitador de carga 80% (saúde) via WMI `BatteryControl`.

**Telemetria (igual+melhor que CPU-Z / HWMonitor)**
- Painel: cards CPU/GPU (temp colorida, carga, fan RPM, clock, hotspot) + **gráfico ao vivo** com histórico de **temperatura e carga** (alternável).
- **Sensores** (HWMonitor): árvore completa de sensores LHM com colunas **Atual / Mín / Máx** + exportar log **CSV**.
- **Sistema** (CPU-Z): CPU (nome/cores/threads/cache), RAM (slots/velocidade), placa-mãe, BIOS, GPU, SO.
- **Bateria**: saúde (desgaste %, capacidade projeto/atual, ciclos, voltagem, taxa, estado).

**Iluminação (RGB)**
- Seletor de cor via **Windows LampArray** (`Windows.Devices.Lights`) nos modelos Acer que expõem o padrão.
- No PHN16-72 (canal proprietário fechado via Embedded Controller) aponta o PredatorSense — ver [docs/RGB.md](docs/RGB.md) para o mecanismo reversado.

**App**
- Identidade própria (Bebas Neue + Inter + laranja `#FF5C00`, dark), titlebar custom, splash, motion, tray, iniciar-com-Windows, instância única.
- Multi-modelo gracioso: sem firmware Acer → modo **monitor** (Sensores + Sistema seguem funcionando).

## Build

```
dotnet build -c Release
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false
```

Modos de diagnóstico (headless, elevado): `--probe` (lê estado + write seguro fans→Auto),
`--discover` (sweep de misc), `--render <Painel>` (renderiza um painel para PNG em `%TEMP%`),
`--selftest` (interpolação da curva).

## Interface Acer WMI (reversada)

- Namespace `root\wmi`, classe `AcerGamingFunction`, GUID `7A4DDFE7-5B5D-40B4-8595-4408E0CC7F56`.
- **Métodos de INSTÂNCIA** (`ACPI\PNP0C14\APGe_0`) — chamada estática falha "Invalid method parameter(s)".
- Encoding `gmInput`:
  - misc: `controlCode | (value << 8)` (perfil = control `0x0B`; Performance=4 → `0x40B`)
  - fan behavior: `fanBitmap | (cpuMode << 16) | (gpuMode << 22)` (CPU=0x1, GPU=0x8; 1=Auto 2=Turbo 3=Custom; both-auto=`0x410009`)
  - fan speed: `fanId | (percent << 8)` (CPU=1, GPU=4; firmware arredonda ~10%)
  - saída: byte 0 = status (0 = OK)
- Sensores EC: `GetGamingSysInfo` cmd `(sensorId<<8)|0x01`, valor em bits 8–23. CPU temp=0x01, CPU fan=0x02, ext=0x03, GPU fan=0x06, GPU temp=0x0A.

## Segurança

Todo WRITE passa pelo `SafetyGuard` (piso de RPM, watchdog de temperatura, `ToAuto()`).
Instância única (Mutex) evita dois processos disputando o EC.

## Roadmap

- GPU overclock (NVAPI, com clamps — teste isolado).
- Correlação dos toggles misc avançados (USB charging / LCD overdrive / boot).
- RGB confiável no canal EC proprietário (ver docs/RGB.md).
- Distribuição: instalador + updater.
