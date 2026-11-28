<div align="center">

# PREDATORFORGE

**Lightweight, native Acer Predator control center for Windows 11 — direct WMI hardware control, 4-zone RGB engine, custom fan curves, and an anti-cheat-safe Gaming FPS Overlay.**

[![Version](https://img.shields.io/badge/version-2.6.0-F2542D?style=for-the-badge)](https://github.com/Paulothedeveloper/PredatorForge/releases)
[![Platform](https://img.shields.io/badge/platform-Windows%2011%20x64-1C1A17?style=for-the-badge&logo=windows11&logoColor=ECE6DA)](https://github.com/Paulothedeveloper/PredatorForge)
[![Runtime](https://img.shields.io/badge/.NET-8.0%20WPF-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![License](https://img.shields.io/badge/license-GPL--3.0--or--later-4ADE80?style=for-the-badge)](LICENSE)

*Built for **Acer Predator Helios Neo 16 (PHN16-72)** and compatible Acer Gaming WMI laptops.*

</div>

---

## Why PredatorForge?

Stock vendor suites run dozens of background services, telemetry agents, and heavy Chromium shells just to switch a thermal profile or change keyboard lighting. **PredatorForge** replaces that stack with a single, fast, native `.NET 8` WPF executable that talks directly to Acer's `AcerGamingFunction` WMI interface — with strict hardware safety guards and zero bloat.

---

## Core Features

### Thermal & Fan Control
- **Instant Profile Switching:** Quiet, Balanced, Performance, and Turbo directly via Acer Gaming WMI.
- **Multi-Sensor Custom Fan Curves:** Choose your thermal source (`Max(CPU, GPU)`, `CPU`, or `GPU`) with configurable **Hysteresis (`0–8 °C`)** to eliminate annoying fan RPM hunting.
- **Thermal Brain (Auto-Profile):** Automatically switches profiles based on foreground applications (custom per-app rules) or sustained CPU/GPU load with configurable cooldown.
- **Hardware Safety Guard:** Firmware-backed guardrails prevent unsafe writes; read-only sensitive registers (GPU MUX, boot logo) are strictly locked.

### 4-Zone RGB Lighting Engine (1:1 Hardware Parity)
- **149 Curated 4-Zone Effects:** Includes **8 exclusive Signature 4-Zone kinetic animations** (`Hyperdrive`, `Cyberpulse`, `Forge Anvil`, `Aurora Ribbon`, `Knight Turbo`, `Storm Cell`, `Reactor Core`, `Prism Cascade`), 16 Nitro 4-zone effects, audio-reactive & key-reactive modes, and firmware effects.
- **Exact Screen-to-Keyboard Projection:** Every gallery thumbnail and live preview renders the exact 4-zone color projection sent to the physical keyboard controller.
- **Lighting Automation:** Trigger scenes automatically by active app, battery state, or temperature thresholds.

### Anti-Cheat-Safe Gaming FPS Overlay & Benchmark Recorder
- **Zero DLL Injection:** Powered by Windows Kernel ETW (`Microsoft-Windows-DXGI`), safe for Vanguard, Easy Anti-Cheat, and BattlEye.
- **Live Telemetry:** Real-time **FPS**, **1% Low**, **Frametime (ms)** with a 48-frame sparkline graph, **CPU/GPU °C & load**, **RAM**, **Fan RPM**, **Network Ping (`1.1.1.1`)**, active profile, and proactive thermal alert (`HOT` badge).
- **100% Customizable:** Switch between **Gamer Pro** and **Compact Bar**, toggle individual metrics, pick from 5 accent colors, 3 scales, opacity (`45–100%`), **Click-Through mode**, and **1-click corner presets** (`Top-Left`, `Top-Right`, `Bottom-Left`, `Bottom-Right`) or free drag-and-drop.
- **CapFrameX-Style CSV Benchmarks:** Press `Ctrl+Shift+R` anytime to record a session and export **Avg FPS, 1% Low, 0.1% Low, Avg ms, and P99 ms** to `Documents\PredatorForge\Benchmarks\`.

### HWMonitor-Grade Zero-Lag Sensors & UX
- **Thread-Safe Sensor Tree:** Full hardware telemetry powered by `LibreHardwareMonitorLib` with fast/slow I/O separation, Min/Max reset, Pause/Resume, and zero UI freezes.
- **Interactive First-Run Tutorial:** Guided 4-step walkthrough on first launch (replayable anytime from **Settings > About**).
- **6 Languages:** Portuguese (BR), English, Spanish, French, German, and Simplified Chinese.
- **One-Click Update Checker:** Checks the latest GitHub release directly from Settings.

---

## Global Hotkeys

| Shortcut | Action |
| :--- | :--- |
| `Ctrl + Shift + O` | Toggle Gaming FPS Overlay on/off |
| `Ctrl + Shift + R` | Start / Stop FPS Benchmark CSV recording |

---

## Quick Installation

### Requirements
- Windows 11 (x64)
- [.NET 8 Desktop Runtime (x64)](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)
- Administrator privileges (required for Acer WMI hardware access and DXGI ETW FPS monitoring)

### Install from Source
```powershell
git clone https://github.com/Paulothedeveloper/PredatorForge.git
cd PredatorForge
dotnet publish PredatorForge.csproj -c Release -r win-x64 --no-self-contained -o bin\Release\publish-ready
.\INSTALAR-PREDATORFORGE.bat
```

The installer cleanly replaces any running previous version in `%LOCALAPPDATA%\Programs\PredatorForge`, creates the Start Menu shortcut, and launches PredatorForge immediately.

---

## Verification & Self-Test

Run the built-in non-destructive self-test suite (verifies settings serialization, fan curve math, 4-zone RGB projection, localization integrity, and safety guards):

```powershell
$env:__COMPAT_LAYER = 'RunAsInvoker'
.\bin\Release\publish-ready\PredatorForge.exe --selftest
```

---

## License & Third-Party Notices

PredatorForge is free, open-source software licensed under the **GNU General Public License v3.0 or later (GPL-3.0-or-later)**.

- Hardware sensor telemetry uses [LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) (MPL-2.0).
- Audio-reactive lighting uses [NAudio](https://github.com/naudio/NAudio) (MIT).
- See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) for complete attributions.
