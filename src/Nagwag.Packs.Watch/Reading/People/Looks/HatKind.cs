using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.People.Looks;

/// <summary>What somebody has on their head.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum HatKind
{
    /// <summary>Nothing.</summary>
    [WireName("none")] None,

    /// <summary>A cap.</summary>
    [WireName("cap")] Cap,

    /// <summary>A beanie.</summary>
    [WireName("beanie")] Beanie,

    /// <summary>A hat with a wide brim.</summary>
    [WireName("wide_hat")] WideHat,

    /// <summary>A hood.</summary>
    [WireName("hood")] Hood,

    /// <summary>A helmet.</summary>
    [WireName("helmet")] Helmet,

    /// <summary>Something else.</summary>
    [WireName("other")] Other,

    /// <summary>The picture doesn't show it clearly.</summary>
    [WireName("cannot_tell")] CannotTell
}
