namespace Nagwag.Bench.Cli.Starting.Switches;

/// <summary>Reads the person's explicit switch for saving one test.</summary>
internal static class WatchTestArguments
{
    private const string Switch = "--record-eye-test";

    /// <summary>Splits a test destination from the arguments for the chat.</summary>
    public static bool TryTake(string[] args, out string? folder, out string[] chat)
    {
        folder = null;
        chat = args;
        if (args.Length == 0 || !string.Equals(args[0], Switch, StringComparison.Ordinal)) return true;
        if (args is not [_, var path] || !Path.IsPathFullyQualified(path)) return false;

        folder = path;
        chat = [];
        return true;
    }
}
