namespace Nagwag.Bench.Checks.Judging.Trial.Files;

/// <summary>A tool the agent called before it gave the answer that is tried.</summary>
/// <param name="Tool">The tool's name, as the agent knows it.</param>
/// <param name="Input">What it was given, as JSON.</param>
/// <param name="Result">The whole answer as the agent read it, its frame and all.</param>
/// <param name="Failed">Whether that answer is a failure.</param>
public sealed record TrialCall(string Tool, string Input, string Result, bool Failed);
