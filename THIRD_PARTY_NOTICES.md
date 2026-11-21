# Third-party notices

## RaptorSense

`src/SafetyGuard.cs` adapts the fan state machine of RaptorSense's `FanController`
(requested mode, safety override with hysteresis, re-apply after the firmware resets the
fans, recover-on-start, release-to-Auto).

- Source: https://github.com/aaronparayil/RaptorSense (commit 2f7a174, release 1.8.9)
- Licence: GPL-3.0-or-later

Because of this, PredatorForge as a whole must be offered under GPL-3.0-or-later, with full
source, whenever it is distributed to anyone else.
