using System.Net;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Tools;

var app = Program.Build(args);
await app.RunAsync();

/// <summary>
/// The device service: the camera's tools, offered over MCP to this machine alone, on the pretend camera.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0002-tools-over-mcp-events-over-mqtt.md">decision record 0002: tools travel over MCP</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0007-a-tool-call-carries-a-short-lived-token.md">decision record 0007: a tool call carries a short-lived token</seealso>
public partial class Program
{
    /// <summary>The port the service listens on, on the loopback address.</summary>
    private const int Port = 5100;

    /// <summary>Where MCP is served.</summary>
    private const string McpPath = "/mcp";

    /// <summary>
    /// Puts the program together, ready to run. A test can change the web host before it is built, such as to serve
    /// it in memory.
    /// </summary>
    public static WebApplication Build(string[] args, Action<IWebHostBuilder>? changeWebHost = null)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Only this machine may reach the service until it checks a caller's token, so the loopback address is
        // written here, where no setting can change it.
        builder.WebHost.ConfigureKestrel(kestrel =>
        {
            kestrel.Listen(IPAddress.Loopback, Port);
            kestrel.Listen(IPAddress.IPv6Loopback, Port);
        });
        changeWebHost?.Invoke(builder.WebHost);

        // One camera, one range and one set of tools for it, which keeps the camera's one move at a time.
        var eyeRange = new PanLimits(-35, 35);
        var camera = new PretendCamera();
        var cameraTools = new CameraTools(eyeRange, camera);
        builder.Services.AddMcpServer().WithHttpTransport().WithTools(cameraTools.ServerTools);

        var app = builder.Build();
        app.MapMcp(McpPath);
        return app;
    }
}
