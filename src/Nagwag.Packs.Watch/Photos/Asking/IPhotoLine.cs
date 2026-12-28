using ModelContextProtocol.Protocol;

namespace Nagwag.Packs.Watch.Photos.Asking;

/// <summary>One open connection to an Eye, for taking one picture and fetching it.</summary>
internal interface IPhotoLine : IAsyncDisposable
{
    /// <summary>Has the Eye take a picture, once, and gives its answer, a refusal too.</summary>
    Task<CallToolResult> AskAsync(CancellationToken ending);

    /// <summary>What the Eye gives for the picture at this address.</summary>
    Task<ReadResourceResult> FetchAsync(string address, CancellationToken ending);
}
