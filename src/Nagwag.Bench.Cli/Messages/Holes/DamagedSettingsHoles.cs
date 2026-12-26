namespace Nagwag.Bench.Cli.Messages.Holes;

/// <summary>What .NET says of a settings file it can't read: which file, and what is wrong with it.</summary>
public sealed record DamagedSettingsHoles(string Failure, string Reason)
{
    /// <summary>The words of this error that are safe to show.</summary>
    public static DamagedSettingsHoles Of(InvalidDataException damaged)
    {
        // The first names the file and the next one the fault. What lies beneath those can quote the file, keys and
        // all, so it is never read.
        var reason = damaged.InnerException?.Message ?? string.Empty;
        return new DamagedSettingsHoles(damaged.Message, reason);
    }
}
