namespace Nagwag.Devices.Drivers.Gpio;

/// <summary>Which way the chip pulls an input that nothing drives, so a cut wire reads as that level.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum LinePull
{
    /// <summary>A cut wire reads high.</summary>
    Up,

    /// <summary>A cut wire reads low.</summary>
    Down
}
