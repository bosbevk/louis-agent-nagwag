using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Movements.Waking.Turns;

/// <summary>
/// The one turn of the AI that runs now, if any: the one photo it may take, what came of that, and how the AI ended
/// it. Its tools write here and never hold anything of a turn themselves, so a call outside a turn does nothing.
/// </summary>
/// <remarks>
/// Each call brings the stop of the turn it was made in. A turn's stop is always asked for before the next one begins,
/// so a call that was left behind changes nothing in a later turn.
/// </remarks>
internal sealed class AwakeTurn
{
    /// <summary>Held for every look and change, since a model may call two tools at once.</summary>
    private readonly Lock _gate = new();

    private TurnEnd? _now;
    private PhotoAttempt? _photo;

    /// <summary>A turn begins.</summary>
    /// <param name="photo">What says before each ask of the camera whether it may be asked.</param>
    public void Begin(PhotoAttempt photo)
    {
        lock (_gate) (_now, _photo) = (new TurnEnd(), photo);
    }

    /// <summary>The turn is over, and this is how it ended. A tool that still runs changes nothing any more.</summary>
    public TurnEnd End()
    {
        lock (_gate)
        {
            var ended = _now ?? throw new InvalidOperationException();
            (_now, _photo) = (null, null);
            return ended;
        }
    }

    /// <summary>Takes the turn's one photo, or gives none when that is gone or this call's turn is over.</summary>
    public PhotoAttempt? TakePhoto(CancellationToken stop)
    {
        lock (_gate)
        {
            if (stop.IsCancellationRequested) return null;

            var photo = _photo;
            _photo = null;
            return photo;
        }
    }

    /// <summary>This photo was read, and this is what the reader made of it.</summary>
    public void NoteSeen(EyePhoto photo, PictureReading reading, CancellationToken stop) =>
        Change(turn => turn with { Seen = photo, Reading = reading }, stop);

    /// <summary>The look showed nothing, for this reason.</summary>
    public void NoteTrouble(NoLook why, string? eyeSaid, CancellationToken stop) =>
        Change(turn => turn with { Trouble = why, EyeSaid = eyeSaid }, stop);

    /// <summary>
    /// Takes the AI's own end of the turn. It says no to an end that would keep from the person what they have to hear:
    /// one with no words, or one that says what is there, or that nothing is, when it saw no picture.
    /// </summary>
    public bool TryConclude(Finding finding, string answer, CancellationToken stop)
    {
        lock (_gate)
        {
            if (stop.IsCancellationRequested || _now is not { } turn) return false;

            var isAnEnd = (finding is Finding.CannotTell || turn.Seen is not null) &&
                          (finding is Finding.NothingNew || !string.IsNullOrWhiteSpace(answer));
            if (isAnEnd) _now = turn with { Finding = finding, Answer = answer };
            return isAnEnd;
        }
    }

    /// <summary>Changes the turn that runs, if this call was made in it.</summary>
    private void Change(Func<TurnEnd, TurnEnd> change, CancellationToken stop)
    {
        lock (_gate)
        {
            if (!stop.IsCancellationRequested && _now is { } turn) _now = change(turn);
        }
    }
}
