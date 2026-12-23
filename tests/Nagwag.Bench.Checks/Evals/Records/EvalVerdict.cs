namespace Nagwag.Bench.Checks.Evals.Records;

/// <summary>
/// What a run or one of its conversations came to. Each value is the exit code the program ends with.
/// </summary>
public enum EvalVerdict
{
    /// <summary>Every fact was met in every play.</summary>
    Passed = 0,

    /// <summary>Every play was measured, and at least one missed a fact.</summary>
    Missed = 1,

    /// <summary>Something stopped the run before every play was measured, so it is no pass and no fail.</summary>
    Unfinished = 2
}
