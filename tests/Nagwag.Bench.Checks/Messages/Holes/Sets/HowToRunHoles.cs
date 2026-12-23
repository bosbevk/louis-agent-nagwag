namespace Nagwag.Bench.Checks.Messages.Holes.Sets;

/// <summary>
/// What each command may spend, the plays of one conversation and of all of them, the judge's whole trial, its trial on
/// one conversation and its marks for one, and the ids there are.
/// </summary>
public sealed record HowToRunHoles(
    string ForOne,
    string ForAll,
    string ForTrial,
    string ForTrialOfOne,
    string ForJudgingOne,
    string Conversations);
