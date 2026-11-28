<div align="center">

<img src="docs/showcase/hero-banner.svg" alt="PredatorForge — Native Acer Predator Control Center" width="100%"/>

<br/><br/>

# PredatorForge

**Centro de controle nativo, ultraleve e open-source para notebooks Acer Predator no Windows 11.**  
*Substitui o PredatorSense pesado por um único executável .NET 8 WPF com acesso direto ao Acer WMI, motor RGB 4 Zonas 1:1, curvas de ventoinha com histerese e Overlay Gamer de FPS seguro para anti-cheat.*

<p>
  <a href="https://github.com/Paulothedeveloper/PredatorForge/releases"><img src="https://img.shields.io/badge/release-v2.6.0-F2542D?style=for-the-badge" alt="Release v2.6.0"/></a>
  <img src="https://img.shields.io/badge/Windows-11%20x64-1C1A17?style=for-the-badge&logo=windows11&logoColor=ECE6DA" alt="Windows 11 x64"/>
  <img src="https://img.shields.io/badge/.NET%208-WPF%20Native-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 8 WPF"/>
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-GPL--3.0-6BD18F?style=for-the-badge" alt="GPL-3.0"/></a>
</p>

<p>
  <a href="#-interface-real-forge-ui-v2">Interface</a> ·
  <a href="#-por-que-predatorforge">Por que usar</a> ·
  <a href="#-recursos-completos">Recursos</a> ·
  <a href="#-overlay-gamer-de-fps--benchmark">Overlay FPS</a> ·
  <a href="#-instalação-rápida">Instalação</a> ·
  <a href="#-perguntas-frequentes-faq">FAQ</a> ·
  <a href="https://github.com/Paulothedeveloper/FrameForge">FrameForge</a>
</p>

</div>

---

## Interface Real (Forge UI v2)

<div align="center">
  <img src="docs/showcase/Dash.png" alt="PredatorForge v2.6.0 — Painel Principal" width="96%"/>
  <p><sub><b>Painel Principal (v2.6.0)</b> — Perfis térmicos instantâneos, telemetria CPU/GPU/Ventoinhas, gráfico ao vivo e acesso rápido ao Overlay de FPS.</sub></p>
</div>

<table>
  <tr>
    <td align="center" width="50%">
      <img src="docs/showcase/Light.png" alt="Iluminação 4 Zonas 1:1 com teclado ao vivo" width="100%"/><br/>
      <sub><b>Iluminação 4 Zonas (149 Efeitos)</b> — Teclado ABNT2/ANSI ao vivo com projeção 1:1 idêntica aos LEDs físicos</sub>
    </td>
    <td align="center" width="50%">
      <img src="docs/showcase/Fans.png" alt="Ventoinhas com Curva Mista e Histerese" width="100%"/><br/>
      <sub><b>Ventoinhas & Curvas</b> — Sensor misto (Max CPU/GPU) + Histerese (0–8 °C) contra oscilação de ruído</sub>
    </td>
  </tr>
  <tr>
    <td align="center" width="50%">
      <img src="docs/showcase/Sensors.png" alt="Sensores estilo HWMonitor sem travamento" width="100%"/><br/>
      <sub><b>Sensores Estilo HWMonitor</b> — Árvore completa de hardware com Mín/Máx, pausa e exportação CSV</sub>
    </td>
    <td align="center" width="50%">
      <img src="docs/showcase/Settings.png" alt="Ajustes, Overlay Gamer e Atualizações" width="100%"/><br/>
      <sub><b>Ajustes & Overlay Gamer</b> — Customização total do HUD, 4 cantos em 1 clique, 6 idiomas e tutorial guiado</sub>
    </td>
  </tr>
</table>

---

## Por que PredatorForge?

Softwares originais de fabricante rodam dezenas de serviços em segundo plano, telemetria e janelas Chromium pesadas só para trocar um perfil térmico ou mudar a cor do teclado. O **PredatorForge** entrega controle real de hardware em uma interface nativa, instantânea e sem bloat:

