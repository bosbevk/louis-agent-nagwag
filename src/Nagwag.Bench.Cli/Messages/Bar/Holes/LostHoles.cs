namespace Nagwag.Bench.Cli.Messages.Bar.Holes;

/// <summary>How many photos were lost, and how many were taken, the lost ones among them.</summary>
public sealed record LostHoles(int Lost, int Taken);
