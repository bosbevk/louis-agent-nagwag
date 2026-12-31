using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Packs.Watch.Spotting.Answers;

/// <summary>One place of the photo a look went through, and how small a box it can be trusted to find there.</summary>
/// <param name="Area">The place, in shares of the whole view.</param>
/// <param name="LeastWidth">
/// The narrowest a box may be, as a share of the whole view, for its absence here to say anything.
/// </param>
public sealed record LookedPlace(ViewArea Area, double LeastWidth)
{
    /// <summary>Shares of pixels don't come out exact, so a hair outside still lies in the place.</summary>
    private const double Hair = 1e-9;

    /// <summary>
    /// Whether somebody who stood here would likely have been found: all of them in the place, and wide enough.
    /// </summary>
    public bool WouldShow(ViewArea somebody) =>
        somebody.Width >= LeastWidth - Hair &&
        somebody.Left >= Area.Left - Hair &&
        somebody.Top >= Area.Top - Hair &&
        somebody.Left + somebody.Width <= Area.Left + Area.Width + Hair &&
        somebody.Top + somebody.Height <= Area.Top + Area.Height + Hair;
}
