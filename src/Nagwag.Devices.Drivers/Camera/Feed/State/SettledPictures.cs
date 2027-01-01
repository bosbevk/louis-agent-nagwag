namespace Nagwag.Devices.Drivers.Camera.Feed.State;

/// <summary>
/// Judges the first pictures of an opening, which may be black or too bright until the camera says that it has settled
/// on the light. Each is marked until then, and a camera that takes too long gives its pictures to everybody.
/// </summary>
internal sealed class SettledPictures(TimeProvider clock)
{
    /// <summary>How long a picture may be kept from anybody for its light, from the first one on.</summary>
    internal static readonly TimeSpan LongestSettling = TimeSpan.FromSeconds(2);

    /// <summary>
    /// The least share of white that a picture shows anything in. A real camera's black first pictures had a seventh of
    /// this, and its good ones about ten times as much.
    /// </summary>
    private const double LeastBrightness = 0.01;

    private long? _firstCame;
    private bool _hasSettled;

    /// <summary>A picture that has just come, with whom it is for, and marked while the light hasn't settled.</summary>
    public ArrivedPicture Judge(ArrivedPicture arrived)
    {
        // Only an opening settles. Once it has, a light that changes in front of the camera keeps nothing back.
        _hasSettled |= arrived.Picture.HasLightSettled;
        if (_hasSettled) return arrived with { Fit = PictureFit.Good };

        long now = clock.GetTimestamp();
        _firstCame ??= now;
        bool isLate = clock.GetElapsedTime(_firstCame.Value, now) >= LongestSettling;
        return arrived with
        {
            Still = arrived.Still with { IsLightUnsettled = true },
            // Whoever waits for so long is better off with this one than with none, black as it may be.
            Fit = isLate ? PictureFit.Good
                : arrived.Picture.Brightness < LeastBrightness ? PictureFit.NearlyBlack
                : PictureFit.Settling
        };
    }
}
