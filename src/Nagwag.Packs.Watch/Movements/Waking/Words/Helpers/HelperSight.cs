namespace Nagwag.Packs.Watch.Movements.Waking.Words.Helpers;

/// <summary>Whether a helper sees anybody in a photo.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum HelperSight
{
    /// <summary>It gave no answer, or the photo shows too little. It never means nobody.</summary>
    CannotTell,

    /// <summary>Nobody is in it.</summary>
    Nobody,

    /// <summary>Nobody is in it, and an animal is.</summary>
    OnlyAnAnimal,

    /// <summary>Somebody is, or may be.</summary>
    Somebody
}
