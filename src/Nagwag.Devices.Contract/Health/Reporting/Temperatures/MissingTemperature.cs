using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.Health.Reporting.Temperatures;

/// <summary>Why a temperature has no number, by the name it travels by.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum MissingTemperature
{
    /// <summary>It should be there and couldn't be read, or the last number got too old to give.</summary>
    [WireName("unreadable")] Unreadable
}
