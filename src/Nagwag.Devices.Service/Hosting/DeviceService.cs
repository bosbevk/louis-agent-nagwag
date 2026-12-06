using LouisAgent.Abstractions.Messages;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Messages;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Messages.Start.Holes;

namespace Nagwag.Devices.Service.Hosting;

/// <summary>
/// The device service, built and ready to start. Once started it checks where it really listens, and lets requests
/// in only if that is the loopback address and nothing else; otherwise it stops.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0007-a-tool-call-carries-a-short-lived-token.md">decision record 0007: a tool call carries a short-lived token</seealso>
public sealed class DeviceService : IAsyncDisposable
{
    private readonly WebApplication _app;

    /// <summary>The service around the web app its builder made.</summary>
    internal DeviceService(WebApplication app) => _app = app;

    /// <summary>
    /// The service's own container, where a test finds its server. A program using the service can't reach it, so
    /// it can't open the gate itself.
    /// </summary>
    internal IServiceProvider Services => _app.Services;

    /// <summary>
    /// Starts the service, and opens its gate only if it listens on the loopback address alone; otherwise it stops it
    /// again, even if the caller has given up.
    /// </summary>
    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        await _app.StartAsync(cancellationToken);

        // What the server really bound is read back, so an address that came by any way at all is caught.
        var server = _app.Services.GetRequiredService<IServer>();
        var addresses = server.Features.Get<IServerAddressesFeature>()?.Addresses;
        var refusal = RefusalOf(addresses);
        if (refusal is null)
        {
            // Only now, with the addresses checked, may a request get past the gate.
            _app.Services.GetRequiredService<StartupGate>().Open();
            return;
        }

        // A failed check stops the service whether or not its caller still waits, so the stop never takes the
        // caller's token; the host's own shutdown timeout still bounds it. A stop that fails goes beneath the
        // refusal, never in its place.
        try
        {
            await _app.StopAsync(CancellationToken.None);
        }
        catch (Exception stopFailure)
        {
            throw new InvalidOperationException(refusal, stopFailure);
        }

        throw new InvalidOperationException(refusal);
    }

    /// <summary>Starts the service and runs it until the program is asked to stop.</summary>
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        await StartAsync(cancellationToken);
        await _app.WaitForShutdownAsync(cancellationToken);
    }

    /// <summary>Stops the service if it runs, and lets its server go.</summary>
    public ValueTask DisposeAsync() => _app.DisposeAsync();

    /// <summary>
    /// Why the service mustn't run on these addresses, or nothing when they are loopback only. No address at all
    /// proves nothing, so it is refused too.
    /// </summary>
    private static string? RefusalOf(ICollection<string>? addresses)
    {
        if (addresses is null || addresses.Count == 0)
            return MessageText.Template(DeviceServiceStartMessage.NoAddressToCheck);

        if (!LoopbackGuard.TryFindOutsideAddress(addresses, out var outside))
            return null;

        var notLoopback = new AddressNotLoopbackHoles(outside);
        return MessageText.Format(DeviceServiceStartMessage.AddressNotLoopback, notLoopback);
    }
}
