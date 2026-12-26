namespace Nagwag.Devices.Service.Messages.Stop.Holes;

/// <summary>How long the inhibit was waited for before it was given up on.</summary>
public sealed record InhibitNeverAnsweredHoles(TimeSpan Longest);
