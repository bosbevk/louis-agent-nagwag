using LouisAgent.Abstractions.Logging;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages.LinesLog;
using Nagwag.Bench.Cli.Messages.LinesLog.Holes;

namespace Nagwag.Bench.Cli.Starting.Accepting;

/// <summary>What the start found about the yes to this Eye, kept until there is a log to say it in.</summary>
/// <param name="By">Whose yes the Eye's tools got.</param>
/// <param name="Hash">The hash of what the Eye lists, when it was asked.</param>
/// <param name="OwnIsNoHash">Whether the person's own setting holds something that is no hash at all.</param>
internal sealed record EyeYes(YesGiver By, string? Hash = null, bool OwnIsNoHash = false)
{
    /// <summary>
    /// Says in the log whose yes it is. Only the setting is named, never what a person put in it.
    /// </summary>
    public void WriteTo(ILogger log, string setting)
    {
        var theirs = new HashSettingHoles(setting);
        if (OwnIsNoHash) log.Log(LogLevel.Information, LinesLogMessage.OwnYesIsNoHash, theirs);
        if (By == YesGiver.Persons) log.Log(LogLevel.Information, LinesLogMessage.YesIsThePersons, theirs);
        if (By == YesGiver.Releases) log.Log(LogLevel.Information, LinesLogMessage.YesIsTheReleases);
    }
}
