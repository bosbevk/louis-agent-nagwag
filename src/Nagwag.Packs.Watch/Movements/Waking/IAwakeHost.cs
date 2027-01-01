using Nagwag.Packs.Watch.Movements.Waking.Signs;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Movements.Waking.Words.Helpers;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Losing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Photos.Streaming;

namespace Nagwag.Packs.Watch.Movements.Waking;

/// <summary>What the waking needs of the program it runs in: its model, its person and its screen.</summary>
public interface IAwakeHost
{
    /// <summary>
    /// A turn begins now, and every request to a model that the caller makes from here on is counted for it: the first
    /// word about its photo, the program's own look at it, and the AI's.
    /// </summary>
    void BeginTurn();

    /// <summary>
    /// Has the AI take the turn that began on this, in its own conversation and never the person's, and comes back
    /// when that ended. What it came to is told by its tools alone.
    /// </summary>
    Task WakeAsync(WakeCall call, CancellationToken cancellationToken);

    /// <summary>Tells the person something. It comes after what the sensors noticed, and never waits.</summary>
    /// <param name="news">What they are told.</param>
    /// <param name="origin">Which sensors noticed what it is about, and which kept photo it speaks of.</param>
    void Tell(AwakeNews news, NewsOrigin origin);

    /// <summary>
    /// Keeps words that came too late to be shown, about a moment after which everybody left, with the event of their
    /// photo.
    /// </summary>
    void KeepAside(AwakeNews news, EyePhoto photo)
    {
    }

    /// <summary>Lets a host record the words and marks associated with a still it offered.</summary>
    void RecordTestLine(AwakeNews news, Func<OfferedPhoto> findPhoto)
    {
    }

    /// <summary>
    /// Tells the person that the photo they opened before its marks were known is there with them now, or what in it
    /// nobody could point at. It offers nothing, takes back no offer, and never waits.
    /// </summary>
    /// <param name="opened">Whether that copy opened, and what has no mark.</param>
    void TellMarked(OpenedPhoto opened);

    /// <summary>
    /// Shows what one helper found in a photo, under that photo and by the helper's name. It never waits, and is no
    /// answer and no news for the AI the person talks to.
    /// </summary>
    void TellFinding(HelperFinding finding)
    {
    }

    /// <summary>
    /// Shows a short line that the watching goes on. It never waits, offers nothing and is no news for the AI the
    /// person talks to.
    /// </summary>
    void TellSign(SignOfLife sign)
    {
    }

    /// <summary>
    /// Tells the person once why the watch goes on with single photos where it was set to one every half second. It
    /// never waits, and offers nothing.
    /// </summary>
    void TellSingles(StreamTrouble why)
    {
    }

    /// <summary>
    /// Tells the person that photos of the watch were lost and why, once for each reason in an event. It never waits,
    /// and offers nothing.
    /// </summary>
    void TellLost(PhotoLoss loss)
    {
    }
}
