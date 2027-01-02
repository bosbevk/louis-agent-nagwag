namespace Nagwag.Packs.Watch.Spotting.Recovery;

/// <summary>What happened to the spotter that a person has to hear, since the watch sees less or nothing.</summary>
public enum RecoveryNews
{
    /// <summary>The spotter hung and is left behind. Nothing looks until another is made.</summary>
    Hung,

    /// <summary>A new spotter looks again.</summary>
    Remade,

    /// <summary>A new one couldn't be made, or not in its time. It is tried again after a pause.</summary>
    NotMade,

    /// <summary>Too many hang to make another. Nothing looks until one of them comes back.</summary>
    GivenUp
}
