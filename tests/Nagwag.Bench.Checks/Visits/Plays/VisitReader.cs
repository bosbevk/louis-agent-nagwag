namespace Nagwag.Bench.Checks.Visits.Plays;

/// <summary>Who reads a line of a visit.</summary>
internal enum VisitReader
{
    /// <summary>The person, in the chat.</summary>
    Person,

    /// <summary>The Manager agent, as it is woken.</summary>
    Manager,

    /// <summary>Nobody: it only marks a moment.</summary>
    Nobody
}
