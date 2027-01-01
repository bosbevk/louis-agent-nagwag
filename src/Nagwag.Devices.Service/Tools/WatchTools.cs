using System.ComponentModel;
using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Camera.Watching;
using Nagwag.Devices.Contract.Kept.Reading;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Camera.Watching;
using Nagwag.Devices.Service.Gate;

namespace Nagwag.Devices.Service.Tools;

/// <summary>
/// The tool a program asks for a watch with, and goes on asking with. It takes no photo and opens no camera: it only
/// says that somebody wants one, and hears what the device allows.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class WatchTools
{
    private readonly WatchLease _lease;

    /// <summary>The tool over the one watch this device has, which every program shares.</summary>
    public WatchTools(WatchLease lease)
    {
        _lease = lease;

        // It changes how long the camera may be open, destroys nothing, and asking twice is asking once.
        var watch = new McpServerToolCreateOptions
        {
            Name = DeviceTool.CameraWatch.Wire(),
            Title = "camera.watch",
            ReadOnly = false,
            Destructive = false,
            Idempotent = true,
            OpenWorld = true,
            UseStructuredContent = true,
            SerializerOptions = WatchWire.Options
        };
        ServerTools = [McpServerTool.Create(typeof(WatchTools).GetMethod(nameof(Watch))!, this, watch)];
    }

    /// <summary>The tool, as an MCP server lists and calls it.</summary>
    public IReadOnlyList<McpServerTool> ServerTools { get; }

    /// <summary>Asks for the watch, or for it to go on, and says what the device allows now.</summary>
    [Description("""
        Asks for a watch, a photo every half second, or for one to go on. It holds for 10 seconds after the last time
        anybody asked, so ask again every few seconds for as long as you want it. Asking takes no photo and never opens
        the camera by itself: the device opens it only when its own sensors have just noticed something, and closes it
        again when it gets warm. The photos are read apart, as a resource.
        state says what the watch has now: open, a photo every half second; slowed, single photos further apart;
        stopped, none until the camera has cooled; not_allowed, none. reason says why it isn't open: heat, the camera is
        warm; heat_unread, nobody can tell how warm it is; device_state, the device's state allows no photos;
        not_renewed, nobody had asked lately, which the first answer of a watch says too; no_sign, the sensors noticed
        nothing lately; one_sensor_alone, only one sensor notices something, and nothing new for a minute;
        one_sensor_used_up, only one sensor notices movement, and the 15 minutes an hour it may have are used up;
        sensors_not_counted, the sensors can't be counted on now. None of these says that nobody is there. sinceUtc says
        since when it has been so.
        """)]
    public WatchReply Watch(RequestContext<CallToolRequestParams> call)
    {
        // A call the gate didn't let in renews nothing.
        _ = AdmittedCall.TicketFor(call, DeviceTool.CameraWatch);
        return _lease.Renew();
    }
}
