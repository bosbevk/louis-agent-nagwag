using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Spotting.Stills;

/// <summary>
/// The newest photo of the visit in which the person finder has anybody, so a look needn't end with an older and empty
/// one first. It is the only photo that is kept here.
/// </summary>
internal sealed class NewestSomebody
{
    private readonly Lock _gate = new();
    private (EyePhoto Photo, StillFinds Finds)? _newest;
    private TaskCompletionSource _came = NewSign();

    /// <summary>The newest photo that clearly has nobody in it, and the newest of those before somebody came.</summary>
    private EyePhoto? _nobody;
    private EyePhoto? _beforeThem;

    /// <summary>Takes in what was found on a photo: somebody, or clearly nobody.</summary>
    public void Take(EyePhoto photo, StillFinds finds)
    {
        var hasSomebody = finds.Boxes.Any(box => box.Kind is SpottedKind.Person);
        lock (_gate)
        {
            if (!hasSomebody)
            {
                if (finds.Answer is Spotted { CallsForALook: false }) _nobody = photo;
                return;
            }

            if (_newest is var (newest, _) && !IsNewer(photo, newest)) return;

            (_newest, _beforeThem) = ((photo, finds), _nobody);
            _came.TrySetResult();
            _came = NewSign();
        }
    }

    /// <summary>A new visit begins.</summary>
    public void Clear()
    {
        lock (_gate) (_newest, _nobody, _beforeThem) = (null, null, null);
    }

    /// <summary>The newest photo with somebody in it that was taken after this one; none while there is none.</summary>
    /// <param name="before">The older photo.</param>
    /// <param name="counts">Whether those who were found count.</param>
    public EyePhoto? FindAfter(EyePhoto before, Func<StillFinds, bool> counts)
    {
        lock (_gate) return Find(before, counts);
    }

    /// <summary>Whether a photo of nobody was taken after this one, before whoever is in the newest came.</summary>
    public bool CameAfterNobody(EyePhoto before)
    {
        lock (_gate) return _beforeThem is { } nobody && IsNewer(nobody, before);
    }

    /// <summary>The same as <see cref="FindAfter"/>, once there is one.</summary>
    /// <param name="before">The older photo.</param>
    /// <param name="counts">Whether those who were found count.</param>
    /// <param name="stop">What ends the waiting.</param>
    public async Task<EyePhoto> WaitForAfterAsync(EyePhoto before, Func<StillFinds, bool> counts,
        CancellationToken stop)
    {
        while (true)
        {
            var (photo, came) = Look(before, counts);
            if (photo is not null) return photo;

            await came.WaitAsync(stop);
        }
    }

    /// <summary>The photo, and what to wait for while there is none.</summary>
    private (EyePhoto? Photo, Task Came) Look(EyePhoto before, Func<StillFinds, bool> counts)
    {
        lock (_gate) return (Find(before, counts), _came.Task);
    }

    private EyePhoto? Find(EyePhoto before, Func<StillFinds, bool> counts) =>
        _newest is var (photo, finds) && IsNewer(photo, before) && counts(finds) ? photo : null;

    /// <summary>The camera numbers its photos, which no clock that is set back can change.</summary>
    private static bool IsNewer(EyePhoto one, EyePhoto other) => one.CaptureSequence > other.CaptureSequence;

    private static TaskCompletionSource NewSign() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
