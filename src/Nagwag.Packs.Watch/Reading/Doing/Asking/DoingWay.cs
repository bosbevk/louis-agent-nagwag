using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.Doing.Asking;

/// <summary>How the small photos of a question are sent.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum DoingWay
{
    /// <summary>All of them in one picture, cut round whoever is there, and the newest photo whole after it.</summary>
    [WireName("collage")] Collage,

    /// <summary>Each as a picture of its own, the newest as the last.</summary>
    [WireName("separate")] Separate,

    /// <summary>All of them whole on one film strip, the newest as the last.</summary>
    [WireName("film-strip")] FilmStrip
}
