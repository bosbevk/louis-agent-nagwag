using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Tests.Control;

namespace Nagwag.Devices.Service.Tests.Health.Waking;

/// <summary>
/// The health page as a caller reads it, over a real client and server in memory: a whole service's, or the one a test
/// puts over a controller it drives.
/// </summary>
internal sealed class HealthPage(McpClient client, InMemoryMcp? served = null) : IAsyncDisposable
{
    /// <summary>How long a test waits, in real time, for the server to answer or the page to change.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>Serves the health of this controller's camera.</summary>
    public static async Task<HealthPage> ServedAsync(ControllerRig rig)
    {
        var health = new HealthResource(rig.Register, rig.States, rig.LastWaking, [], SwitchState.Off,
            PiWarmth.Pretend());
        var served = await InMemoryMcp.StartAsync([], [health]);
        return new HealthPage(served.Client, served);
    }

    /// <summary>The whole page as it stands now.</summary>
    public async Task<JsonElement> ReadAsync()
    {
        var read = await client.ReadResourceAsync(HealthResource.Address).AsTask().WaitAsync(Patience);
        return JsonElement.Parse(((TextResourceContents)read.Contents.Single()).Text);
    }

    /// <summary>What the page tells of the newest event now.</summary>
    public async Task<PageWaking?> ReadWakingAsync() => PageWaking.ReadFrom(await ReadAsync());

    /// <summary>
    /// What the page tells of the newest event, read again until it is another than the one it named before, or as it
    /// stands once the test's patience runs out, so an event that never came fails on the test's own assertion.
    /// </summary>
    public Task<PageWaking?> UntilAnotherAsync(PageWaking? before) =>
        UntilAsync(waking => waking is not null && waking.EventId != before?.EventId && waking.IsDriving);

    /// <summary>
    /// What the page tells of the newest event, read again until this holds, or as it stands once the test's patience
    /// runs out.
    /// </summary>
    public async Task<PageWaking?> UntilAsync(Func<PageWaking?, bool> holds)
    {
        // The state turns a moment before the ledger opens the event, so a page read in between is only a little early.
        var patience = Stopwatch.StartNew();
        var waking = await ReadWakingAsync();
        while (!holds(waking) && patience.Elapsed < Patience)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(20));
            waking = await ReadWakingAsync();
        }

        return waking;
    }

    /// <summary>Closes the server the test put up; a whole service closes its own.</summary>
    public async ValueTask DisposeAsync()
    {
        if (served is not null)
            await served.DisposeAsync();
    }
}
