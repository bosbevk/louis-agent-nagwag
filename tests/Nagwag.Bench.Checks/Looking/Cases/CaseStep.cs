namespace Nagwag.Bench.Checks.Looking.Cases;

/// <summary>One thing that did happen in a doing case.</summary>
/// <param name="Kinds">What it may be called; any one of them is right.</param>
/// <param name="From">The first photo it shows in, counted from 1.</param>
/// <param name="To">The last photo it shows in.</param>
public sealed record CaseStep(IReadOnlyList<StepKind> Kinds, int From, int To)
{
    /// <summary>Whether a model that leaves it out has missed nothing.</summary>
    public bool Optional { get; init; }
}
