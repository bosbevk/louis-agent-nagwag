namespace Nagwag.Bench.Checks.Evals.Records;

/// <summary>
/// What a run, one of its conversations or a trial of the judge came to. Each value is the exit code the program ends
/// with.
/// </summary>
public enum EvalVerdict
{
    /// <summary>Every fact was met in every play, or the judge was right about every answer.</summary>
    Passed = 0,

    /// <summary>All of it was measured, and at least one play missed a fact or one mark was wrong.</summary>
    Missed = 1,

    /// <summary>Not all of it was measured, so it is no pass and no fail.</summary>
    Unfinished = 2
}
