namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds;

/// <summary>How far from the camera somebody stands, by how low in the picture their feet are.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum HowFar
{
    /// <summary>The feet or the background don't let the program tell.</summary>
    NotKnown,

    /// <summary>Far away.</summary>
    FarAway,

    /// <summary>Neither far nor close.</summary>
    Middle,

    /// <summary>Close.</summary>
    Close
}
