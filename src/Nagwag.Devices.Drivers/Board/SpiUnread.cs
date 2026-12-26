using LouisAgent.Choices;

namespace Nagwag.Devices.Drivers.Board;

/// <summary>Why nobody can say which pins SPI holds, as a code for the log.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum SpiUnread
{
    /// <summary>The board's own list doesn't have SPI in it, as on a machine that keeps no list.</summary>
    [WireName("no_node")] NoNode,

    /// <summary>SPI is on, and the list doesn't say which pins it chooses its chips with.</summary>
    [WireName("no_pin_list")] NoPinList,

    /// <summary>SPI is on, and its list is empty, isn't in whole entries, or has an entry that names no pin.</summary>
    [WireName("broken_pin_list")] BrokenPinList,

    /// <summary>The list is there and couldn't be read.</summary>
    [WireName("read_failed")] ReadFailed
}
