using LouisAgent.Abstractions.Logging;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages.LinesLog;
using Nagwag.Bench.Cli.Messages.LinesLog.Holes;
using Nagwag.Devices.Contract.Health;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Opening;

/// <summary>Writes in the log all that the chat's first lines only say in short.</summary>
public static class OpeningDetail
{
    /// <summary>Writes it, for an Eye whose health could be read.</summary>
    /// <param name="opening">The read of the Eye's health.</param>
    /// <param name="rest">All that the chat's first lines leave out, in the words a person would have read.</param>
    /// <param name="log">Where it goes.</param>
    public static void Write(HealthRead opening, string rest, ILogger log)
    {
        if (opening.Health is not { } health) return;

        var notShown = new NotShownHoles(rest);
        log.Log(LogLevel.Information, OpeningLogMessage.NotShown, notShown);

        var notOk = health.Parts
            .Where(part => part.Condition is PartCondition.Degraded or PartCondition.Unavailable)
            .Select(part => $"{part.Part.Wire()} ({part.Reason!.Value.Wire()})");
        var unseen = health.Monitoring
            .SelectMany(fault => fault.Parts, (fault, part) => $"{part.Wire()} ({fault.Monitor.Wire()})");
        var pretend = health.PretendParts.Select(part => part.Wire());

        var eye = new EyeAtStartHoles(health.State.Wire(), Join(notOk), Join(unseen), Join(pretend));
        log.Log(LogLevel.Information, OpeningLogMessage.EyeAtStart, eye);
    }

    /// <summary>These on one line, or that there is none.</summary>
    private static string Join(IEnumerable<string> parts)
    {
        var joined = string.Join(", ", parts);
        return joined.Length == 0 ? MessageText.Template(OpeningLogMessage.NoPart) : joined;
    }
}
