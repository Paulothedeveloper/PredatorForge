// Minimal enums/constants needed by RaptorSense.Lighting.Effects & NitroEffects (GPL-3.0-or-later, see THIRD_PARTY_NOTICES.md).
// No HID or WMI hardware drivers are included here; PredatorForge drives hardware solely through KbZones + AcerWmi + SafetyGuard.
namespace RaptorSense.Hardware;

public enum BuiltInEffect : byte
{
    Static = 1, Breathing = 2, Wave = 3, Snake = 5, Ripple = 6, Neon = 8, Raindrop = 10,
    Lightning = 18, Spot = 37, Star = 38, Fireball = 39, Snow = 40, Heartbeat = 41,
}

public static class FourZoneProtocol
{
    public const int Zones = 4;
    public const int MaxBrightness = 100;
}
