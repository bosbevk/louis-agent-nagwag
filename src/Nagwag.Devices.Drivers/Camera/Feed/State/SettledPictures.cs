namespace Nagwag.Devices.Drivers.Camera.Feed.State;

/// <summary>
/// Holds back the first pictures of an opening until the camera says that it has settled on the light, since those may
/// be far too dark or too bright. A camera that takes too long gives its newest all the same, marked as unsettled.
/// </summary>
internal sealed class SettledPictures(TimeProvider clock)
{
    /// <summary>How long pictures are held back for the light, from the first one on.</summary>
    internal static readonly TimeSpan LongestSettling = TimeSpan.FromSeconds(2);

    /// <summary>The most pictures held at once; the oldest goes first.</summary>
    internal const int MostHeld = 10;

    /// <summary>The most bytes held at once, as heavy as the heaviest single picture may be.</summary>
    internal const int MostHeldBytes = 8 * 1024 * 1024;

    /// <summary>How far a held picture's light may be from the settled one's, as a share of that.</summary>
    private const double LightTolerance = 0.25;

    private readonly Queue<ArrivedPicture> _held = [];
    private long _heldBytes;
    private long? _firstCame;
    private bool _hasSettled;

    /// <summary>
    /// Takes a picture that has just come and gives those that may go out now, oldest first: none while the light
    /// settles, then the held ones that were taken in the settled light too, and from then on each as it comes.
    /// </summary>
    public IReadOnlyList<ArrivedPicture> Take(ArrivedPicture arrived)
    {
        // Only an opening settles. Once it has, a light that changes in front of the camera holds nothing back.
        if (_hasSettled) return [arrived];
        if (arrived.Picture.HasLightSettled) return Settle(arrived);

        long now = clock.GetTimestamp();
        _firstCame ??= now;
        if (clock.GetElapsedTime(_firstCame.Value, now) >= LongestSettling)
        {
            // Whoever waits is better off with this one than with none, and none of the older ones is better.
            LetGo();
            return [MarkUnsettled(arrived)];
        }

        Hold(arrived);
        return [];
    }

    /// <summary>This picture, marked when the camera hasn't settled on the light yet, as a proof is given it.</summary>
    public ArrivedPicture MarkUnlessSettled(ArrivedPicture arrived) =>
        _hasSettled || arrived.Picture.HasLightSettled ? arrived : MarkUnsettled(arrived);

    /// <summary>
    /// Gives the held pictures whose light is near enough to this first settled one's, and then this one.
    /// </summary>
    private IReadOnlyList<ArrivedPicture> Settle(ArrivedPicture settled)
    {
        _hasSettled = true;
        ArrivedPicture[] good = [.. _held.Where(held => IsNear(held.Picture.Light, settled.Picture.Light)), settled];
        LetGo();
        return good;
    }

    /// <summary>
    /// Holds one more picture, and lets the oldest go while there are too many or they weigh too much.
    /// </summary>
    private void Hold(ArrivedPicture arrived)
    {
        _held.Enqueue(arrived);
        _heldBytes += arrived.Picture.Jpeg.Length;
        while (_held.Count > MostHeld || _heldBytes > MostHeldBytes)
            _heldBytes -= _held.Dequeue().Picture.Jpeg.Length;
    }

    /// <summary>Holds nothing any more.</summary>
    private void LetGo()
    {
        _held.Clear();
        _heldBytes = 0;
    }

    /// <summary>
    /// Whether two pictures were taken in the same light, near enough. One that didn't say never was.
    /// </summary>
    private static bool IsNear(double? held, double? settled) =>
        held is { } one && settled is { } other && Math.Abs(one - other) <= LightTolerance * other;

    /// <summary>The same picture, saying that the light hadn't settled.</summary>
    private static ArrivedPicture MarkUnsettled(ArrivedPicture arrived) =>
        arrived with { Still = arrived.Still with { IsLightUnsettled = true } };
}
