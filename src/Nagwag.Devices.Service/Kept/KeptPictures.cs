using System.Diagnostics.CodeAnalysis;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Service.Frames.Strip;
using Nagwag.Devices.Service.Kept.Holding;

namespace Nagwag.Devices.Service.Kept;

/// <summary>
/// Keeps a watch's photos in memory for a short while, each under a number of its own, so a program can fetch them in
/// groups. A photo is given only with its strip, reading removes none, and each one that is missing is counted.
/// </summary>
/// <remarks>
/// A bounded queue that drops the oldest, read like a log: a reader says which number it had last, so an answer that
/// was lost is simply asked for again, and readers need no turn. The queue never waits for a reader, or a program that
/// stopped reading would hold up the camera. A dropped photo's memory is freed later and isn't wiped.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: pictures are held in bounded memory</seealso>
public sealed class KeptPictures : IDisposable
{
    private readonly Lock _gate = new();
    private readonly KeptLimits _limits;
    private readonly TimeProvider _clock;
    private readonly ITimer _timer;
    private readonly KeptGaps _gaps;
    private readonly List<HeldPhoto> _oldestFirst = [];
    private long _lastPlace;
    private long _totalBytes;
    private bool _isClosed;

    /// <summary>An empty queue with its own start's name, within these limits, aging photos on this clock.</summary>
    public KeptPictures(KeptLimits limits, TimeProvider clock)
    {
        _limits = limits;
        _clock = clock;
        _gaps = new KeptGaps(Start, limits);
        _timer = clock.CreateTimer(static queue => ((KeptPictures)queue!).LetGoOfTheOld(), this,
            Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    /// <summary>
    /// The start all its numbers are of. It is drawn here, so two queues never give the same number.
    /// </summary>
    public StartName Start { get; } = StartName.New();

    /// <summary>The bytes of every photo held now, added up.</summary>
    public long TotalBytes
    {
        get
        {
            lock (_gate) return _totalBytes;
        }
    }

    /// <summary>How many photos were lost because their strip failed, or because too many waited for one.</summary>
    public long LostToStrips
    {
        get
        {
            lock (_gate) return _gaps.LostToStrips;
        }
    }

    /// <summary>
    /// Takes in a photo, pushing out older ones until it fits, and gives the number it got. One larger than all the
    /// room is told as missing and pushes nothing out, and one of a movement numbered under 1 is refused.
    /// </summary>
    public KeptNumber Add(KeptShot shot)
    {
        if (shot.Movement is < 1)
            throw new ArgumentOutOfRangeException(nameof(shot));

        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_isClosed, this);
            var now = DropTheExpired();

            var number = new KeptNumber(Start, ++_lastPlace);
            var held = new HeldPhoto(number, shot, now, _clock.GetUtcNow());
            if (held.Size > _limits.MaxBytes)
            {
                _gaps.Add(number.Place, GapReason.TooLarge);
                return number;
            }

            _oldestFirst.Add(held);
            _totalBytes += held.Size;
            DropTheLongestWaiting();
            DropUntilItFits();
            ArmForTheNext(now);
            return number;
        }
    }

