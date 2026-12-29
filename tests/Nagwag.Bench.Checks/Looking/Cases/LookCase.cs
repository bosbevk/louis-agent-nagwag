namespace Nagwag.Bench.Checks.Looking.Cases;

/// <summary>One case: its photos, what is told with them and what is true of them.</summary>
/// <param name="Id">Its name, once in the file.</param>
/// <param name="Kind">What is asked.</param>
/// <param name="Photos">The photos, in order. In a same case the first is the known man 1.</param>
/// <param name="Story">What somebody wrote of the place, sent only in the runs with the story.</param>
/// <param name="Looks">What man 1 looks like, sent in every call.</param>
public sealed record LookCase(string Id, LookKind Kind, IReadOnlyList<CasePhoto> Photos, string Story, string Looks)
{
    /// <summary>What the case is, for a person.</summary>
    public string About { get; init; } = "";

    /// <summary>In a count case, how many people there are.</summary>
    public int People { get; init; }

    /// <summary>In a doing case, what happens, in order.</summary>
    public IReadOnlyList<CaseStep> Steps { get; init; } = [];
}
