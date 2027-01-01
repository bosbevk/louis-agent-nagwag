namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;

/// <summary>Whether one of a scene is still there, as far as the photos say.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum ScenePresence
{
    /// <summary>They are in the newest clear photo.</summary>
    Here,

    /// <summary>They aren't in it, and nobody saw them leave.</summary>
    MayBeHidden,

    /// <summary>A photo showed them on their way out.</summary>
    SeenLeaving,

    /// <summary>They were missed often enough to be told of as gone, and nobody saw which way they went.</summary>
    Gone
}