    /// <summary>Gives a number to a photo that was due and never came, and keeps why.</summary>
    public KeptNumber NoteMissing(GapReason reason)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_isClosed, this);

            var number = new KeptNumber(Start, ++_lastPlace);
            _gaps.Add(number.Place, reason);
            return number;
        }
    }

    /// <summary>
    /// Hands out the oldest photo that waits for its strip. Whoever takes it always answers, with
    /// <see cref="FinishStrip"/> or <see cref="NoteStripFailed"/>, since readers wait for it until its time is over.
    /// </summary>
    public bool TryTakeForStrip(
        [MaybeNullWhen(false)] out KeptNumber number, [MaybeNullWhen(false)] out CameraFrame frame)
    {
        lock (_gate)
        {
            DropTheExpired();
            var next = FindLongestWaiting();
            next?.BeginStrip();
            (number, frame) = (next?.Number, next?.Shot?.Frame);
            return next is not null;
        }
    }

    /// <summary>
    /// Takes back a photo with its strip, which readers may have from now on, or tells it as missing when it has none
    /// of its own. One whose turn was taken waits again, so whoever draws pauses before the next.
    /// </summary>
    public void FinishStrip(KeptNumber number, FrameWithStrip drawn)
    {
        lock (_gate)
        {
            var now = DropTheExpired();
            if (FindBeingDrawn(number) is not { } held) return;

            if (drawn is { HasStrip: false, WasTurnTaken: true })
            {
                held.WaitAgain();
                DropTheLongestWaiting();
                return;
            }

            if (!drawn.HasStrip || !held.IsWhatWasDrawn(drawn))
            {
                Lose(held, GapReason.StripFailed);
                return;
            }

            if (drawn.Frame.Jpeg.Length > _limits.MaxBytes)
            {
                Lose(held, GapReason.TooLarge);
                return;
            }

            var sizeBefore = held.Size;
            held.FinishStrip(drawn);
            _totalBytes += held.Size - sizeBefore;
            DropUntilItFits();
            ArmForTheNext(now);
        }
    }

    /// <summary>Tells that this photo's strip couldn't be drawn, so it is let go and told as missing.</summary>
    public void NoteStripFailed(KeptNumber number)
    {
        lock (_gate)
        {
            if (FindBeingDrawn(number) is { } held) Lose(held, GapReason.StripFailed);
        }
    }

    /// <summary>
    /// The photos after this number, at most this many and never more than the limits allow, and the numbers in between
    /// that have none. With no number, or one of another start, it begins at this start's first.
    /// </summary>
    public KeptGroup ReadAfter(KeptNumber? after, int most)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(most, 1);
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_isClosed, this);
            var now = DropTheExpired();

            var from = after?.Start == Start ? Math.Min(after.Place, _lastPlace) : 0;
            var upTo = _lastPlace;
            List<KeptPicture> pictures = [];
            foreach (var held in _oldestFirst.Where(held => held.Number.Place > from))
            {
                // The read ends before a photo that has no strip yet, or the reader would ask on after it and never
                // get it.
                if (held.FindPicture(_clock.GetElapsedTime(held.HeldSince, now)) is not { } picture)
                {
                    upTo = held.Number.Place - 1;
                    break;
                }

                pictures.Add(picture);
                if (pictures.Count < Math.Min(most, _limits.MostInOneRead)) continue;

                upTo = held.Number.Place;
                break;
            }

            return new KeptGroup(Start, pictures, _gaps.FindBetween(from + 1, upTo),
                upTo > 0 ? new KeptNumber(Start, upTo) : null, _oldestFirst.FirstOrDefault()?.Number);
        }
    }

    /// <summary>Lets every photo go, and takes no more.</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            _isClosed = true;
            _oldestFirst.Clear();
            _totalBytes = 0;
        }

        _timer.Dispose();
    }

    /// <summary>The photo with this number, while it is held and its strip is being drawn.</summary>
    private HeldPhoto? FindBeingDrawn(KeptNumber number) =>
        _oldestFirst.Find(held => held.Number == number && held.Stage is StripStage.BeingDrawn);

    /// <summary>The oldest photo that waits for its strip and that nobody draws now.</summary>
    private HeldPhoto? FindLongestWaiting() => _oldestFirst.Find(held => held.Stage is StripStage.Waiting);

    /// <summary>The timer's work: lets go of every photo whose time is over, and waits for the next.</summary>
    private void LetGoOfTheOld()
    {
        lock (_gate)
        {
            if (!_isClosed) ArmForTheNext(DropTheExpired());
        }
    }

    /// <summary>Lets go of every photo whose time is over, and gives the moment it went by.</summary>
    private long DropTheExpired()
    {
        // One moment for a whole call, so no photo it leaves can turn too old before the timer is set for it.
        var now = _clock.GetTimestamp();
        foreach (var over in _oldestFirst.FindAll(held => FindTimeLeft(held, now) <= TimeSpan.Zero))
            Lose(over, over.FindReasonWhenOver());

        return now;
    }

    /// <summary>
    /// Lets go of the photos that waited longest for their strip, until no more wait than may. Without it a drawing a
    /// little slower than the camera would fill the room with photos nobody can have.
    /// </summary>
    private void DropTheLongestWaiting()
    {
        while (_oldestFirst.Count(held => held.Stage is StripStage.Waiting) > _limits.MostWaiting)
            Lose(FindLongestWaiting()!, GapReason.StripsBehind);
    }

    /// <summary>Lets go of the oldest photos until the rest are within the room.</summary>
    private void DropUntilItFits()
    {
        while (_totalBytes > _limits.MaxBytes)
            Lose(_oldestFirst[0], GapReason.QueueFull);
    }

    /// <summary>Lets go of one photo, and keeps why.</summary>
    private void Lose(HeldPhoto held, GapReason reason)
    {
        _oldestFirst.Remove(held);
        _totalBytes -= held.Size;
        _gaps.Add(held.Number.Place, reason);
    }

    /// <summary>
    /// How long this photo may still be held, by the steady clock, so a time of day that is set back adds nothing.
    /// </summary>
    private TimeSpan FindTimeLeft(HeldPhoto held, long now) =>
        held.FindLongest(_limits) - _clock.GetElapsedTime(held.HeldSince, now);

    /// <summary>
    /// Sets the timer for the next moment a photo's time is over, or turns it off when none is held.
    /// </summary>
    private void ArmForTheNext(long now)
    {
        var dueIn = _oldestFirst.Count > 0
            ? _oldestFirst.Min(held => FindTimeLeft(held, now))
            : Timeout.InfiniteTimeSpan;
        _timer.Change(dueIn, Timeout.InfiniteTimeSpan);
    }
}
