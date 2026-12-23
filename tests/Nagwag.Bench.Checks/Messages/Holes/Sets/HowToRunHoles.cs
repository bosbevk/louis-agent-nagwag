namespace Nagwag.Bench.Checks.Messages.Holes.Sets;

/// <summary>
/// What each command may spend, the plays of one conversation and of all of them, the judge's whole trial and its trial
/// on one conversation, and the ids there are.
/// </summary>
public sealed record HowToRunHoles(
    string ForOne,
    string ForAll,
    string ForTrial,
    string ForTrialOfOne,
    string Conversations);
