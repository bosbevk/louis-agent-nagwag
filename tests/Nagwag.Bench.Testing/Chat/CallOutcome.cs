namespace Nagwag.Bench.Testing.Chat;

/// <summary>
/// What the model's calls came to by the time its turn stopped: the last answer it read, empty when none came back, and
/// the calls that now wait for a person.
/// </summary>
public sealed record CallOutcome(string Read, IReadOnlyList<AskedCall> Asked);