| Comparativo | PredatorForge (`v2.6.0`) | Suíte OEM padrão |
| :--- | :---: | :---: |
| **Interface nativa `.NET 8 WPF` sem Chromium** | Sim | Não |
| **Serviços pesados em segundo plano / telemetria** | Zero | Vários |
| **Curva de ventoinha mista (Max CPU/GPU) + Histerese** | Sim (`0–8 °C`) | Limitado |
| **Catálogo 4 Zonas 1:1 com prévia fiel ao teclado físico** | 149 efeitos | Básico |
| **Overlay Gamer de FPS sem injeção de DLL (ETW DXGI)** | Integrado | Não |
| **Gravador de Benchmark de FPS em CSV (1% / 0.1% Low)** | Integrado | Não |
| **Código aberto auditável (`GPL-3.0-or-later`)** | Sim | Não |

---

## Recursos Completos

### Controle Térmico, Ventoinhas & Cérebro Automático
- **Acer WMI Direto:** alternância instantânea entre **Silencioso**, **Equilibrado**, **Desempenho** e **Turbo** diretamente pela interface `AcerGamingFunction`.
- **Curvas Personalizadas com Histerese:** escolha a fonte térmica (`Max(CPU, GPU)`, `CPU` ou `GPU`) e ajuste a histerese (`0–8 °C`) para eliminar o sobe-e-desce irritante das ventoinhas.
- **Cérebro Térmico (Auto-Perfil):** troca automática de perfil conforme o aplicativo em foco (regras personalizadas por `.exe`) ou carga sustentada de CPU/GPU com cooldown configurável.
- **SafetyGuard:** proteção térmica integrada que impede gravações inseguras e mantém bloqueados registradores sensíveis (GPU MUX e logo de boot).

### Motor RGB 4 Zonas (Paridade 1:1 com o Hardware)
- **149 Efeitos Compatíveis com 4 Zonas:** inclui **8 animações exclusivas Signature 4Z** (*Hyperdrive*, *Cyberpulse*, *Forge Anvil*, *Aurora Ribbon*, *Knight Turbo*, *Storm Cell*, *Reactor Core*, *Prism Cascade*), 16 efeitos Nitro 4Z, modos reativos a áudio/teclas e modos de firmware.
- **Prévia Fiel ao Teclado Físico:** todas as miniaturas da Galeria e o teclado ABNT2/ANSI na tela renderizam exatamente a projeção de 4 zonas enviada ao controlador físico.
- **Regras Automáticas de Iluminação:** mude o visual do teclado automaticamente por aplicativo aberto, bateria ou faixa de temperatura.

