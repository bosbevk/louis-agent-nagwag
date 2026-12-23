using System.Collections.Concurrent;
using LouisAgent.Choices;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Pretend;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Eye;

/// <summary>
/// A server that takes the place of a pretend Eye, with the Eye's own tools. Asked how it is it says once that all of
/// it is pretend, and every time after that its head is real, as when a tunnel to the bench opens in between. It keeps
/// every call it gets, and does nothing with one.
/// </summary>
internal sealed class TurnedRealEye : IAsyncDisposable
{
    private readonly ConcurrentQueue<DeviceTool> _calls = new();
    private readonly WebApplication _server;
    private int _reads;

    /// <summary>A server for this port, not started yet.</summary>
    private TurnedRealEye(int port)
    {
        var health = new McpServerResourceCreateOptions
        {
            Name = "health",
            UriTemplate = HealthReply.Address
        };
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls($"http://127.0.0.1:{port}");
        builder.Services.AddMcpServer()
            .WithHttpTransport(http => http.Stateless = true)
            .WithResources([McpServerResource.Create(TellHealth, health)])
            .WithTools(Enum.GetValues<DeviceTool>().Select(List));
        _server = builder.Build();
        _server.MapMcp("/mcp");
    }

    /// <summary>Every call it got, in order.</summary>
    public IReadOnlyList<DeviceTool> Calls => [.. _calls];

    /// <summary>
    /// Ends this Eye and answers at its address from then on. The Eye has noticed someone by then, so whoever has it
    /// notice them again finds that done.
    /// </summary>
    public static async Task<TurnedRealEye> TakeOverAsync(PretendEye eye)
    {
        await eye.NoticeSomeoneAsync();
        await eye.DisposeAsync();

        var taker = new TurnedRealEye(eye.Address.Port);
        await taker._server.StartAsync();
        return taker;
    }

    /// <summary>Stops it and lets its port go.</summary>
    public ValueTask DisposeAsync() => _server.DisposeAsync();

    /// <summary>All pretend the first time it is asked, and with a real head ever after.</summary>
    private string TellHealth() =>
        Interlocked.Increment(ref _reads) == 1 ? PretendCheckTests.AllPretend : PretendCheckTests.RealHead;

    /// <summary>This tool under its own name. A call to it is kept, and does nothing.</summary>
    private McpServerTool List(DeviceTool tool)
    {
        var listing = new McpServerToolCreateOptions { Name = tool.Wire() };
        return McpServerTool.Create(() => _calls.Enqueue(tool), listing);
    }
}
