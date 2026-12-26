namespace Nagwag.Bench.Cli.Starting;

/// <summary>Whether the program was started for one question, and so ends with its answer.</summary>
internal static class SingleQuestion
{
    /// <summary>
    /// Whether these arguments hold a question. A blank one opens a whole chat, as the framework's command line has it.
    /// </summary>
    public static bool IsIn(IReadOnlyList<string> args) => args.Count > 0 && !string.IsNullOrWhiteSpace(args[0]);
}
