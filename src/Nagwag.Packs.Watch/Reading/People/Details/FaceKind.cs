using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.People.Details;

/// <summary>What is on somebody's face, and never what the face is like.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum FaceKind
{
    /// <summary>Nothing.</summary>
    [WireName("bare_face")] BareFace,

    /// <summary>Glasses.</summary>
    [WireName("glasses")] Glasses,

    /// <summary>A mask or a cloth hides it. A helmet or a cap doesn't.</summary>
    [WireName("covered_face")] CoveredFace,

    /// <summary>The face isn't seen, or not clearly.</summary>
    [WireName("cannot_tell")] CannotTell
}
