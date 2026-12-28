using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Control.Events;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Tests.State;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Unnoticed;

/// <summary>
/// The whole service in memory, with people who walk past its presence sensors and what it then says of itself. Its
/// clock never moves past a health check, a turn of the head or a read that is still at work.
/// </summary>
internal sealed class UncountedDrive(CameraScenario scenario) : IAsyncDisposable
{
    /// <summary>How long somebody who walks past is in view, and the quiet after them.</summary>
    private static readonly TimeSpan Passing = TimeSpan.FromSeconds(2);

    /// <summary>How long a call may take, in real time.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>One reading of the sensors at the default sample period.</summary>
    private static readonly TimeSpan Sample = new ControllerOptions().PresenceSamplePeriod;

    /// <summary>The deadlines of the calls the device makes by itself: a check, a turn and a read.</summary>
    private static readonly TimeSpan[] Deadlines =
    [
        new HealthOptions().CheckDeadline, new CameraOptions().AimDeadline, new PresenceOptions().ReadDeadline
    ];

    /// <summary>The service with every setting at its default.</summary>
    public UncountedDrive()
        : this(new CameraScenario())
    {
    }

    /// <summary>The service itself.</summary>
    public CameraScenario Scenario { get; } = scenario;

    /// <summary>Somebody in view of both sensors, four metres off.</summary>
    public static PresenceReading Moving() => new(new RadarReading(true, 4), new HeatReading(true));

    /// <summary>Starts the service watching, with a client connected.</summary>
    public Task StartAsync() => Scenario.StartWatchingAsync();

    /// <summary>The sensors read this for this long, a sample at a time.</summary>
    public async Task ReadForAsync(PresenceReading reading, TimeSpan time)
    {
        for (var passed = TimeSpan.Zero; passed < time; passed += Sample)
            await ReadOnceAsync(reading);
    }

    /// <summary>
    /// Somebody is in view for two seconds, then nobody for two, and the controller has taken all it was told.
    /// </summary>
    public async Task WalkPastAsync()
    {
        await ReadForAsync(Moving(), Passing);
        await ReadForAsync(Nobody(), Passing);
        await SettleAsync();
    }

    /// <summary>Every driver is asked how its parts are, at once, and the controller has heard what changed.</summary>
    public async Task CheckAsync()
    {
        await Scenario.Register.RefreshAsync(CancellationToken.None);
        await SettleAsync();
    }

    /// <summary>
    /// Waits until the controller has taken what it was told: it reads a clear the board sends after it, for a request
    /// nobody made, and that request is closed then.
    /// </summary>
    public async Task SettleAsync()
    {
        var request = AlertRequestId.New();
        Scenario.Flow.Send(new FlowInput.AlertControl(request, AlertControlKind.Clear));

        var closed = Scenario.Server.Services.GetRequiredService<ClosedRequests>();
        await UntilAsync(() => closed.IsClosed(request), "The board's clear");
    }

    /// <summary>The health page, read over MCP as a caller reads it.</summary>
    public static async Task<HealthReply> ReadPageAsync(McpClient client)
    {
        var read = await client.ReadResourceAsync(HealthReply.Address);
        var text = read.Contents.OfType<TextResourceContents>().Single().Text;
        return JsonSerializer.Deserialize<HealthReply>(text, McpJsonUtilities.DefaultOptions)!;
    }

    /// <summary>This drive's own health page.</summary>
    public Task<HealthReply> PageAsync() => ReadPageAsync(Scenario.Client);

    /// <summary>What the device says of being ready, on its page and to .NET's health checks.</summary>
    public async Task<(Readiness Page, HealthStatus DotNet)> SaidAsync()
    {
        var health = Scenario.Server.Services.GetRequiredService<HealthCheckService>();
        return ((await PageAsync()).Readiness, (await health.CheckHealthAsync()).Status);
    }

    /// <summary>Stops the service.</summary>
    public ValueTask DisposeAsync() => Scenario.DisposeAsync();

    /// <summary>One sample period passes, and it waits until the sensors have been read in it.</summary>
    private async Task ReadOnceAsync(PresenceReading reading)
    {
        // It yields instead of sleeping, since a call on the pretend parts ends at once.
        var waited = Stopwatch.StartNew();
        while (Deadlines.Any(Scenario.Clock.Runs))
        {
            Assert.That(waited.Elapsed, Is.LessThan(Patience), "The call at work never ended.");
            await Task.Yield();
        }

        await UntilTimersRanAsync(Scenario.Clock);
        Scenario.Presence.Sense(reading);
        var taken = Scenario.Presence.Taken;
        Scenario.Clock.Advance(Sample);
        await UntilAsync(() => Scenario.Presence.Taken > taken, "The sensors' next reading");
    }
}
