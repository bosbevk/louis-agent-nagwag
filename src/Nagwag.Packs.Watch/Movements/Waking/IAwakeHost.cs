using Nagwag.Packs.Watch.Movements.Waking.Signs;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Photos.Showing.Marked;

namespace Nagwag.Packs.Watch.Movements.Waking;

/// <summary>What the waking needs of the program it runs in: its model, its person and its screen.</summary>
public interface IAwakeHost
{
    /// <summary>
    /// Has the AI take one turn on this, in its own conversation and never the person's, and comes back when that
    /// ended. What it came to is told by its tools alone.
    /// </summary>
    Task WakeAsync(WakeCall call, CancellationToken cancellationToken);

    /// <summary>
    /// What the turn that ended last cost, in US dollars; none when nobody knows, which the day's brake counts by
    /// looks instead.
    /// </summary>
    decimal? LastTurnCost() => null;

    /// <summary>
    /// Runs one turn that the program begins with a look of its own. Whatever any model is asked in it, the AI's own
    /// turn too, is one turn to <see cref="LastTurnCost"/>.
    /// </summary>
    Task CountAsync(Func<Task> turn) => turn();

    /// <summary>
    /// Waits until the person isn't busy in the chat, for at most this long, and gives whether they aren't.
    /// </summary>
    Task<bool> WaitForPersonAsync(TimeSpan longest, CancellationToken cancellationToken);

    /// <summary>Tells the person something. It comes after what the sensors noticed, and never waits.</summary>
    /// <param name="news">What they are told.</param>
    /// <param name="origin">Which sensors noticed what it is about, and which kept photo it speaks of.</param>
    void Tell(AwakeNews news, NewsOrigin origin);

    /// <summary>
    /// Tells the person that the photo they opened before its marks were known is there with them now, or what in it
    /// nobody could point at. It offers nothing, takes back no offer, and never waits.
    /// </summary>
    /// <param name="opened">Whether that copy opened, and what has no mark.</param>
    void TellMarked(OpenedPhoto opened);

    /// <summary>
    /// Shows a short line that the watching goes on. It never waits, offers nothing and is no news for the AI the
    /// person talks to.
    /// </summary>
    void TellSign(SignOfLife sign)
    {
    }
}
