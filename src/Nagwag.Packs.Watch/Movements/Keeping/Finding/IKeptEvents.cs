namespace Nagwag.Packs.Watch.Movements.Keeping.Finding;

/// <summary>
/// The events kept on this computer, for whoever looks something up in them. Its answers are words that may leave the
/// computer: never a photo, a place on the disk or the person's own drawing, and nothing changes by asking.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public interface IKeptEvents
{
    /// <summary>The events that fit, the newest first, in a few words each.</summary>
    EventLines Find(EventSearch search, CancellationToken cancellationToken);

    /// <summary>All that is known of the event with this name, or only the simple drawing of its scene.</summary>
    EventLines Read(string name, bool asDrawing, CancellationToken cancellationToken);
}
