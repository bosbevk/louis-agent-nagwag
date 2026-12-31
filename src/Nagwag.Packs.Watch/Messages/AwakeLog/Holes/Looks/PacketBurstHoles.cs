namespace Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Looks;

/// <summary>
/// When the ordinary photo before a burst was taken, in UTC as ISO 8601, why the burst ended, in fixed words, and its
/// counts: the stills, what became of the packets, and the stills the detector didn't judge.
/// </summary>
public sealed record PacketBurstHoles(string PhotoAtUtc, string Outcome, int Stills, int Read, int Failed, int Dropped,
    int Missed, int NotLooked, int DetectorFailures);
