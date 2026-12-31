using Nagwag.Packs.Watch.Photos.Streaming;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Packets.Streamed;

/// <summary>
/// Remembers that the Eye gives no photo every half second just now, so the watch goes on with single ones for a while
/// before it asks again, and tells the person each reason once in a chat.
/// </summary>
internal sealed class SinglePhotosInstead(AwakeParts parts, TimeProvider clock)
{
    /// <summary>How long a reason stands that takes a while to pass, as warmth does.</summary>
    private static readonly TimeSpan Long = TimeSpan.FromMinutes(1);

    /// <summary>How long any other does.</summary>
    private static readonly TimeSpan Short = TimeSpan.FromSeconds(10);

    private readonly HashSet<StreamTrouble> _told = [];
    private (long Since, TimeSpan For)? _rest;

    /// <summary>Whether the Eye isn't asked for them now.</summary>
    public bool IsNow => _rest is { } rest && clock.GetElapsedTime(rest.Since) < rest.For;

    /// <summary>It goes on with single photos for this reason.</summary>
    /// <param name="why">Why the Eye gives no others.</param>
    /// <param name="isWanted">
    /// Whether its sensors still notice something. When they don't, it says no because nothing moves, which is no news.
    /// </param>
    public void Begin(StreamTrouble why, bool isWanted)
    {
        var isLong = why is StreamTrouble.NotOffered or StreamTrouble.OlderEye or StreamTrouble.TooWarm or
            StreamTrouble.WarmthUnread;
        _rest = (clock.GetTimestamp(), isLong ? Long : Short);
        if (!isWanted || !_told.Add(why)) return;

        parts.Log.Bursts.WriteSingles(clock.GetUtcNow(), why);
        parts.Host.TellSingles(why);
    }
}
