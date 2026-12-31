using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;

/// <summary>The name of one field of somebody or something in a scene.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum SceneFieldName
{
    /// <summary>Since when they are there, and when they were last seen.</summary>
    [WireName("seen")] Seen,

    /// <summary>Where across the picture.</summary>
    [WireName("place")] Place,

    /// <summary>The ground under their feet.</summary>
    [WireName("stands_on")] StandsOn,

    /// <summary>What of the background is beside them.</summary>
    [WireName("next_to")] NextTo,

    /// <summary>How far from the camera.</summary>
    [WireName("how_far")] HowFar,

    /// <summary>What a model says they look like.</summary>
    [WireName("looks_like")] LooksLike,

    /// <summary>What a model says they do.</summary>
    [WireName("seems")] Seems,

    /// <summary>What a model says is in their hands.</summary>
    [WireName("holds")] Holds,

    /// <summary>A thing's colour.</summary>
    [WireName("colour")] Colour,

    /// <summary>Who seems to hold a thing.</summary>
    [WireName("held_by")] HeldBy
}
