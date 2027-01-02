namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds.Reading;

/// <summary>Why a background file isn't used.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum BackgroundFault
{
    /// <summary>It is fine.</summary>
    None,

    /// <summary>The file isn't there, or can't be opened.</summary>
    CantBeRead,

    /// <summary>It is larger, or has more shapes or corners, than a plain drawing needs.</summary>
    TooLarge,

    /// <summary>It isn't one SVG drawing, or has something in it that a plain drawing doesn't need.</summary>
    Refused
}
