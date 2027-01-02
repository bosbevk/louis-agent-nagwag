using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Spotting.Stills;

/// <summary>
/// The newest photo of the visit in which the person finder has anybody, so a look needn't end with an older and empty
/// one first, and the few empty ones after it, by which they went.
/// </summary>
internal sealed class NewestSomebody
{
    private readonly Lock _gate = new();
    private (EyePhoto Photo, StillFinds Finds)? _newest;
    private TaskCompletionSource _came = NewSign();

    /// <summary>The newest photo that clearly has nobody in it, and the newest of those before somebody came.</summary>
    private EyePhoto? _nobody;
    private EyePhoto? _beforeThem;

    /// <summary>
    /// How far apart two photos of nobody have to be, since the finder may miss somebody in one and in the very next.
    /// The Eye's half seconds are never exact, so it is a little less than a second.
    /// </summary>
    private static readonly TimeSpan EmptyFor = TimeSpan.FromSeconds(0.9);

    /// <summary>The first and the last photo that clearly have nobody, both after whoever was last found.</summary>
    private readonly List<EyePhoto> _empty = [];

    /// <summary>The numbers of the photos that came and wait to be looked at.</summary>
    private readonly HashSet<long> _expected = [];

    /// <summary>This photo will be looked at, and until then nobody can say that it shows nobody.</summary>
    public void Expect(EyePhoto photo)
    {
        lock (_gate) _expected.Add(Number(photo));
    }

    /// <summary>This photo waits no more, looked at or not.</summary>
    public void NoteNoLonger(EyePhoto photo)
    {
        lock (_gate) _expected.Remove(Number(photo));
    }

    /// <summary>Takes in what was found on a photo: somebody, or clearly nobody.</summary>
    public void Take(EyePhoto photo, StillFinds finds)
    {
        var hasSomebody = finds.Boxes.Any(box => box.Kind is SpottedKind.Person);
        lock (_gate)
        {
            if (finds.HasLooked) _expected.Remove(Number(photo));
            if (!hasSomebody)
            {
                if (finds.Answer is not Spotted spotted) return;

                // Something faint may be them, so what was empty before it says nothing.
                if (spotted.CallsForALook) _empty.RemoveAll(one => IsNewer(photo, one));
                else NoteEmpty(photo);
                return;
            }

            _empty.RemoveAll(one => !IsNewer(one, photo));
            if (_newest is var (newest, _) && !IsNewer(photo, newest)) return;

            _newest = (photo, finds);
            if (_nobody is not null && IsNewer(photo, _nobody)) _beforeThem = _nobody;
            _came.TrySetResult();
            _came = NewSign();
        }
    }

    /// <summary>A new visit begins.</summary>
    public void Clear()
    {
        lock (_gate)
        {
            (_newest, _nobody, _beforeThem) = (null, null, null);
            _empty.Clear();
            _expected.Clear();
        }
    }

    /// <summary>
    /// The newest photo of nobody, once enough after the last somebody clearly are; none before, nor while one between
    /// them still waits to be looked at, which may show them.
    /// </summary>
    public EyePhoto? FindEmptied()
    {
        lock (_gate)
            return _newest is not null && _empty is [var first, var last] &&
                last.TakenAt - first.TakenAt >= EmptyFor &&
                !_expected.Any(one => one > Number(first) && one < Number(last))
                    ? last
                    : null;
    }

    /// <summary>
    /// It is one of those that show that whoever was there went, of which the first and the last count.
    /// </summary>
    private void NoteEmpty(EyePhoto photo)
    {
        // A packet's older photo may be looked at after newer ones.
        if (_nobody is null || IsNewer(photo, _nobody)) _nobody = photo;
        var isAfterThem = _newest is not var (newest, _) || IsNewer(photo, newest);
        if (!isAfterThem || _empty.Exists(one => Number(one) == Number(photo))) return;

        _empty.Add(photo);
        _empty.Sort((one, other) => Number(one).CompareTo(Number(other)));
        if (_empty.Count > 2) _empty.RemoveAt(1);
    }

    private static long Number(EyePhoto photo) => photo.CaptureSequence;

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
