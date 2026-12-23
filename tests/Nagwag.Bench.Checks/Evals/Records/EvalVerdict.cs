namespace Nagwag.Bench.Checks.Evals.Records;

/// <summary>
/// What a run, one of its conversations, a trial of the judge or a run it marked came to. Each value is the exit code
/// the program ends with.
/// </summary>
public enum EvalVerdict
{
    /// <summary>
    /// Every fact was met in every play, the judge was right about every answer, or it marked every play as met.
    /// </summary>
    Passed = 0,

    /// <summary>
    /// All of it was measured, and at least one play missed a fact, one mark was wrong or one was "not met".
    /// </summary>
    Missed = 1,

    /// <summary>Not all of it was measured, so it is no pass and no fail.</summary>
    Unfinished = 2
}
