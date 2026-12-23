using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Health.Reporting;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Opening;

/// <summary>A server that speaks the Eye's protocol and answers whatever a test gives it as its health.</summary>
internal sealed class AnsweringEye : IAsyncDisposable
{
    private readonly WebApplication _server;

    /// <summary>
    /// A server that will answer this, not started yet, on this port or, with none given, on a free one.
    /// </summary>
    public AnsweringEye(string health, int port = 0)
    {
        var served = new McpServerResourceCreateOptions
        {
            Name = "health",
            UriTemplate = HealthReply.Address
        };
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls($"http://127.0.0.1:{port}");
        builder.Services.AddMcpServer()
            .WithHttpTransport(http => http.Stateless = true)
            .WithResources([McpServerResource.Create(() => health, served)]);
        _server = builder.Build();
        _server.MapMcp("/mcp");
    }

    /// <summary>Where it answers, once it started.</summary>
    public Uri Address => new($"{_server.Urls.Single()}/mcp");

    /// <summary>Starts a server that answers this as its health, on a port of its own.</summary>
    public static async Task<AnsweringEye> StartAsync(string health)
    {
        var eye = new AnsweringEye(health);
        await eye.StartAsync();
        return eye;
    }

    /// <summary>Starts answering.</summary>
    public Task StartAsync() => _server.StartAsync();

    /// <summary>Stops it and lets its port go.</summary>
    public ValueTask DisposeAsync() => _server.DisposeAsync();
}
