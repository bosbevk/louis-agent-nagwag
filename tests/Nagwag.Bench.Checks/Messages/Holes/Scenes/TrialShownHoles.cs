namespace Nagwag.Bench.Checks.Messages.Holes.Scenes;

/// <summary>What the questions would cost, in US dollars, where that stops, and where the requests are.</summary>
public sealed record TrialShownHoles(int Requests, string Folder, decimal About, decimal Most, decimal StopsAt);
