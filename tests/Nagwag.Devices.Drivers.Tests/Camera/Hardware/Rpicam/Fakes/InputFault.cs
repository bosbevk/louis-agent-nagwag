namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Fakes;

/// <summary>How a program's input goes wrong when somebody writes to it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum InputFault
{
    /// <summary>It takes everything.</summary>
    None,

    /// <summary>The write itself fails.</summary>
    BreaksAtTheWrite,

    /// <summary>The write is kept back and seems to do, and sending it on fails.</summary>
    BreaksAtTheFlush,

    /// <summary>The write never comes back.</summary>
    NeverComesBack
}
