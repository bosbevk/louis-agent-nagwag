using Nagwag.Packs.Watch.Movements.Waking.Words;

namespace Nagwag.Packs.Watch.Movements.Waking.Lines;

/// <summary>
/// Keeps when the person was told each reason why nobody could look, so each is said once in a while, however the
/// reasons take turns, and so they hear when a look works again. The waking's one loop alone uses it.
/// </summary>
/// <param name="toldAgainAfter">How long until the same reason is said once more, and that it sees again.</param>
/// <param name="clock">The time, by its steady clock.</param>
internal sealed class TroubleBook(TimeSpan toldAgainAfter, TimeProvider clock)
{
    /// <summary>How many photos in a row are refused or don't come before the camera is said to need a look.</summary>
    private const int MissesThatCount = 2;

    private readonly Dictionary<NoLook, long> _toldAt = [];
    private int _missedInARow;

    private long? _saidAgainAt;

    /// <summary>Whether they were told that it couldn't see, and not yet that it can again.</summary>
    private bool _couldNotSee;

    /// <summary>
    /// The reason the person is told now; none when they aren't told. At the second photo in a row that the camera
    /// refused or that didn't come, it is that no photo came, since the camera may have missed just one.
    /// </summary>
    public NoLook? FindTold(NoLook why)
    {
        if (why is NoLook.NoPhoto or NoLook.Refused)
        {
            if (++_missedInARow >= MissesThatCount) why = NoLook.NoPhoto;
            else if (why is NoLook.NoPhoto) return null;
        }
        else if (HadAPhoto(why)) NotePhoto();

        var reads = SameWordsAs(why);
        if (_toldAt.TryGetValue(reads, out var at) && IsLately(at)) return null;

        _toldAt[reads] = clock.GetTimestamp();
        _couldNotSee = true;
        return why;
    }

    /// <summary>
    /// Whether the person now hears that it can see again, which only a look at a photo shows, after a failure they
    /// were told. In a row that flaps they hear it once in a while, like a reason.
    /// </summary>
    public bool NoteLooked(bool saw)
    {
        if (saw) NotePhoto();
        if (!saw || !_couldNotSee) return false;

        _couldNotSee = false;
        if (_saidAgainAt is { } at && IsLately(at)) return false;

        _saidAgainAt = clock.GetTimestamp();
        return true;
    }

    /// <summary>Whether this is the first photo in a row that didn't come, asked before it is told.</summary>
    public bool IsFirstMiss(NoLook why) => why is NoLook.NoPhoto && _missedInARow == 0;

    /// <summary>A photo came, so the camera works, whatever became of the photo.</summary>
    public void NotePhoto() => _missedInARow = 0;

    /// <summary>The visit is over, so the next one hears its reason afresh.</summary>
    public void Forget()
    {
        _toldAt.Clear();
        _saidAgainAt = null;
    }

    private static bool HadAPhoto(NoLook why) => why is NoLook.NotRead or NoLook.AnswerNotTheForm
        or NoLook.AnswerCutShort or NoLook.AnswerRefused or NoLook.ReaderTooSlow;

    private bool IsLately(long at) => clock.GetElapsedTime(at) < toldAgainAfter;

    /// <summary>Reasons the person reads in the same words are one reason to them.</summary>
    private static NoLook SameWordsAs(NoLook why) =>
        why is NoLook.AnswerCutShort or NoLook.AnswerRefused ? NoLook.AnswerNotTheForm : why;
}
