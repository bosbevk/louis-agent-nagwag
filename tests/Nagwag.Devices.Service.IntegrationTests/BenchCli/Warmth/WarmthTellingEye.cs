using System.Collections.Concurrent;
using LouisAgent.Choices;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Tools;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Warmth;

/// <summary>
/// A server on the Eye's own port with the Eye's tools, whose health says what a test has it say of its warmth. It may
/// offer tools of its own besides, and it keeps every call it gets and does nothing with one.
/// </summary>
internal sealed class WarmthTellingEye : IAsyncDisposable
{
    /// <summary>What an Eye says that can't read its chip.</summary>
    public const string Unreadable =
        """
        {"of":"pi_chip","celsius":{"measured":false,"value":null},"readAtUtc":null,"missing":"unreadable",
        "limits":null}
        """;

    private readonly ConcurrentQueue<string> _calls = new();
    private readonly TaskCompletionSource _hangs = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly WebApplication _server;
    private volatile string? _health;

    /// <summary>A server that says this of its chip, not started yet.</summary>
    private WarmthTellingEye(string chip, IEnumerable<string> toolsBesides)
    {
        Say(chip);
        var health = new McpServerResourceCreateOptions
        {
            Name = DeviceResource.Health.Wire(),
            UriTemplate = HealthReply.Address
        };
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:5100");
        builder.Services.AddMcpServer()
            .WithHttpTransport(http => http.Stateless = true)
            .WithResources([McpServerResource.Create(TellHealthAsync, health)])
            .WithTools(Enum.GetValues<DeviceTool>().Select(tool => tool.Wire()).Concat(toolsBesides).Select(List));
        _server = builder.Build();
        _server.MapMcp("/mcp");
    }

    /// <summary>Where it answers.</summary>
    public Uri Address => new($"{_server.Urls.Single()}/mcp");

    /// <summary>The name of every tool it was asked for, in order.</summary>
    public IReadOnlyList<string> Calls => [.. _calls];

    /// <summary>Done once it was asked for its health and keeps whoever asked waiting.</summary>
    public Task KeepsSomebodyWaiting => _hangs.Task;

    /// <summary>
    /// What an Eye says whose chip was this warm so many seconds before it answered. The number stands as it is written
    /// here.
    /// </summary>
    public static string Number(string celsius, double secondsOld = 6)
    {
        var readAt = AnsweredAt.AddSeconds(-secondsOld);
        return $$$"""
            {"of":"pi_chip","celsius":{"measured":true,"value":{{{celsius}}}},
            "readAtUtc":"{{{readAt.UtcDateTime:O}}}","missing":null,"limits":null}
            """;
    }

    /// <summary>Starts a server that says this of its chip, and offers these tools besides the Eye's own.</summary>
    public static async Task<WarmthTellingEye> StartAsync(string chip, params IEnumerable<string> toolsBesides)
    {
        var eye = new WarmthTellingEye(chip, toolsBesides);
        await eye._server.StartAsync();
        return eye;
    }

    /// <summary>Has it say this of its chip from now on.</summary>
    public void Say(string chip) =>
        _health = $$$"""
            {"state":"watching","readiness":"ready","parts":[],"heldWork":null,"monitoring":[],"pretendParts":[],
            "picturesInWatching":"off","newestEvent":null,
            "warmth":{"answeredAtUtc":"{{{AnsweredAt.UtcDateTime:O}}}","temperatures":[{{{chip}}}],"camera":null}}
            """;

    /// <summary>Has it take every ask for its health from now on, and never answer.</summary>
    public void FallSilent() => _health = null;

    /// <summary>Stops it and lets its port go.</summary>
    public ValueTask DisposeAsync() => _server.DisposeAsync();

    /// <summary>The Eye's time of day at each of its answers.</summary>
    private static DateTimeOffset AnsweredAt { get; } = new(2027, 1, 10, 18, 0, 7, TimeSpan.Zero);

    /// <summary>Its health, or nothing for as long as whoever asked still waits.</summary>
    private async Task<string> TellHealthAsync(CancellationToken leaving)
    {
        if (_health is { } health) return health;

        _hangs.TrySetResult();
        await Task.Delay(Timeout.InfiniteTimeSpan, leaving);
        return "";
    }

    /// <summary>A tool under this name that says it only reads. A call to it is kept, and does nothing.</summary>
    private McpServerTool List(string tool)
    {
        var listing = new McpServerToolCreateOptions
        {
            Name = tool,
            ReadOnly = true,
            Destructive = false
        };
        return McpServerTool.Create(() => _calls.Enqueue(tool), listing);
    }
}