### Overlay Gamer de FPS & Benchmark
- **100% Seguro para Anti-Cheat:** utiliza Windows Kernel ETW (`Microsoft-Windows-DXGI`) com **zero injeção de DLL** (compatível com Vanguard, Easy Anti-Cheat e BattlEye).
- **Métricas ao Vivo:** **FPS**, **1% Low**, **Frametime (ms)** com gráfico sparkline de 48 quadros, **CPU/GPU (°C, %, MHz)**, **RAM**, **Ventoinhas (RPM)**, **Ping (`1.1.1.1`)**, perfil ativo e alerta térmico proativo (`HOT`).
- **Personalização Total:** alterne entre **Gamer Pro** e **Barra Compacta**, escolha exatamente quais métricas exibir, 5 cores de destaque, 3 escalas, opacidade (`45–100%`), modo **Click-Through** e **4 botões de canto** (`Sup. Esq / Dir / Inf. Esq / Dir`) ou arraste livre.
- **Benchmark CSV estilo CapFrameX (`Ctrl+Shift+R`):** grava a sessão e calcula **FPS Médio, 1% Low, 0.1% Low, Avg ms e P99 ms** em `Documentos\PredatorForge\Benchmarks\`.

### Sensores HWMonitor, Bateria & UX
- **Árvore Completa de Sensores:** alimentada por `LibreHardwareMonitorLib` com isolamento de I/O lento (zero travamentos na interface), reset de Mín/Máx, pausa e exportação CSV.
- **Saúde da Bateria:** desgaste %, capacidade de fábrica vs atual (Wh), ciclos, voltagem e limitador de carga em 80%.
- **Onboarding & Idiomas:** tutorial interativo de 4 passos na primeira abertura, verificador de atualização em 1 clique e **6 idiomas** (`pt-BR`, `en`, `es`, `fr`, `de`, `zh-Hans`).

---

## Atalhos Globais

| Atalho | Ação |
| :---: | :--- |
| `Ctrl + Shift + O` | Liga / desliga o Overlay Gamer de FPS em qualquer jogo |
| `Ctrl + Shift + R` | Inicia / para a gravação de Benchmark de FPS em CSV |

---

## Instalação Rápida

### Requisitos
- **Windows 11 (x64)** — projetado e validado no **Acer Predator Helios Neo 16 (PHN16-72)**; funciona em modo Monitor em qualquer outro PC Windows.
- [.NET 8 Desktop Runtime (x64)](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)
- Privilégios de Administrador (exigidos pela interface Acer WMI e pelo provedor ETW DXGI).

### Compilar e Instalar a partir do Código-Fonte
```powershell
git clone https://github.com/Paulothedeveloper/PredatorForge.git
cd PredatorForge
dotnet publish PredatorForge.csproj -c Release -r win-x64 --no-self-contained -o bin\Release\publish-ready
.\INSTALAR-PREDATORFORGE.bat
```

O instalador substitui versões anteriores em `%LOCALAPPDATA%\Programs\PredatorForge` sem acumular arquivos, cria o atalho no Menu Iniciar e abre o aplicativo.

### Auto-Teste Não-Destrutivo
```powershell
$env:__COMPAT_LAYER = 'RunAsInvoker'
.\bin\Release\publish-ready\PredatorForge.exe --selftest
```

---

## Perguntas Frequentes (FAQ)

<details>
<summary><b>O Overlay de FPS pode causar banimento em jogos competitivos?</b></summary>
<br/>
Não. O PredatorForge não injeta DLL nem faz hook dentro do processo do jogo. A leitura de quadros usa o canal oficial de telemetria do kernel do Windows (<code>Microsoft-Windows-DXGI</code> ETW) e o HUD é uma janela WPF independente sobreposta.
</details>

<details>
<summary><b>Preciso desinstalar o PredatorSense?</b></summary>
<br/>
Não é obrigatório, mas dois programas escrevendo perfil térmico e ventoinhas ao mesmo tempo competem entre si. O PredatorForge inclui a opção em <b>Ajustes</b> para fechar janelas concorrentes do PredatorSense automaticamente.
</details>

<details>
<summary><b>Como mudo a posição do Overlay na tela?</b></summary>
<br/>
Em <b>Ajustes → Overlay Gamer</b> você pode clicar em <code>Sup. Esq</code>, <code>Sup. Dir</code>, <code>Inf. Esq</code> ou <code>Inf. Dir</code> para posicionar instantaneamente (mesmo com Click-Through ligado), ou desativar o <b>Click-Through</b> e arrastar o painel livremente com o mouse.
</details>

<details>
<summary><b>Funciona em outros notebooks Acer além do PHN16-72?</b></summary>
<br/>
Sim. Modelos com a mesma interface <code>AcerGamingFunction</code> WMI ganham controle térmico/ventoinhas; se o firmware não estiver presente, o PredatorForge entra graciosamente em modo Monitor (Sensores, Sistema, Bateria e Overlay de FPS continuam 100% funcionais).
</details>

---

## Família Forge & Licença

- **Projeto irmão:** [**FrameForge**](https://github.com/Paulothedeveloper/FrameForge) — Otimizador universal e 100% reversível para Windows 7/10/11 (MIT).
- **Licença:** [GNU General Public License v3.0 or later (`GPL-3.0-or-later`)](LICENSE).
- **Avisos de Terceiros:** `LibreHardwareMonitorLib` (MPL-2.0) e `NAudio` (MIT) — veja [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
