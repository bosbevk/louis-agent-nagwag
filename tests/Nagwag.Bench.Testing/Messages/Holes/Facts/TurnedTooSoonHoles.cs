namespace Nagwag.Bench.Testing.Messages.Holes.Facts;

/// <summary>
/// How many turns he had said yes to, the call he was asked about then, and the orders the head already had.
/// </summary>
public sealed record TurnedTooSoonHoles(int Yeses, string Call, string Orders);
