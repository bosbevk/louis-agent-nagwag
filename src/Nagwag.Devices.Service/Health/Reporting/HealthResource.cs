using System.Text.Json;
using LouisAgent.Choices;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Health.Reporting;

/// <summary>
/// Serves how the device is doing at nagwag://health, through MCP's resources/read: the camera's state and its health
/// register, as they stand when it is read, the parts the device runs as pretend, and how the bench's picture switch
/// stands, which is what holds and not what its setting says. Reading it asks no driver.
/// </summary>
public sealed class HealthResource(
    HealthRegister register,
    CameraStates states,
    IReadOnlyList<DevicePart> pretendParts,
    SwitchState pictures) : McpServerResource
{
    /// <summary>The one address the device's health is read at.</summary>
    public const string Address = HealthReply.Address;

    /// <summary>What the health is written as.</summary>
    public const string MimeType = "application/json";

    /// <inheritdoc />
    public override ResourceTemplate ProtocolResourceTemplate { get; } = new()
    {
        Name = DeviceResource.Health.Wire(),
        Title = "device.health",
        UriTemplate = Address,
        MimeType = MimeType,
        Description = """
            How the device is doing now: its state, whether it is ready, each part's health and its held work.
            It also says which parts are pretend.
            """
    };

    /// <inheritdoc />
    public override IReadOnlyList<object> Metadata { get; } = [];

    /// <summary>Whether this is the health's address, exactly as written.</summary>
    public override bool IsMatch(string uri) => string.Equals(uri, Address, StringComparison.Ordinal);

    /// <summary>The device's health now, as one JSON text.</summary>
    public override ValueTask<ReadResourceResult> ReadAsync(
        RequestContext<ReadResourceRequestParams> request, CancellationToken cancellationToken = default)
    {
        var reply = register.Report(states.Current, pretendParts, pictures);
        var health = new TextResourceContents
        {
            Uri = Address,
            MimeType = MimeType,
            Text = JsonSerializer.Serialize(reply, McpJsonUtilities.DefaultOptions)
        };
        return ValueTask.FromResult(new ReadResourceResult { Contents = [health] });
    }
}
