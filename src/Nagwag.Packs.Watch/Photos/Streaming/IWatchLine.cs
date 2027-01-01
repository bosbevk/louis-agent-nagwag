using Nagwag.Devices.Contract.Kept;
using Nagwag.Packs.Watch.Photos.Streaming.Reading;

namespace Nagwag.Packs.Watch.Photos.Streaming;

/// <summary>An open connection to one Eye, over which its watch is asked for and its queue read.</summary>
internal interface IWatchLine : IAsyncDisposable
{
    /// <summary>
    /// Asks for the watch, or for it to go on for a few seconds more. None when the camera may stay open, and else why
    /// not.
    /// </summary>
    Task<StreamTrouble?> AskAsync(CancellationToken ending);

    /// <summary>The next photos after this number, or from the first the Eye holds. It takes nothing away.</summary>
    Task<KeptGroup> ReadAsync(KeptNumber? after, CancellationToken ending);

    /// <summary>
    /// Where the queue of this start ends now, with none of its photos. An Eye that was started again since answers
    /// with its new start.
    /// </summary>
    Task<KeptGroup> FindEndAsync(StartName start, CancellationToken ending);
}
