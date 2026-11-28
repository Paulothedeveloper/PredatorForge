<div align="center">

<img src="docs/showcase/hero-banner.svg" alt="PredatorForge — Native Acer Predator Control Center" width="100%"/>

<br/><br/>

[![Version](https://img.shields.io/badge/release-v2.6.0-F2542D?style=for-the-badge)](https://github.com/Paulothedeveloper/PredatorForge/releases)
[![Platform](https://img.shields.io/badge/Windows-11%20x64-1C1A17?style=for-the-badge&logo=windows11&logoColor=ECE6DA)](https://github.com/Paulothedeveloper/PredatorForge)
[![Stack](https://img.shields.io/badge/.NET%208-WPF%20Native-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![License](https://img.shields.io/badge/License-GPL--3.0-6BD18F?style=for-the-badge)](LICENSE)

**Substituto nativo, leve e open-source do PredatorSense/NitroSense para notebooks Acer Predator.**  
Controle térmico via Acer WMI, curvas de ventoinha com histerese, motor RGB 4 zonas 1:1 e Overlay Gamer de FPS 100% seguro para anti-cheat.

[Recursos](#-recursos-principais) · [Interface](#-interface-forge-ui-v2) · [Atalhos](#-atalhos-globais) · [Instalação](#-instalação-rápida) · [FrameForge](https://github.com/Paulothedeveloper/FrameForge)

</div>

---

## Interface Forge UI v2

<table>
  <tr>
    <td align="center" width="50%">
      <img src="docs/showcase/Dash.png" alt="Painel principal PredatorForge" width="100%"/><br/>
      <sub><b>Painel Principal</b> — Perfis térmicos, gráfico ao vivo e botão rápido do Overlay FPS</sub>
    </td>
    <td align="center" width="50%">
      <img src="docs/showcase/Light.png" alt="Iluminação 4 Zonas" width="100%"/><br/>
      <sub><b>Iluminação 4 Zonas</b> — 149 efeitos compatíveis com projeção 1:1 no hardware</sub>
    </td>
  </tr>
  <tr>
    <td align="center" width="50%">
      <img src="docs/showcase/Fans.png" alt="Ventoinhas e Curvas" width="100%"/><br/>
      <sub><b>Ventoinhas & Curvas</b> — Sensor misto (Max CPU/GPU) + Histerese (0–8 °C)</sub>
    </td>
    <td align="center" width="50%">
      <img src="docs/showcase/Sensors.png" alt="Sensores estilo HWMonitor" width="100%"/><br/>
      <sub><b>Sensores ao Vivo</b> — Árvore completa estilo HWMonitor sem travar a interface</sub>
    </td>
  </tr>
</table>

---

## Recursos Principais

| Módulo | O que entrega |
| :--- | :--- |
| **Controle Térmico & WMI** | Troca instantânea entre **Silencioso, Equilibrado, Desempenho e Turbo** direto no firmware `AcerGamingFunction`, com trava de segurança (`SafetyGuard`). |
| **Ventoinhas + Histerese** | Modo Auto, Turbo, Fixo ou **Curvas Personalizadas** com escolha de sensor (`Max(CPU, GPU)`, `CPU`, `GPU`) e histerese configurável (`0–8 °C`). |
| **Cérebro Térmico** | Troca automática de perfil por aplicativo em foco (regras por `.exe`) ou por carga sustentada de CPU/GPU com cooldown configurável. |
| **Teclado 4 Zonas (1:1)** | **149 efeitos compatíveis** (8 animações exclusivas *Signature 4Z*, 16 efeitos Nitro 4Z, reativos a áudio/teclas e firmware) com prévia idêntica aos LEDs físicos. |
| **Overlay Gamer de FPS** | **Zero injeção de DLL** (ETW `Microsoft-Windows-DXGI`, seguro para Vanguard/EAC/BattlEye). FPS, 1% Low, gráfico de Frametime, CPU/GPU/RAM/Fans, Ping, alerta `HOT`, **Click-Through** e **4 cantos em 1 clique** (ou arraste livre). |
| **Benchmark FPS CSV** | Gravação estilo CapFrameX (`Ctrl+Shift+R`) com **FPS Médio, 1% Low, 0.1% Low e P99 ms** salvos em `Documentos\PredatorForge\Benchmarks\`. |
| **Tutorial & Idiomas** | Tutorial interativo de 4 passos na primeira abertura, verificador de atualização no GitHub e **6 idiomas** (`pt-BR`, `en`, `es`, `fr`, `de`, `zh-Hans`). |

---

## Atalhos Globais

| Atalho | Ação |
| :---: | :--- |
| `Ctrl + Shift + O` | Liga / desliga o Overlay Gamer de FPS |
| `Ctrl + Shift + R` | Inicia / para a gravação de Benchmark de FPS em CSV |

---

## Instalação Rápida

**Requisitos:** Windows 11 (x64) · [.NET 8 Desktop Runtime (x64)](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) · Privilégios de Administrador (para Acer WMI e ETW DXGI).

```powershell
git clone https://github.com/Paulothedeveloper/PredatorForge.git
cd PredatorForge
dotnet publish PredatorForge.csproj -c Release -r win-x64 --no-self-contained -o bin\Release\publish-ready
.\INSTALAR-PREDATORFORGE.bat
```

### Auto-teste automatizado (não-destrutivo)
```powershell
$env:__COMPAT_LAYER = 'RunAsInvoker'
.\bin\Release\publish-ready\PredatorForge.exe --selftest
```

---

## Família Forge & Licença

- **Projeto irmão:** [**FrameForge**](https://github.com/Paulothedeveloper/FrameForge) — Otimizador universal e reversível para Windows 7/10/11 (MIT).
- **Licença:** [GNU General Public License v3.0 or later (GPL-3.0-or-later)](LICENSE).
- **Créditos de terceiros:** `LibreHardwareMonitorLib` (MPL-2.0) e `NAudio` (MIT) — detalhes em [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
