namespace Nagwag.Bench.Checks.Messages.Holes.Looking.Table;

/// <summary>One line of the table, each part already as wide as its column.</summary>
public sealed record LookRowHoles(string Model, string Story, string Right, string Wrong, string Unsure,
    string Failed, string Missing, string MadeUp, string Middle, string Slowest, string Dollars);
