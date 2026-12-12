using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Speech;
using Nagwag.Devices.Service.Messages.Speech.Holes;
using Nagwag.Devices.Service.Speech;

namespace Nagwag.Devices.Service.Tools;

/// <summary>
/// The speaker's tool, offered over MCP. The device decides how much it says, whatever the caller's model asks: a
/// text it won't say, or one while it speaks or rests, is refused before the speaker is asked.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public sealed class SpeechTools
{
    /// <summary>The part an utterance asks.</summary>
    private static readonly DevicePart[] Speaker = [DevicePart.Speaker];

    private readonly ISpeaker _speaker;
    private readonly SpeechLimits _limits;
    private readonly SpeechTurn _turn;
    private readonly TimeProvider _clock;
    private readonly PartCalls _calls;

    /// <summary>
    /// The speaker's tool, for a speaker kept within these limits, one turn at a time, and asked only through the
    /// calls that mark a failed speaker down.
    /// </summary>
    public SpeechTools(ISpeaker speaker, SpeechLimits limits, SpeechTurn turn, TimeProvider clock, PartCalls calls)
    {
        _speaker = speaker;
        _limits = limits;
        _turn = turn;
        _clock = clock;
        _calls = calls;

        // Speaking changes the world outside and destroys nothing, but each utterance is heard again, so it is never
        // idempotent.
        var speak = new McpServerToolCreateOptions
        {
            Name = DeviceTool.AudioSpeak.Wire(),
            Title = "audio.speak",
            ReadOnly = false,
            Destructive = false,
            Idempotent = false,
            OpenWorld = true
        };
        ServerTools = [McpServerTool.Create(typeof(SpeechTools).GetMethod(nameof(SpeakAsync))!, this, speak)];
    }

    /// <summary>The tool, as an MCP server lists and calls it.</summary>
    public IReadOnlyList<McpServerTool> ServerTools { get; }

    /// <summary>
    /// Says one utterance at the device's volume, or refuses without asking the speaker; past the deadline it is cut
    /// off. The turn is freed only once the speaker is silent.
    /// </summary>
    [Description("""
        Says one utterance aloud through the device's speaker, at the device's own volume. Plain words only, at most
        200 characters, one utterance at a time with a short rest after each; the device checks it and refuses
        anything else.
        """)]
    public async Task<CallToolResult> SpeakAsync(
        [Description("The plain words to say, at most 200 characters, on one line, with no markup.")]
        string text,
        RequestContext<CallToolRequestParams> call,
        CancellationToken cancellationToken)
    {
        // A call no gate let in runs nothing.
        if (!AdmittedCall.TryFindTicket(call, DeviceTool.AudioSpeak, out var ticket, out var notAdmitted))
            return Answer(notAdmitted, isError: true);

        // A text the device won't say, or an utterance in a state left since it was let in, or while the speaker
        // speaks or rests, is refused, marked as an error, and the speaker is never asked.
        if (!_limits.TryAccept(text, out var notSaid))
            return Answer(notSaid, isError: true);
        if (!_turn.TryTake(ticket, cancellationToken, out var joined, out var notNow))
            return Answer(notNow, isError: true);

        // The speaker hears the caller's cancellation, the state's end and the deadline alike, and a fault it reports
        // marks it down. It returns only once it is silent, so the turn is freed, and the rest starts, only then,
        // however the utterance ended.
        using var callOrState = joined;
        using var deadline = new CancellationTokenSource(_limits.Deadline, _clock);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(callOrState.Token, deadline.Token);
        try
        {
            await _calls.RunAsync(Speaker, token => _speaker.SpeakAsync(text, _limits.VolumePercent, token),
                either.Token);
        }
        // Past the deadline the utterance was cut off, which the caller hears as an error; a caller's own
        // cancellation goes on to the caller, as a pan's does.
        catch (OperationCanceledException) when (deadline.IsCancellationRequested &&
                                                 !cancellationToken.IsCancellationRequested)
        {
            var cutOff = new CutOffHoles((int)_limits.Deadline.TotalSeconds);
            return Answer(MessageText.Format(SpeechToolMessage.CutOff, cutOff), isError: true);
        }
        // A state that ended cut it off too, and the words already spoken are never asked for again, so it says so.
        catch (OperationCanceledException) when (ticket.Lease.IsCancellationRequested &&
                                                 !cancellationToken.IsCancellationRequested)
        {
            return Answer(MessageText.Template(SpeechToolMessage.CutOffByStateChange), isError: true);
        }
        finally
        {
            _turn.Free();
        }

        return Answer(MessageText.Template(SpeechToolMessage.Spoken), isError: false);
    }

    /// <summary>The tool's answer in words, marked as an error when not all of it was said.</summary>
    private static CallToolResult Answer(string text, bool isError) =>
        new()
        {
            Content = [new TextContentBlock { Text = text }],
            IsError = isError
        };
}
