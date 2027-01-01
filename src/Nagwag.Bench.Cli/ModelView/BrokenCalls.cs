using System.Text.Json;
using LouisAgent.Abstractions.Logging;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.ModelView;
using Nagwag.Devices.Contract.Tools;

namespace Nagwag.Bench.Cli.ModelView;

/// <summary>
/// Puts one plain sentence in the place of an exception's text, which a model passes on to the person. The log has the
/// rest. What the Eye says of its own faults stays, since the person needs it.
/// </summary>
internal static class BrokenCalls
{
    /// <summary>How the framework's tool loop begins an answer that is an exception's text.</summary>
    private const string Begins = "Error: Function failed.";

    /// <summary>The Eye's tools, as the model knows them.</summary>
    private static readonly string EyesOwn = $"{BenchComposition.Eye}_";

    /// <summary>What the model reads of this answer, when a tool of ours broke down; none when it didn't.</summary>
    public static string? Tell(FunctionResultContent answer, string tool, string said)
    {
        if (!IsBroken(tool, said)) return null;

        return MessageText.Format(answer.Exception is JsonException or ArgumentException
            ? BenchToolMessage.CallNotRead
            : BenchToolMessage.CallBroke);
    }

    /// <summary>Writes down why it broke.</summary>
    public static void Note(ILogger log, FunctionResultContent answer, string tool, string said)
    {
        if (!IsBroken(tool, said)) return;

        var why = new BrokenCallHoles(tool, answer.Exception?.GetType().Name ?? nameof(Exception));
        log.Log(LogLevel.Warning, ModelLogMessage.CallBroke, why, answer.Exception);
    }

    private static bool IsBroken(string tool, string said) =>
        said.StartsWith(Begins, StringComparison.Ordinal) && !tool.StartsWith(EyesOwn, StringComparison.Ordinal);
}
