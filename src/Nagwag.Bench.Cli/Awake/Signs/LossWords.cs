using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake;
using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Messages.Keeping;
using Nagwag.Bench.Cli.Messages.Keeping.Holes.Losing;
using Nagwag.Bench.Cli.Telling;
using Nagwag.Bench.Cli.Telling.Drawing;
using Nagwag.Packs.Watch.Photos.Losing;

namespace Nagwag.Bench.Cli.Awake.Signs;

/// <summary>The line that tells the person how many photos were lost, and why.</summary>
/// <param name="clock">The person's own time of day.</param>
internal sealed class LossWords(TimeProvider clock)
{
    private readonly NewsWords _times = new(clock);

    /// <summary>The line for this, at the time it is told, which is once the event is over.</summary>
    public ChatText Write(PhotoLoss loss)
    {
        var why = Reason(loss);
        var only = new OneLostHoles(why);
        var many = new ManyLostHoles(loss.Photos, why);
        var sentence = loss.Photos switch
        {
            0 => MessageText.Format(LossUserText.MayBeMissing, only),
            1 => MessageText.Format(LossUserText.OneLost, only),
            _ => MessageText.Format(LossUserText.ManyLost, many)
        };
        var now = clock.GetLocalNow();
        var told = new ToldHoles(_times.Time(now, now), sentence);
        return new ChatText(MessageText.Format(AwakeUserText.Told, told))
        {
            Voice = ChatVoice.Wrong,
            At = now
        };
    }

    /// <summary>Why, as the end of the sentence.</summary>
    private string Reason(PhotoLoss loss)
    {
        var away = new AwayHoles((long)Math.Round(loss.Away.TotalSeconds));
        var again = new StartedAgainHoles(_times.Minute(loss.At, clock.GetLocalNow()));
        return loss.Cause switch
        {
            LossCause.Network when away.Seconds > 1 => MessageText.Format(LossUserText.NetworkAwayFor, away),
            LossCause.Network when loss.Away > TimeSpan.Zero => MessageText.Format(LossUserText.NetworkAwayShortly),
            LossCause.Network => MessageText.Format(LossUserText.NetworkAway),
            LossCause.EyeFull => MessageText.Format(LossUserText.EyeFull),
            LossCause.EyeSlow => MessageText.Format(LossUserText.EyeSlow),
            LossCause.TooLarge => MessageText.Format(LossUserText.TooLarge),
            LossCause.Camera => MessageText.Format(LossUserText.Camera),
            LossCause.TooWarm => MessageText.Format(LossUserText.TooWarm),
            LossCause.Damaged => MessageText.Format(LossUserText.Damaged),
            LossCause.DiskFull => MessageText.Format(LossUserText.DiskFull),
            LossCause.DiskFailed => MessageText.Format(LossUserText.DiskFailed),
            LossCause.DiskSlow => MessageText.Format(LossUserText.DiskSlow),
            LossCause.EyeRestarted => MessageText.Format(LossUserText.EyeRestarted, again),
            _ => MessageText.Format(LossUserText.Unknown)
        };
    }
}
