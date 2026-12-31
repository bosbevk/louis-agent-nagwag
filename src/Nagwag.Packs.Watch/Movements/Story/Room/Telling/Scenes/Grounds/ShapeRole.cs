using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds;

/// <summary>What a shape of the background is good for, which its file says as the shape's class.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum ShapeRole
{
    /// <summary>It is only drawn, as the sky is. A shape without a class is this.</summary>
    [WireName("scenery")] Scenery,

    /// <summary>Somebody can stand on it.</summary>
    [WireName("ground")] Ground,

    /// <summary>Somebody can be next to it.</summary>
    [WireName("thing")] Thing
}
