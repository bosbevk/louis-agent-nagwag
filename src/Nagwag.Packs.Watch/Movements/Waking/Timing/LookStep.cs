namespace Nagwag.Packs.Watch.Movements.Waking.Timing;

/// <summary>What is done with a photo before somebody in it is told of.</summary>
internal enum LookStep
{
    /// <summary>The person finder looked at it.</summary>
    Finder,

    /// <summary>A model said how many people are in it.</summary>
    Count,

    /// <summary>A model described it.</summary>
    Story,

    /// <summary>A model looked at somebody's hands.</summary>
    Hands
}
