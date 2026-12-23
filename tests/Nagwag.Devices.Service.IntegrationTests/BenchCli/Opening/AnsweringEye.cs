using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;
using Nagwag.Devices.Service.Health.Reporting;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Opening;

/// <summary>
/// A server that speaks the Eye's protocol and answers whatever a test gives it as its health, on a port of its own.
/// </summary>
internal sealed class AnsweringEye : IAsyncDisposable
{
    private readonly WebApplication _server;

    /// <summary>A server that will answer this, not started yet.</summary>
    private AnsweringEye(string health)
    {
        var served = new McpServerResourceCreateOptions
        {
            Name = "health",
            UriTemplate = HealthResource.Address
        };
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddMcpServer()
            .WithHttpTransport(http => http.Stateless = true)
            .WithResources([McpServerResource.Create(() => health, served)]);
        _server = builder.Build();
        _server.MapMcp("/mcp");
    }

    /// <summary>Where it answers.</summary>
    public Uri Address => new($"{_server.Urls.Single()}/mcp");

    /// <summary>Starts a server that answers this as its health.</summary>
    public static async Task<AnsweringEye> StartAsync(string health)
    {
        var eye = new AnsweringEye(health);
        await eye._server.StartAsync();
        return eye;
    }

    /// <summary>Stops it and lets its port go.</summary>
    public ValueTask DisposeAsync() => _server.DisposeAsync();
}
