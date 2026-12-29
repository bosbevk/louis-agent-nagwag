namespace Nagwag.Bench.Checks.Looking.Marking;

/// <summary>What one call came to.</summary>
public enum Mark
{
    /// <summary>It told what is true.</summary>
    Right,

    /// <summary>It told what isn't.</summary>
    Wrong,

    /// <summary>It didn't say enough to be either.</summary>
    Unsure,

    /// <summary>There was no answer to mark.</summary>
    Failed
}
