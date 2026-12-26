using System.Text.Json;
using LouisAgent.Choices;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Noticed;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Health.Noticed;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Health.Reporting;

/// <summary>
/// Serves how the device is doing at nagwag://health, through MCP's resources/read: the camera's state and its health
/// register, as they stand when it is read, the parts the device runs as pretend, how the bench's picture switch
/// stands, which is what holds and not what its setting says, and the newest event the camera opened. Reading it asks
/// no driver.
/// </summary>
public sealed class HealthResource(
    HealthRegister register,
    CameraStates states,
    NewestEvent newestEvent,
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
            newestEvent is the last event the device opened since it started, or null. Its isDriving says only whether
            that event steers the camera now. None of this says whether anyone is there: ask motion_get_presence for
            that.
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
        var reply = ReportNow();
        var health = new TextResourceContents
        {
            Uri = Address,
            MimeType = MimeType,
            Text = JsonSerializer.Serialize(reply, McpJsonUtilities.DefaultOptions)
        };
        return ValueTask.FromResult(new ReadResourceResult { Contents = [health] });
    }

    /// <summary>The state and the newest event as they stand together, beside the register's own report.</summary>
    private HealthReply ReportNow()
    {
        OperatingState state;
        NoticedEvent? newest;

        // One hold over both reads: the camera can't change its state between them, so a later event, or its yes or no,
        // never stands beside an earlier state.
        using (states.Hold())
        {
            state = states.Current;
            newest = newestEvent.In(state);
        }

        // The hold is let go first, so the camera's states never wait for the register.
        return register.Report(state, pretendParts, pictures, newest);
    }
}
