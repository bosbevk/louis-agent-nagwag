namespace Nagwag.Devices.Contract.Events;

/// <summary>
/// The event flow as the camera reads it: one stream, in the order the inputs came, of its events' outcomes and the
/// authorised alert controls. The camera only reads it; the siren's board, or a test, writes it.
/// </summary>
/// <remarks>
/// A connection that is lost, or can't be made, throws the contract's FlowLostException, and only then does a reader
/// open the flow again. An input may come again after a new connection, so a reader keeps each by its id; the flow
/// never promises to hand one on exactly once.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0002-tools-over-mcp-events-over-mqtt.md">decision record 0002: tools over MCP, events over MQTT</seealso>
public interface IEventFlow
{
    /// <summary>
    /// Connects and subscribes, and ends only once the flow is ready to hand its inputs on.
    /// </summary>
    Task OpenAsync(CancellationToken cancellationToken);

    /// <summary>Each input as it comes, once the flow is open, until the reader cancels.</summary>
    IAsyncEnumerable<FlowInput> ReadAllAsync(CancellationToken cancellationToken);
}
