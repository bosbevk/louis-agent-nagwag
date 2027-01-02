using LouisAgent.Abstractions.Logging;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Agent.Toolsets;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes;
using Nagwag.Bench.Cli.Messages.LinesLog;
using Nagwag.Bench.Cli.Messages.LinesLog.Holes;

namespace Nagwag.Bench.Cli.Starting.Accepting;

/// <summary>What the person reads when the chat can't use the Eye's tools.</summary>
internal static class RefusedEye
{
    /// <summary>
    /// The words for this refusal. An Eye this version doesn't know gets one sentence, and the log the rest.
    /// </summary>
    /// <param name="refused">Why the tools can't be used.</param>
    /// <param name="yes">Whose yes the Eye got; none when it was never asked for.</param>
    /// <param name="hasNoMotors">Whether the Eye says that it can't turn.</param>
    /// <param name="log">The program's log; none before there is one.</param>
    public static string Describe(ToolsetException refused, EyeYes? yes, bool hasNoMotors, ILogger? log)
    {
        if (yes is { By: YesGiver.Neither, Hash: { } hash })
        {
            var unknown = new UnknownEyeHoles(hash, refused.Message);
            log?.Log(LogLevel.Information, LinesLogMessage.UnknownEye, unknown);
            return MessageText.Format(BenchUserText.UnknownEye);
        }

        var notReady = EyeNotReadyHoles.Of(refused, EyeTools.MovingHashSetting, EyeTools.HashSettingFor(hasNoMotors));
        return MessageText.Format(BenchUserText.EyeNotReady, notReady);
    }
}
