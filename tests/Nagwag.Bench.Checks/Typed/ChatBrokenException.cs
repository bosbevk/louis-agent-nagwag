namespace Nagwag.Bench.Checks.Typed;

/// <summary>
/// The chat with the real command line can't go on, so the lines that are left can't be judged. Its message is written
/// for the person who started the run.
/// </summary>
public sealed class ChatBrokenException(string message) : Exception(message);
