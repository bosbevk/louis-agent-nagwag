namespace Nagwag.Packs.Watch.Photos;

/// <summary>
/// Stands between the camera and a photo that nobody asked for. It has the last look before each ask, and hears of each
/// one that is really made.
/// </summary>
internal interface IAskGuard
{
    /// <summary>
    /// Whether the camera may be asked now, looked at while nobody else has it. It gives up when it is told to.
    /// </summary>
    Task<bool> MayAskAsync(CancellationToken ending);

    /// <summary>The camera is asked at this very moment, whatever comes of it.</summary>
    void NoteAsked();

    /// <summary>That ask is on its way, so whatever is asked from here on comes to the camera after it.</summary>
    void NoteUnderWay() { }

    /// <summary>
    /// The Eye said no to that ask before its camera took anything, since it was too soon or the camera was busy.
    /// </summary>
    void NoteNoStill();
}
