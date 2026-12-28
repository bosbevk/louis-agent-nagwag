using Nagwag.Packs.Watch.Movements.Waking.Words;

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
    /// Waits until the person isn't busy in the chat, for at most this long, and gives whether they aren't.
    /// </summary>
    Task<bool> WaitForPersonAsync(TimeSpan longest, CancellationToken cancellationToken);

    /// <summary>Tells the person something. It comes after what the sensors noticed, and never waits.</summary>
    void Tell(AwakeNews news);
}
