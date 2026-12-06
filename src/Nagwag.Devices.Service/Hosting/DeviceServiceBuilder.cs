using System.Net;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Service.Messages;
using Nagwag.Devices.Service.Messages.Holes;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Hosting;

/// <summary>
/// Puts the device service together for one camera: its tools over MCP at /mcp, on the loopback address only, and
/// the camera's range from its settings. A setting that would open an address or widen the range stops it here.
/// </summary>
/// <remarks>
/// Builder: the program and a test take the same steps, Create, a With… for what differs, then Build, and Build
/// alone writes what keeps the service safe, so no caller can leave a step out or put a change after it. The
/// service it builds owns starting and running.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0007-a-tool-call-carries-a-short-lived-token.md">decision record 0007: a tool call carries a short-lived token</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0137-a-host-composes-through-one-builder.md">the framework's ADR 0137: the shape of a builder</seealso>
public sealed class DeviceServiceBuilder
{
    /// <summary>The port the service listens on, on the loopback address.</summary>
    private const int Port = 5100;

    /// <summary>Where MCP is served.</summary>
    private const string McpPath = "/mcp";

    private readonly WebApplicationBuilder _web;
    private readonly ICameraPan _camera;
    private readonly List<Action<IWebHostBuilder>> _webHostChanges = [];

    /// <summary>A builder for the service on this camera, reading the program's settings.</summary>
    private DeviceServiceBuilder(WebApplicationBuilder web, ICameraPan camera)
    {
        _web = web;
        _camera = camera;
    }

    /// <summary>Starts putting the service together for this camera, with the program's arguments.</summary>
    public static DeviceServiceBuilder Create(string[] args, ICameraPan camera) =>
        new(WebApplication.CreateBuilder(args), camera);

    /// <summary>
    /// Changes the web host before the service is built, such as to serve it in memory for a test. The loopback
    /// rules are applied after every change, so none can open an address.
    /// </summary>
    public DeviceServiceBuilder WithWebHost(Action<IWebHostBuilder> change)
    {
        _webHostChanges.Add(change);
        return this;
    }

    /// <summary>
    /// Builds the service, ready to start, or refuses a setting that would open an address or widen the range.
    /// </summary>
    public DeviceService Build()
    {
        foreach (var change in _webHostChanges)
            change(_web.WebHost);

        // A setting can hand Kestrel an address beside the code's, so one that would is refused before anything is
        // built, naming the key.
        if (LoopbackGuard.TryFindOpeningSetting(_web.Configuration, out var key))
        {
            var opening = new OpeningSettingHoles(key);
            var refusal = MessageText.Format(DeviceServiceStartMessage.OpeningSetting, opening);
            throw new InvalidOperationException(refusal);
        }

        // Only this machine may reach the service until it checks a caller's token, so the loopback address is
        // written here, where no setting can change it.
        _web.WebHost.ConfigureKestrel(kestrel =>
        {
            kestrel.Listen(IPAddress.Loopback, Port);
            kestrel.Listen(IPAddress.IPv6Loopback, Port);
        });

        // Each request stands alone, so a call cancelled by its caller is its request aborted, which reaches the
        // camera's token.
        var range = CameraRange();
        var cameraTools = new CameraTools(range, _camera);
        _web.Services.AddMcpServer()
            .WithHttpTransport(http => http.Stateless = true)
            .WithTools(cameraTools.ServerTools);

        var app = _web.Build();
        app.MapMcp(McpPath);
        return new DeviceService(app);
    }

    /// <summary>
    /// The camera's range from its settings, which must run left to right and stay within what the camera can turn.
    /// </summary>
    private PanLimits CameraRange()
    {
        var options = _web.Configuration.GetSection(CameraOptions.Section).Get<CameraOptions>() ?? new CameraOptions();

        if (options.MinDegrees >= options.MaxDegrees)
        {
            var backwards = new CameraRangeBackwardsHoles(options.MinDegrees, options.MaxDegrees);
            var refusal = MessageText.Format(DeviceServiceStartMessage.CameraRangeBackwards, backwards);
            throw new InvalidOperationException(refusal);
        }

        // The settings may narrow how far the camera turns, never widen it: its reach is in its own code.
        var reach = _camera.Reach;
        if (!reach.Allows(options.MinDegrees) || !reach.Allows(options.MaxDegrees))
        {
            var beyond = new CameraRangeBeyondReachHoles(
                options.MinDegrees, options.MaxDegrees, reach.MinDegrees, reach.MaxDegrees);
            var refusal = MessageText.Format(DeviceServiceStartMessage.CameraRangeBeyondReach, beyond);
            throw new InvalidOperationException(refusal);
        }

        return new PanLimits(options.MinDegrees, options.MaxDegrees);
    }
}
