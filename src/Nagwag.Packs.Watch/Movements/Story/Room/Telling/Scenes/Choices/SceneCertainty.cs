using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;

/// <summary>Whether somebody or something of a scene is surely there.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum SceneCertainty
{
    /// <summary>It is there.</summary>
    [WireName("sure")] Sure,

    /// <summary>It may be there.</summary>
    [WireName("maybe")] Maybe
}
