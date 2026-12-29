namespace Nagwag.Packs.Watch.Movements.Story.Room.Choices;

/// <summary>Whether one of a visit is still there, as far as its pictures say.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum Presence
{
    /// <summary>Seen, and since then by no clear picture missed.</summary>
    Here,

    /// <summary>Gone, and a picture showed them on their way out.</summary>
    SeenLeaving,

    /// <summary>Gone from a clear picture, and nobody knows how.</summary>
    NotSeenLeaving
}
