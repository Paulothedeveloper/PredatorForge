# Third-party notices

## RaptorSense

`src/SafetyGuard.cs` adapts the fan state machine of RaptorSense's `FanController`
(requested mode, safety override with hysteresis, re-apply after the firmware resets the
fans, recover-on-start, release-to-Auto).

- Source: https://github.com/aaronparayil/RaptorSense (commit 2f7a174, release 1.8.9)
- Licence: GPL-3.0-or-later

Because of this, PredatorForge as a whole must be offered under GPL-3.0-or-later, with full
source, whenever it is distributed to anyone else.

`src/RaptorCore/` ports the pure lighting, per-key layout, and audio-simulation engine of
RaptorSense's `RaptorSense.Core` (147 lighting effects across 13 categories, `PhysicalLayout`,
`KeyMap`, `FourZoneLayout.Average`, `DemoAudio`, `BeatDetector`, `SpectrumAnalyzer`), and
`src/Ui/EffectThumbnail.cs` adapts its `EffectThumbnail` live mini-keyboard renderer to WPF.
`src/ZoneEffects.cs`, `src/ZoneStreamer.cs`, and `src/KbZones.cs` likewise follow RaptorSense's
four-zone protocol and streamer design. Hardware I/O remains PredatorForge's `KbZones` + `AcerWmi` + `SafetyGuard`.

## LibreHardwareMonitor

`LibreHardwareMonitorLib` 0.9.6 (hardware sensor telemetry: GPU clocks/temperatures, motherboard, storage, memory, battery, and CPU sensors when kernel access is available).
- Source: https://github.com/LibreHardwareMonitor/LibreHardwareMonitor
- Licence: MPL-2.0 (Mozilla Public License 2.0)

## NAudio

`NAudio.Wasapi` 2.2.1 (loopback capture for the two music effects). Licence: MIT.
https://github.com/naudio/NAudio
