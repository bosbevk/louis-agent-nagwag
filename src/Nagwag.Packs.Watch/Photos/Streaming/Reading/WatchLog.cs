using LouisAgent.Abstractions.Logging;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Camera.Watching;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Messages.PhotoLog;
using Nagwag.Packs.Watch.Messages.PhotoLog.Holes;

namespace Nagwag.Packs.Watch.Photos.Streaming.Reading;

/// <summary>
/// Writes each time the Eye holds no camera open for a watch, and why, in the Eye's own codes. The person hears only
/// some of them, and in other words.
/// </summary>
/// <param name="log">Where the lines go.</param>
internal sealed class WatchLog(ILogger log)
{
    /// <summary>The Eye took the ask, and its camera isn't open.</summary>
    public void WriteClosed(WatchReply reply)
    {
        var closed = new WatchClosedHoles(reply.State.Wire(), reply.Reason?.Wire() ?? NoCode());
        log.Log(LogLevel.Information, PhotoLogMessage.WatchClosed, closed);
    }

    /// <summary>The Eye's gate didn't let the ask in.</summary>
    public void WriteKeptOut(ToolRefusal? code)
    {
        var keptOut = new WatchKeptOutHoles(code?.Wire() ?? NoCode());
        log.Log(LogLevel.Information, PhotoLogMessage.WatchKeptOut, keptOut);
    }

    private static string NoCode() => MessageText.Template(PhotoLogMessage.NoCode);
}
