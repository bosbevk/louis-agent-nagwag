using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Late;

/// <summary>
/// The photos of one question in which nobody was seen, while the finder hadn't looked at all of them. It holds none of
/// them, since the row may leave its own pictures to the disk.
/// </summary>
/// <param name="visit">The visit they are of.</param>
/// <param name="model">What the model said.</param>
/// <param name="before">What they came to.</param>
internal sealed class JudgedSet(VisitVerdicts visit, ModelOpinion model, WatchVerdict before)
{
    private int _isRaised;

    /// <summary>The visit they are of.</summary>
    public VisitVerdicts Visit => visit;

    /// <summary>Somebody else raised them already.</summary>
    public void NoteRaised() => Interlocked.Exchange(ref _isRaised, 1);

    /// <summary>What they come to with somebody the finder is sure of in this one.</summary>
    /// <param name="finds">What it found there.</param>
    /// <param name="isFirst">Whether this raises them, which they are once.</param>
    public WatchVerdict Raise(StillFinds finds, out bool isFirst)
    {
        isFirst = Interlocked.Exchange(ref _isRaised, 1) == 0;
        var finder = SpotterOpinion.Of(finds);
        return before with
        {
            Finder = finder.Said,
            Verdict = PersonJudge.JudgeLate(before.Verdict, finder.Said, model.Said),
            TooFaint = finder.TooFaint
        };
    }
}
