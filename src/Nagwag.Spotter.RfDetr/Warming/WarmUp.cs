using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Pictures.Opening;
using Nagwag.Pictures.Pressing;

namespace Nagwag.Spotter.RfDetr.Warming;

/// <summary>
/// Lets a new spotter look once at an empty picture, the way it looks at a photo: opened, pressed and run on the whole
/// view and every piece. What it finds is thrown away, and however it ends, the spotter is used.
/// </summary>
internal static class WarmUp
{
    /// <summary>The longest it may take, well within the time that making a spotter gets.</summary>
    public static readonly TimeSpan Longest = TimeSpan.FromSeconds(5);

    /// <summary>How large a photo of the Eye's is.</summary>
    private const int Width = 2304;

    private const int Height = 1296;

    /// <summary>Runs it, and tells how it ended. It throws only when it is called off.</summary>
    public static async Task RunAsync(
        ISpotter spotter, TimeProvider clock, Action<WarmUpEnd> hear, CancellationToken cancellationToken)
    {
        var started = clock.GetTimestamp();
        var failed = await LookAsync(spotter, clock, cancellationToken);
        // Whatever it took for a faint find in the empty picture is no still spot in the Eye's view.
        spotter.Forget();
        try
        {
            hear(new WarmUpEnd(clock.GetElapsedTime(started), failed?.Why, failed?.Cause));
        }
        catch (Exception)
        {
            // A log that can't be written must not cost the watch its spotter.
        }
    }

    /// <summary>The look itself: none when it went well, or why it didn't.</summary>
    private static async Task<NotSpotted?> LookAsync(
        ISpotter spotter, TimeProvider clock, CancellationToken cancellationToken)
    {
        try
        {
            var photo = new PhotoToSpot(0, new PictureToRead(BlankPicture.Make(Width, Height), Strip: null), null);
            await using var bounded = new BoundedSpotter(spotter, Longest, clock);
            return await bounded.LookAsync(photo, cancellationToken) as NotSpotted;
        }
        catch (PictureRefusedException fault)
        {
            return new NotSpotted(0, null, SpotterFailure.Failed, fault);
        }
    }
}
