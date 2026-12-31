namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Legs;

/// <summary>Whether somebody came nearer to the camera or went further from it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum MoveDepth
{
    /// <summary>Neither, or it can't be told.</summary>
    None,

    /// <summary>Nearer.</summary>
    Nearer,

    /// <summary>Further.</summary>
    Further
}
