using System.Text.Json;
using LouisAgent.Choices;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.Lights.Reporting;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Health;

namespace Nagwag.Devices.Service.Lights.Reporting;

/// <summary>
/// Serves the infrared lights' latest trusted reading at nagwag://infrared, through MCP's resources/read, from their
/// driver's memory. A reading gone stale, or lights that stopped, is a failed read, and marks the lights down.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class LightsResource(IInfraredLights lights, PartCalls calls) : McpServerResource
{
    /// <summary>The one address the lights' reading is read at.</summary>
    public const string Address = "nagwag://infrared";

    /// <summary>What the reading is written as.</summary>
    public const string MimeType = "application/json";

    /// <summary>The part a read asks.</summary>
    private static readonly DevicePart[] Lights = [DevicePart.InfraredLights];

    /// <inheritdoc />
    public override ResourceTemplate ProtocolResourceTemplate { get; } = new()
    {
        Name = DeviceResource.Infrared.Wire(),
        Title = "infrared.reading",
        UriTemplate = Address,
        MimeType = MimeType,
        Description = """
            The infrared lights' latest trusted reading: their current in amps and board temperature in °C, with the
            UTC time it was read. A value not measured says measured false; a stale or stopped reading fails to read.
            """
    };

    /// <inheritdoc />
    public override IReadOnlyList<object> Metadata { get; } = [];

    /// <summary>Whether this is the reading's address, exactly as written.</summary>
    public override bool IsMatch(string uri) => string.Equals(uri, Address, StringComparison.Ordinal);

    /// <summary>The lights' latest trusted reading, as one JSON text.</summary>
    public override async ValueTask<ReadResourceResult> ReadAsync(
        RequestContext<ReadResourceRequestParams> request, CancellationToken cancellationToken = default)
    {
        // The driver answers from memory, taking neither the lights' turn nor the hardware; its refusal goes the one
        // way every call to a driver goes, so it marks the lights down.
        var sample = await calls.RunAsync(Lights, _ => Task.FromResult(lights.ReadLatest()), cancellationToken);

        var reply = LightsReply.Of(sample);
        var reading = new TextResourceContents
        {
            Uri = Address,
            MimeType = MimeType,
            Text = JsonSerializer.Serialize(reply, McpJsonUtilities.DefaultOptions)
        };
        return new ReadResourceResult { Contents = [reading] };
    }
}
