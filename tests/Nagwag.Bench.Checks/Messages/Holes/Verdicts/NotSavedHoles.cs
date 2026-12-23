namespace Nagwag.Bench.Checks.Messages.Holes.Verdicts;

/// <summary>What this machine said of the save, and the file it was for.</summary>
public sealed record NotSavedHoles(string Failure, string File);
