using System.ComponentModel;
using LouisAgent.Choices;

namespace Nagwag.Devices.Service.Hosting.Composition;

/// <summary>
/// Whether a part runs on its pretend twin or its real driver, chosen in the program's settings for each driver.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
[TypeConverter(typeof(SettingChoiceConverter<DriverSource>))]
public enum DriverSource
{
    /// <summary>The default: the part's pretend twin, with no hardware under it.</summary>
    [WireName("pretend")] Pretend,

    /// <summary>The part's real driver, over the board's own hardware.</summary>
    [WireName("real")] Real
}
