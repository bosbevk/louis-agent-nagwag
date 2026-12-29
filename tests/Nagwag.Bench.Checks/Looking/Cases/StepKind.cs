namespace Nagwag.Bench.Checks.Looking.Cases;

/// <summary>What a person was doing, as a case says it and as a model tells it.</summary>
public enum StepKind
{
    /// <summary>Sits down.</summary>
    SitsDown,

    /// <summary>Stands up.</summary>
    StandsUp,

    /// <summary>Walks in.</summary>
    WalksIn,

    /// <summary>Walks out.</summary>
    WalksOut,

    /// <summary>Picks something up.</summary>
    PicksUp,

    /// <summary>Puts something down.</summary>
    PutsDown,

    /// <summary>Drinks.</summary>
    Drinks,

    /// <summary>Types.</summary>
    Types,

    /// <summary>Reaches for something.</summary>
    Reaches,

    /// <summary>Turns. Telling it is never held against a model.</summary>
    Turns,

    /// <summary>Talks.</summary>
    Talks,

    /// <summary>Stays still. Telling it is never held against a model.</summary>
    StaysStill,

    /// <summary>Anything else. Telling it is never held against a model.</summary>
    Other
}
