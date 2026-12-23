namespace Nagwag.Bench.Testing.Evals.Files;

/// <summary>An eval file that can't be used, with the first place where it is wrong and why.</summary>
public sealed class EvalFileException(string message, Exception? inner = null) : Exception(message, inner);
