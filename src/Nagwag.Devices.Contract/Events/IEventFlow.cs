namespace Nagwag.Devices.Contract.Events;

/// <summary>
/// The event flow as the camera reads it: one stream, in the order the inputs came, of its events' outcomes and the
/// authorised alert controls. The camera only reads it; the siren's board, or a test, writes it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0002-tools-over-mcp-events-over-mqtt.md">decision record 0002: tools over MCP, events over MQTT</seealso>
public interface IEventFlow
{
    /// <summary>Each input as it comes, until the reader cancels.</summary>
    IAsyncEnumerable<FlowInput> ReadAllAsync(CancellationToken cancellationToken);
}
