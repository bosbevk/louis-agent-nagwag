using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake;
using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Messages.Awake.Holes.Sensing;
using Nagwag.Bench.Cli.Telling;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Bench.Cli.Awake;

/// <summary>
/// The message the AI is woken with: what moved, which sensor can't be heard, and what it did before, in a place of
/// its own so it isn't taken for something the person wrote.
/// </summary>
/// <param name="clock">The person's own time of day.</param>
internal sealed class AwakePrompt(TimeProvider clock)
{
    private readonly NewsWords _times = new(clock);

    /// <summary>The message for this.</summary>
    public string Write(WakeCall call)
    {
        var now = clock.GetLocalNow();
        List<string> lines =
        [
            MessageText.Format(call.IsNewVisit ? AwakePromptText.NewVisit : AwakePromptText.SameVisit),
            .. call.Moved.Select(moved => Tell(moved, now))
        ];
        if (call.Lost is not NoticingSensors.None)
        {
            var lost = new SensorsHoles(NameOf(call.Lost));
            lines.Add(MessageText.Format(AwakePromptText.Lost, lost));
        }

        if (!call.CanLook) lines.Add(MessageText.Format(AwakePromptText.CantLook));
        lines.Add(MessageText.Format(AwakePromptText.Notes));
        lines.Add(call.NameByIds(TellBefore(call.Before, now)));
        if (call.LastFailed) lines.Add(MessageText.Format(AwakePromptText.LastFailed));
        if (call.Looked is { } looked) lines.Add(looked);
        return string.Join('\n', lines);
    }

    /// <summary>One movement.</summary>
    private string Tell(Moved moved, DateTimeOffset now)
    {
        var line = new MovedHoles(_times.Time(moved.At, now), NameOf(moved.By));
        return MessageText.Format(AwakePromptText.Moved, line);
    }

    /// <summary>What it last told the person.</summary>
    private string TellBefore(ToldBefore? before, DateTimeOffset now)
    {
        if (before is null) return MessageText.Format(AwakePromptText.NothingToldYet);

        // With the doubts the person read after it, or its own guess would come back to it as a fact.
        var told = new ToldHoles(_times.Time(before.At, now), AwakeWords.AddDoubts(before.Said, before.Doubts));
        return MessageText.Format(AwakePromptText.ToldBefore, told);
    }

    /// <summary>What these sensors are called.</summary>
    internal static string NameOf(NoticingSensors sensors) => MessageText.Format(sensors switch
    {
        NoticingSensors.MotionSensor => AwakePromptText.MotionSensor,
        NoticingSensors.Radar => AwakePromptText.Radar,
        _ => AwakePromptText.BothSensors
    });
}
