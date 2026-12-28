using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Health.Reporting;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Opening;

/// <summary>A server that speaks the Eye's protocol and answers whatever a test gives it as its health.</summary>
internal sealed class AnsweringEye : IAsyncDisposable
{
    /// <summary>
    /// The last thing a whole health holds, how warm the Eye is, of one that can't read it: for a test that writes a
    /// health by hand.
    /// </summary>
    public const string UnreadWarmth =
        """
        "warmth":{"answeredAtUtc":"2027-01-10T18:00:07Z","temperatures":[
        {"of":"pi_chip","celsius":{"measured":false,"value":null},"readAtUtc":null,"missing":"unreadable",
        "limits":null}],"camera":null}
        """;

    private readonly WebApplication _server;

    /// <summary>
    /// A server that will answer this, not started yet, on this port or, with none given, on a free one. It lists
    /// these tools, by their names alone, and each does nothing.
    /// </summary>
    public AnsweringEye(string health, int port = 0, IReadOnlyList<string>? tools = null)
    {
        var listed = (tools ?? []).Select(name =>
            McpServerTool.Create(() => "Nothing was done.", new McpServerToolCreateOptions { Name = name }));
        var served = new McpServerResourceCreateOptions
        {
            Name = "health",
            UriTemplate = HealthReply.Address
        };
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls($"http://127.0.0.1:{port}");
        builder.Services.AddMcpServer()
            .WithHttpTransport(http => http.Stateless = true)
            .WithTools(listed)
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
