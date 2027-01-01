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

    /// <summary>The question about somebody's hands went out, and the line about them doesn't wait for it.</summary>
    HandsPutOff,

    /// <summary>The question about somebody's hands is over, answered or not.</summary>
    Hands
}
