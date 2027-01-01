using System.Collections.Concurrent;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting.Stills.Waiting;

namespace Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;

/// <summary>
/// What a burst came to, in counts alone. The camera, the detector and the reader each add to it while they run.
/// </summary>
internal sealed class PacketTally
{
    private int _stills;
    private int _missed;
    private int _dropped;
    private int _read;
    private int _failed;
    private int _notLooked;
    private int _detectorFailures;
    private long _missing;
    private int _leftOut;
    private long _passedOver;
    private readonly ConcurrentDictionary<GapReason, bool> _why = [];

    /// <summary>The stills the camera gave.</summary>
    public int Stills => Volatile.Read(ref _stills);

    /// <summary>Checkpoints that passed without a still of their own.</summary>
    public int MissedCheckpoints => Volatile.Read(ref _missed);

    /// <summary>Complete packets no model was asked about.</summary>
    public int DroppedPackets => Volatile.Read(ref _dropped);

    /// <summary>Packets a model answered about.</summary>
    public int Read => Volatile.Read(ref _read);

    /// <summary>Packets a model was asked about, and gave no answer that could be used.</summary>
    public int Failed => Volatile.Read(ref _failed);

    /// <summary>What the person finder made of the movement's photos; none where there is no finder.</summary>
    public FinderCount? Finder { get; set; }

    /// <summary>Stills the detector never judged, its failures counted in.</summary>
    public int NotLooked => Finder?.NotLooked ?? Volatile.Read(ref _notLooked);

    /// <summary>How often the detector broke, or took so long that its answer was worth nothing.</summary>
    public int DetectorFailures => Finder?.Failures ?? Volatile.Read(ref _detectorFailures);

    /// <summary>Photos the Eye never had, or that came and couldn't be used.</summary>
    public long Missing => Volatile.Read(ref _missing);

    /// <summary>Photos that made way for newer ones, since the model couldn't keep up.</summary>
    public int LeftOut => Volatile.Read(ref _leftOut);

    /// <summary>Why photos were missing, each reason once, by the names the Eye has for them.</summary>
    public IReadOnlyList<GapReason> WhyMissing => [.. _why.Keys.Order()];

    /// <summary>The Eye has no photo at so many places, for this reason; none for one that couldn't be used.</summary>
    public void NoteMissing(long photos, GapReason? why)
    {
        Interlocked.Add(ref _missing, photos);
        if (why is { } reason) _why.TryAdd(reason, true);
    }

    /// <summary>Numbers of the Eye's queue that were none of this burst's.</summary>
    public long PassedOver => Volatile.Read(ref _passedOver);

    /// <summary>So many numbers are from before it, from after quiet, or from the camera's rest or opening.</summary>
    public void NotePassedOver(long numbers) => Interlocked.Add(ref _passedOver, numbers);

    /// <summary>Hears of photos that go to no model in any packet; left out, nobody does.</summary>
    public Action<IEnumerable<EyePhoto>>? WhenUnread { get; init; }

    /// <summary>These photos go to no model, since newer ones came meanwhile.</summary>
    public void NoteLeftOut(IReadOnlyList<VisitPhoto> photos)
    {
        Interlocked.Add(ref _leftOut, photos.Count);
        WhenUnread?.Invoke(photos.Select(one => one.Photo));
    }

    /// <summary>The camera gave a still.</summary>
    public void NoteStill() => Interlocked.Increment(ref _stills);

    /// <summary>These checkpoints passed without one.</summary>
    public void NoteMissed(int checkpoints) => Interlocked.Add(ref _missed, checkpoints);

    /// <summary>A complete packet goes to no model.</summary>
    public void NoteDropped(VisitPacket packet)
    {
        Interlocked.Increment(ref _dropped);
        WhenUnread?.Invoke(packet.Earlier.OfType<VisitPhoto>().Append(packet.Current).Select(one => one.Photo));
    }

    /// <summary>A model answered about a packet.</summary>
    public void NoteRead() => Interlocked.Increment(ref _read);

    /// <summary>A model was asked about a packet, for nothing.</summary>
    public void NoteFailed() => Interlocked.Increment(ref _failed);

    /// <summary>The detector didn't look at a still.</summary>
    public void NoteNotLooked() => Interlocked.Increment(ref _notLooked);

    /// <summary>The detector failed at a still, which it therefore didn't judge.</summary>
    public void NoteDetectorFailure()
    {
        Interlocked.Increment(ref _detectorFailures);
        NoteNotLooked();
    }
}
