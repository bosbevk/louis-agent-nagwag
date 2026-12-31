using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;

/// <summary>What an id of a scene stands for, by its first letter.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum SceneIdKind
{
    /// <summary>A person, or what may be one.</summary>
    [WireName("P")] Person,

    /// <summary>An animal.</summary>
    [WireName("A")] Animal,

    /// <summary>A thing.</summary>
    [WireName("B")] Thing,

    /// <summary>A vehicle.</summary>
    [WireName("C")] Vehicle
}
