using Nagwag.Packs.Watch.Movements.Waking.Words;

namespace Nagwag.Packs.Watch.Movements.Waking.Lines;

/// <summary>
/// Keeps what the person was last told of why nobody could look, so it is said once, again after a while or when the
/// reason changes, and so they hear when a look works again. The waking's one loop alone uses it.
/// </summary>
/// <param name="toldAgainAfter">How long until the same reason is said once more.</param>
/// <param name="clock">The time, by its steady clock.</param>
internal sealed class TroubleBook(TimeSpan toldAgainAfter, TimeProvider clock)
{
    private (NoLook As, long At)? _told;

    /// <summary>Whether they were told that it couldn't see, and not yet that it can again.</summary>
    private bool _couldNotSee;

    /// <summary>Whether the person is told this reason now.</summary>
    public bool TryTell(NoLook why)
    {
        var reads = SameWordsAs(why);
        if (_told is { } told && told.As == reads && clock.GetElapsedTime(told.At) < toldAgainAfter) return false;

        _told = (reads, clock.GetTimestamp());
        // A person who was busy in the chat heard of no fault of its own.
        _couldNotSee |= why is not NoLook.PersonBusy;
        return true;
    }

    /// <summary>
    /// A look came to something, so the next failure is news. Whether the person now hears that it can see again, which
    /// only a look at a photo shows.
    /// </summary>
    public bool NoteLooked(bool saw)
    {
        _told = null;
        if (!saw || !_couldNotSee) return false;

        _couldNotSee = false;
        return true;
    }

    /// <summary>The visit is over, so the next one hears its reason afresh.</summary>
    public void Forget() => _told = null;

    /// <summary>Reasons the person reads in the same words are one reason to them.</summary>
    private static NoLook SameWordsAs(NoLook why) =>
        why is NoLook.AnswerCutShort or NoLook.AnswerRefused ? NoLook.AnswerNotTheForm : why;
}
