using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.People.Postures;

/// <summary>How somebody holds themselves, in one fixed word.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum PersonPosture
{
    /// <summary>They stand.</summary>
    [WireName("standing")] Standing,

    /// <summary>They sit.</summary>
    [WireName("sitting")] Sitting,

    /// <summary>They lie down.</summary>
    [WireName("lying")] Lying,

    /// <summary>They bend, crouch or kneel.</summary>
    [WireName("bent_down")] BentDown,

    /// <summary>They walk or run.</summary>
    [WireName("walking")] Walking,

    /// <summary>They climb.</summary>
    [WireName("climbing")] Climbing,

    /// <summary>They are on their way out of the picture, so a photo saw them leave.</summary>
    [WireName("leaving")] Leaving,

    /// <summary>The picture doesn't let it tell.</summary>
    [WireName("cannot_tell")] CannotTell
}
