# PredatorForge v2.1.0

Substituto **livre e gratuito**, leve e sem bloat do **PredatorSense / NitroSense** para
notebooks **Acer Predator e Nitro**. Nascido no **Helios Neo 16 PHN16-72** (i9-14900HX /
RTX 4070 Laptop), com modo monitor gracioso em qualquer outro modelo. Controle térmico completo,
iluminação avançada e telemetria ao vivo direto pela interface **ACPI-WMI oficial da Acer**
(`AcerGamingFunction`) e `AcerAgentService`, sem driver de kernel.

> "Predator" é marca da Acer. Código licenciado sob **GPL-3.0-or-later** (ver `THIRD_PARTY_NOTICES.md`).

C#/.NET 8 · WPF · `LibreHardwareMonitorLib` (MPL-2.0) · `NAudio.Wasapi` (MIT) · `System.Management`.

## Recursos (v2.1.0)

**Controle térmico e segurança**
- Perfis térmicos: Silencioso, Equilibrado, Performance, Turbo e Eco (filtrados pela capacidade do SKU).
- Ventoinhas: **Automático**, **Turbo** e **Personalizado** (curva arrastável com piso de segurança `< 25%` hachurado e linha de proteção térmica a `90 °C`, sempre visível junto à telemetria CPU/GPU e marca hexagonal girando pelo RPM).
- `SafetyGuard` + `ExternalGuard`: piso de RPM, watchdog de temperatura crítica e devolução automática ao sair ou após encerramento forçado.
- **Desempenho automático (`ThermalBrain`) configurável:** escolha do perfil em carga alta, perfil ao acalmar, gatilho de CPU (%), cooldown e regras explícitas de **Perfil por aplicativo**.
- **Sistema:** toggles do `AcerAgentService` (LCD Overdrive, som de boot, trava tecla Windows, teclas de aderência, apagar luz em 30 s) com leitura de confirmação; modo de GPU e logo de boot mantidos somente leitura por segurança.
- **Bateria:** limite de carga 80 % + saúde completa (desgaste %, capacidade projeto/atual, ciclos, voltagem, taxa).

**Iluminação RGB (147 efeitos + Galeria 60 fps)**
- Motor completo de **147 efeitos** em 13 categorias (portado do `RaptorSense.Core`, GPL-3.0-or-later), renderizado a **60 fps** no teclado ABNT2/ANSI na tela e projetado de forma vívida para as **4 zonas físicas do PHN16-72** via `ProjectToFourZones` / `KbZones` WMI.
- **Galeria (147) animada ao vivo** em `WriteableBitmap` (culling por viewport, áudio e digitação simulados, `Tocar todos`, busca e favoritos sem estrelas).
- **Roda de cores HSV**, R/G/B, Hex, perfis salvos, show de abertura e **automações** (app aberto, bateria, tomada, som, ociosidade e **tela desligada**).

**Telemetria e interface (Forge UI v2)**
- **Sensores** (HWMonitor): leitura 100 % assíncrona fora da thread da UI, lista virtualizada com busca, filtros por categoria de hardware, faixas de calor e exportação **CSV**.
- **Sistema** (CPU-Z): CPU, RAM, placa-mãe, BIOS, GPU, SO e diagnósticos somente leitura (ausência de sensor de CPU e limites/throttle da GPU).
- **Interface Forge UI v2:** carvão `#121110`, papel `#ECE6DA`, Brasa `#F2542D`, `Chakra Petch` local, navegação reconstruída com ícones geométricos próprios, `ComboBox` escuro global, `RockerSwitch` físico (I/O), **abertura gamer 60 fps da turbina** e **6 idiomas** (`pt-BR`, `en`, `es`, `fr`, `de`, `zh-Hans`).

## Build e Instalação

```powershell
dotnet build -c Release
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o bin\Release\publish-ready
```

Para instalar ou atualizar no Menu Iniciar (encerrando a instância anterior automaticamente): execute `INSTALAR-PREDATORFORGE.bat` como Administrador.

## Verificação (sem hardware)

```powershell
PredatorForge.exe --selftest
```
