using System.ComponentModel;
using LouisAgent.Choices;

namespace Nagwag.Devices.Service.Hosting.Composition;

/// <summary>
/// The head the camera sits on, chosen in the program's settings: a pretend one that turns it, or none, which makes
/// the device one without motors. The real camera runs only without one.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
[TypeConverter(typeof(SettingChoiceConverter<HeadSource>))]
public enum HeadSource
{
    /// <summary>The default: a head that turns, with no motor under it.</summary>
    [WireName("pretend")] Pretend,

    /// <summary>No head at all: the camera always faces home, and that is no fault.</summary>
    [WireName("none")] None
}
