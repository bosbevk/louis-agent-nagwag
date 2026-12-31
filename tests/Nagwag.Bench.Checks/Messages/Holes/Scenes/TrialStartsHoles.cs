namespace Nagwag.Bench.Checks.Messages.Holes.Scenes;

/// <summary>What is about to be asked, and the limits of the whole trial.</summary>
public sealed record TrialStartsHoles(string Model, int Open, int Answered, int MostRequests, decimal MostUsd);
