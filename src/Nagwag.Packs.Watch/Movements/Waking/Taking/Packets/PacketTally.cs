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

    /// <summary>Stills the detector never judged, its failures counted in.</summary>
    public int NotLooked => Volatile.Read(ref _notLooked);

    /// <summary>How often the detector broke, or took so long that its answer was worth nothing.</summary>
    public int DetectorFailures => Volatile.Read(ref _detectorFailures);

    /// <summary>The camera gave a still.</summary>
    public void NoteStill() => Interlocked.Increment(ref _stills);

    /// <summary>These checkpoints passed without one.</summary>
    public void NoteMissed(int checkpoints) => Interlocked.Add(ref _missed, checkpoints);

    /// <summary>A complete packet goes to no model.</summary>
    public void NoteDropped() => Interlocked.Increment(ref _dropped);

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
