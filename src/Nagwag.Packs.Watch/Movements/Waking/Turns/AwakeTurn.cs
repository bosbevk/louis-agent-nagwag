using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Waking.Turns;

/// <summary>
/// The one turn of the AI that runs now, if any: the one photo it may take, what came of that, and how the AI ended
/// it. Its tools write here and never hold anything of a turn themselves, so a call outside a turn does nothing.
/// </summary>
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

    /// <summary>Takes the turn's one photo, or gives none when that is gone or no turn runs.</summary>
    public PhotoAttempt? TakePhoto()
    {
        lock (_gate)
        {
            var photo = _photo;
            _photo = null;
            return photo;
        }
    }

    /// <summary>This photo was read.</summary>
    public void NoteSeen(EyePhoto photo) => Change(turn => turn with { Seen = photo });

    /// <summary>The look showed nothing, for this reason.</summary>
    public void NoteTrouble(NoLook why, string? eyeSaid = null) =>
        Change(turn => turn with { Trouble = why, EyeSaid = eyeSaid });

    /// <summary>
    /// Takes the AI's own end of the turn. It says no to an end that would keep from the person what they have to hear:
    /// one with no words, or one that says what is there, or that nothing is, when it saw no picture.
    /// </summary>
    public bool TryConclude(Finding finding, string answer)
    {
        lock (_gate)
        {
            if (_now is not { } turn) return false;

            var isAnEnd = (finding is Finding.CannotTell || turn.Seen is not null) &&
                          (finding is Finding.NothingNew || !string.IsNullOrWhiteSpace(answer));
            if (isAnEnd) _now = turn with { Finding = finding, Answer = answer };
            return isAnEnd;
        }
    }

    /// <summary>Changes the turn that runs, if one does.</summary>
    private void Change(Func<TurnEnd, TurnEnd> change)
    {
        lock (_gate)
        {
            if (_now is { } turn) _now = change(turn);
        }
    }
}
