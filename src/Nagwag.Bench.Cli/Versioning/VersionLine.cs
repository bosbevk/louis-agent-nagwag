using LouisAgent.Abstractions.Logging;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Versioning;
using Nagwag.Bench.Cli.Messages.LinesLog;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Bench.Cli.Versioning;

/// <summary>The one line that says which version runs, so two windows can be told apart at once.</summary>
internal static class VersionLine
{
    /// <summary>The line for the screen.</summary>
    /// <param name="stamp">What the program knows of its own build.</param>
    /// <param name="clock">The time now, and the person's zone.</param>
    public static string Of(BuildStamp stamp, TimeProvider clock)
    {
        var version = Name(stamp);
        if (stamp.BuiltAt is not { } at) return version;

        var built = new BuiltHoles(version, LocalTimes.Write(at, clock));
        return MessageText.Format(VersionUserText.Built, built);
    }

    /// <summary>Writes the line in the log, with the commit it was built from.</summary>
    public static void WriteTo(ILogger log, BuildStamp stamp, TimeProvider clock)
    {
        var commit = stamp.Commit ?? MessageText.Template(OpeningLogMessage.NoPart);
        var holes = new VersionLogHoles(Of(stamp, clock), commit);
        log.Log(LogLevel.Information, OpeningLogMessage.Version, holes);
    }

    /// <summary>The version's number, with whether files not committed went into it, or that it is unknown.</summary>
    private static string Name(BuildStamp stamp)
    {
        if (stamp.Number is not { } number) return MessageText.Format(VersionUserText.Unknown);

        var words = stamp.HasChanges ? VersionUserText.CountedWithChanges : VersionUserText.Counted;
        return MessageText.Format(words, new VersionNumberHoles(number));
    }
}
