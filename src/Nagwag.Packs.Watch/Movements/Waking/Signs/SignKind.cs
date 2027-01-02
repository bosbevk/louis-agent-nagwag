namespace Nagwag.Packs.Watch.Movements.Waking.Signs;

/// <summary>Which short line tells the person that the watching goes on.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum SignKind
{
    /// <summary>A look found nothing new, and the sensors still notice something.</summary>
    StillLooking,

    /// <summary>Look after look fails while the sensors notice something, and it goes on trying.</summary>
    StillCannotSee,

    /// <summary>Every sensor went quiet after a look. That never says the place is empty.</summary>
    SensorsQuiet,

    /// <summary>Somebody the person was told of stays where they are.</summary>
    StillThere,

    /// <summary>Everybody had gone, and nobody came back for a while.</summary>
    QuietAgain
}
