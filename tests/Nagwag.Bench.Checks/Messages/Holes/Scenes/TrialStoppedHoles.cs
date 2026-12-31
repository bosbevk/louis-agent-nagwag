namespace Nagwag.Bench.Checks.Messages.Holes.Scenes;

/// <summary>What the trial used, and what it may use.</summary>
public sealed record TrialStoppedHoles(int Requests, decimal Spent, int MostRequests, decimal MostUsd);
