using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Pictures.Opening;
using Nagwag.Pictures.Pressing;

namespace Nagwag.Spotter.RfDetr.Warming;

/// <summary>
/// Lets a new spotter look once at an empty picture, the way it looks at a photo: opened, pressed and run on the whole
/// view and every piece. What it finds is thrown away. A spotter that can't do this look is no spotter.
/// </summary>
internal static class WarmUp
{
    /// <summary>The longest it may take, within the time that making a spotter gets. A busy PC is slow.</summary>
    public static readonly TimeSpan Longest = TimeSpan.FromSeconds(30);

    /// <summary>How large a photo of the Eye's is.</summary>
    private const int Width = 2304;

    private const int Height = 1296;

    /// <summary>Runs it, and tells how it ended. It throws when it didn't go well, or is called off.</summary>
    /// <exception cref="TimeoutException">It took too long.</exception>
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

        if (failed is not null) throw failed.Cause ?? new TimeoutException();
    }

    /// <summary>A photo as large as the Eye's with nothing in it.</summary>
    public static PhotoToSpot MakeEmptyPhoto() =>
        new(0, new PictureToRead(BlankPicture.Make(Width, Height), Strip: null), null);

    /// <summary>The look itself: none when it went well, or why it didn't.</summary>
    private static async Task<NotSpotted?> LookAsync(
        ISpotter spotter, TimeProvider clock, CancellationToken cancellationToken)
    {
        try
        {
            await using var bounded = new BoundedSpotter(spotter, Longest, clock);
            return await bounded.LookAsync(MakeEmptyPhoto(), cancellationToken) as NotSpotted;
        }
        catch (PictureRefusedException fault)
        {
            return new NotSpotted(0, null, SpotterFailure.Failed, fault);
        }
    }
}
