using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.People.Looks;

/// <summary>What somebody carries. Of a sign it is only that, never what stands on it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum CarriedThing
{
    /// <summary>Nothing.</summary>
    [WireName("nothing")] Nothing,

    /// <summary>A bag.</summary>
    [WireName("bag")] Bag,

    /// <summary>A backpack.</summary>
    [WireName("backpack")] Backpack,

    /// <summary>A box.</summary>
    [WireName("box")] Box,

    /// <summary>A tool.</summary>
    [WireName("tool")] Tool,

    /// <summary>A sign.</summary>
    [WireName("sign")] Sign,

    /// <summary>Something else.</summary>
    [WireName("other")] Other,

    /// <summary>The picture doesn't show it clearly.</summary>
    [WireName("cannot_tell")] CannotTell
}
