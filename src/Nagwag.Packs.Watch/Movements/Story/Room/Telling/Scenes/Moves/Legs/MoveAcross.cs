namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Legs;

/// <summary>Which way across the picture somebody went.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum MoveAcross
{
    /// <summary>Neither way.</summary>
    None,

    /// <summary>To the left.</summary>
    Left,

    /// <summary>To the right.</summary>
    Right
}
