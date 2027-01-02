using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.People.Details;

/// <summary>
/// Somebody's hair, by its length and shade alone. It says nothing of its kind, which could tell origin.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum HairKind
{
    /// <summary>Short and dark.</summary>
    [WireName("short_dark_hair")] ShortDarkHair,

    /// <summary>Short and light.</summary>
    [WireName("short_light_hair")] ShortLightHair,

    /// <summary>Short and grey.</summary>
    [WireName("short_grey_hair")] ShortGreyHair,

    /// <summary>Long and dark.</summary>
    [WireName("long_dark_hair")] LongDarkHair,

    /// <summary>Long and light.</summary>
    [WireName("long_light_hair")] LongLightHair,

    /// <summary>Long and grey.</summary>
    [WireName("long_grey_hair")] LongGreyHair,

    /// <summary>None.</summary>
    [WireName("bald")] Bald,

    /// <summary>It isn't seen, or not clearly.</summary>
    [WireName("cannot_tell")] CannotTell
}
