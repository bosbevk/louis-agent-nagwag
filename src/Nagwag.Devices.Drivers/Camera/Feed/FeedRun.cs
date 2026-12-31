using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Feed.State;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed.Holding;
using Nagwag.Devices.Drivers.Camera.Heat.Allowing;

namespace Nagwag.Devices.Drivers.Camera.Feed;

/// <summary>
/// One opening of the camera, from the call that began it until its program is gone, with everyone waiting on it.
/// Whoever holds it reads and changes it only under that owner's lock.
/// </summary>
internal sealed class FeedRun
{
    // Never disposed: it has no timer, and a call-off may still reach it after the run is over.
    private readonly CancellationTokenSource _closing = new();
    private readonly TaskCompletionSource<CaptureFailedException?> _ended =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly List<PictureWait> _waits;
    private bool _held;

    // What its heat said when that ended it, or none.
    private PartReason? _heat;

    /// <summary>A run that this wait's caller begins.</summary>
    public FeedRun(PictureWait first) => _waits = [first];

    /// <summary>Whether it gave its first good picture, so the camera counts as open.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>Whether it was told to end, so its pictures count for nobody.</summary>
    public bool IsClosing { get; private set; }

    /// <summary>Whether its heat ended it, which is decided once however often it is found too warm.</summary>
    public bool IsClosedForHeat { get; private set; }

    /// <summary>That it gave a caller no picture in time, once that is why it ends.</summary>
    public CaptureFailedException? Overdue { get; private set; }

    /// <summary>Whether somebody opened it to stay open, or still waits to.</summary>
    public bool IsHeld => _held || _waits.Exists(wait => wait.Purpose is WaitPurpose.Opening);

    /// <summary>Who it is held open for and is given its every picture, or none.</summary>
    public IPictureHolder? Holder { get; private set; }

    /// <summary>Called off once the run is to end.</summary>
    public CancellationToken Closing => _closing.Token;

    /// <summary>Done once its program is gone or can't be ended, with the failure it ended on, if any.</summary>
    public Task<CaptureFailedException?> Ended => _ended.Task;

    /// <summary>Lets one more caller wait on it, and gives that wait back.</summary>
    public PictureWait Join(PictureWait wait)
    {
        _waits.Add(wait);
        return wait;
    }

    /// <summary>
    /// Takes a good picture that has just come, with those whose light lets them go out now, and gives each caller the
    /// first that counts for it. It answers whether the camera is open, which it isn't until one came that counts.
    /// </summary>
    public bool Take(ArrivedPicture arrived, IReadOnlyList<ArrivedPicture> givenOut)
    {
        if (IsClosing) return false;

        // The program is well once its picture comes, whatever the light, so the camera is open with that one.
        bool opensNow = !IsOpen && _waits.Exists(wait => wait.Counts(arrived.Picture));
        IsOpen |= opensNow;

        // A proof asks only whether the camera works, so it takes any picture. Everyone else gets one in good light.
        GiveTo(wait => wait.Purpose is WaitPurpose.Proof, arrived);
        foreach (var good in givenOut)
        {
            // The one that opens it for a holder is that holder's first.
            GiveTo(_ => true, good);
            Holder?.Take(good.Still);
        }

        // This picture came too early for whoever is left. One who may open waits on an open camera from now on.
        if (opensNow) _waits.FindAll(wait => wait.MayOpen).ForEach(wait => wait.BeginLongestWait());
        return IsOpen;
    }

    /// <summary>Gives this picture to each of these callers it counts for, who then wait no longer.</summary>
    private void GiveTo(Func<PictureWait, bool> isMeant, ArrivedPicture picture)
    {
        var given = _waits.FindAll(wait => isMeant(wait) && wait.Counts(picture.Picture));
        _held |= given.Exists(wait => wait.Purpose is WaitPurpose.Opening);
        Holder ??= given.Find(wait => wait.Holder is not null)?.Holder;
        foreach (var wait in given) wait.Give(picture.Still);
        _waits.RemoveAll(given.Contains);
    }

    /// <summary>
    /// Forgets a caller who gave up, and answers whether the run must end for it: when nobody keeps the camera open and
    /// it was the last who may open it.
    /// </summary>
    public bool GiveUp(PictureWait wait)
    {
        _waits.Remove(wait);
        if (_held || !wait.MayOpen || _waits.Exists(other => other.MayOpen)) return false;

        MarkClosing();
        return true;
    }

    /// <summary>
    /// Deals with a caller who has waited its longest, and answers whether the run must end for it, as it must for all
    /// but one: a picture that joined the opening just leaves, as from a busy camera.
    /// </summary>
    public bool RunOutOfTime(PictureWait wait)
    {
        // Its picture came just now after all, or the run is being closed and tells it so at its end.
        if (IsClosing || !_waits.Contains(wait)) return false;

        // The longest wait of one who may open begins only once the camera is open, so it has let that one down too.
        if (wait.FoundOpen || wait.MayOpen)
        {
            Overdue ??= new CaptureFailedException(CameraCause.TimedOut);
            return true;
        }

        _waits.Remove(wait);
        wait.End(new CameraBusyException());
        return false;
    }

    /// <summary>Lets no later picture count, from now on.</summary>
    public void MarkClosing() => IsClosing = true;

    /// <summary>
    /// Lets no later picture count, since the camera may not stay open, and tells everyone who waits so at once,
    /// however long its program takes to end. Only a proof waits for that end, since it may ask once more then.
    /// </summary>
    public void CloseForHeat(HeatAllowance allowed)
    {
        _heat = allowed.Health.Reason;
        IsClosedForHeat = true;
        MarkClosing();
        var refusal = allowed.Refusal();
        var refused = _waits.FindAll(wait => wait.Purpose is not WaitPurpose.Proof);
        foreach (var wait in refused) wait.End(refusal);
        _waits.RemoveAll(refused.Contains);
    }

    /// <summary>
    /// Ends it from its own reader or from the check beside that. Every token is called off when this comes back, so no
    /// other read begins. Outside the lock, since this may wake others.
    /// </summary>
    public void CallOff() => _closing.Cancel();

    /// <summary>Tells its reader to end it. Outside the lock, since this may wake others.</summary>
    public Task CallOffAsync() => _closing.CancelAsync();

    /// <summary>
    /// Ends the run with the failure it met, or with none when it was closed on purpose, and tells everyone still
    /// waiting.
    /// </summary>
    public void End(CaptureFailedException? failure)
    {
        foreach (var wait in _waits) wait.End(failure);
        _waits.Clear();
        Holder?.HearTheEnd(failure, _heat);
        _ended.SetResult(failure);
    }
}
