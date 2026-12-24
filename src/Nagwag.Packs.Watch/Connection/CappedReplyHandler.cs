namespace Nagwag.Packs.Watch.Connection;

/// <summary>
/// Reads each reply whole before anyone gets it, and fails on one that holds more bytes than it may.
/// </summary>
/// <remarks>
/// Decorator over the handler that sends. The MCP client reads a reply as it streams, and .NET's own cap on a reply's
/// size doesn't count that, so without this one reply could hold any amount.
/// </remarks>
/// <seealso href="https://refactoring.guru/design-patterns/decorator">Decorator</seealso>
internal sealed class CappedReplyHandler(int replyBytes, HttpMessageHandler sender) : DelegatingHandler(sender)
{
    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var reply = await base.SendAsync(request, cancellationToken);
        await reply.Content.LoadIntoBufferAsync(replyBytes, cancellationToken);
        return reply;
    }
}
