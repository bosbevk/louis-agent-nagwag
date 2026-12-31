using System.Runtime.ExceptionServices;
using LouisAgent.Abstractions.Messages;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting.Composition;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Messages.Start.Holes;
using Nagwag.Devices.Service.Settings.Changed;
using Nagwag.Devices.Service.Settings.Stills;

namespace Nagwag.Devices.Service.Hosting;

/// <summary>
/// The device host, built and ready to start. Once started it checks where it really listens, and lets requests
/// in only if that is the loopback address and nothing else; otherwise it stops.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0007-a-tool-call-carries-a-short-lived-token.md">decision record 0007: a tool call carries a short-lived token</seealso>
public sealed class DeviceHost : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly DeviceProfile _profile;
    private readonly FittedComposition? _composition;

    /// <summary>
    /// The host around the web app its builder made, for a device of this kind, and how it was put together, when its
    /// builder was told.
    /// </summary>
    internal DeviceHost(WebApplication app, DeviceProfile profile, FittedComposition? composition)
    {
        _app = app;
        _profile = profile;
        _composition = composition;
    }

    /// <summary>
    /// The service's own container, where a test finds its server. A program using the service can't reach it, so
    /// it can't open the gate itself.
    /// </summary>
    internal IServiceProvider Services => _app.Services;

    /// <summary>
    /// Starts the service, qualifies the drivers that must prove themselves, and opens its gate only if it listens on
    /// the loopback address alone; otherwise it holds the lights dark and stops it again, even if the caller has given
    /// up.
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
            // Only with the addresses checked are the drivers qualified, each within its deadline, and only then may
            // a request get past the gate and the camera start its work. A stop of the program ends the wait.
            var stopping = _app.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
            using var start = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, stopping);
            // Whoever runs the device hears which of its parts are pretend before any is qualified; a device put
            // together by hand, with no composition, says nothing of it.
            if (_composition is { } composition)
                LogPretendParts(composition);
            LogNoMotors();
            LogPictureSwitch();
            LogKeptOpen();
            LogUsualFocus();
            LogChangedSettings();
            await QualifyAsync(start.Token);
            _app.Services.GetRequiredService<StartupSignal>().Open();
            return;
        }

        // A failed check holds the lights dark first, then stops the service whether or not its caller still waits,
        // so the stop never takes the caller's token; the host's own shutdown timeout still bounds it. An inhibit or
        // a stop that fails goes beneath the refusal, never in its place.
        List<Exception> beneath = [];
        await TryAsync(() => _app.Services.GetRequiredService<LightsInhibit>().AssertAsync(), beneath);
        await TryAsync(() => _app.StopAsync(CancellationToken.None), beneath);
        throw beneath.Count switch
        {
            0 => new InvalidOperationException(refusal),
            1 => new InvalidOperationException(refusal, beneath[0]),
            _ => new InvalidOperationException(refusal, new AggregateException(beneath))
        };
    }

    /// <summary>
    /// Starts the service and runs it until the program is asked to stop, by Ctrl+C, a closed window or a lost SSH line
    /// alike, then runs the device's own orderly stop, even when the host's stop rethrows a part that failed. The
    /// caller hears the host's failure and any of the stop's beside it, so an unfinished stop is always a failed run.
    /// </summary>
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        // Listened for until the orderly stop is over, so a window closed halfway through it can't cut it off.
        using var window = new ClosedWindow(_app.Services.GetRequiredService<IHostApplicationLifetime>());
        await StartAsync(cancellationToken);
        ExceptionDispatchInfo? hostFailure = null;
        try
        {
            await _app.WaitForShutdownAsync(cancellationToken);
        }
        catch (Exception failure)
        {
            // Kept, never thrown from a finally: the device's stop runs first, and then the two are told together.
            hostFailure = ExceptionDispatchInfo.Capture(failure);
        }

        var ours = await _app.Services.GetRequiredService<OrderlyStop>().RunAsync();
        ThrowIfStopFailed(hostFailure, ours);
    }

    /// <summary>Stops the service if it runs, and lets its server go.</summary>
    public ValueTask DisposeAsync() => _app.DisposeAsync();

    /// <summary>Tells whoever runs the device, once, which of its parts are pretend, or that none is.</summary>
    private void LogPretendParts(FittedComposition composition)
    {
        var logger = _app.Services.GetRequiredService<ILogger<DeviceHost>>();
        if (composition.PretendParts.Count == 0)
        {
            logger.LogInformation("{Started}", MessageText.Template(DeviceServiceStartMessage.NoPartsPretend));
            return;
        }

        var pretend = new PartsPretendHoles(HealthLines.Named(composition.PretendParts));
        logger.LogInformation("{Started}", MessageText.Format(DeviceServiceStartMessage.PartsPretend, pretend));
    }

    /// <summary>Tells whoever runs a device without motors, once, that it offers no turning.</summary>
    private void LogNoMotors()
    {
        if (_profile.Turns)
            return;

        var logger = _app.Services.GetRequiredService<ILogger<DeviceHost>>();
        logger.LogInformation("{Started}", MessageText.Template(DeviceServiceStartMessage.NoMotors));
    }

    /// <summary>
    /// Warns whoever runs the device, once, that the bench's picture switch is on, or why it opens nothing when
    /// it is set on, as it is by default, or its setting can't be read.
    /// </summary>
    private void LogPictureSwitch()
    {
        var pictures = _app.Services.GetRequiredService<PictureSwitch>();
        if (WarningOf(pictures.State) is not { } warning)
            return;

        var logger = _app.Services.GetRequiredService<ILogger<DeviceHost>>();
        logger.LogWarning("{Switch}", MessageText.Template(warning));
    }

    /// <summary>Tells whoever runs the device, once, that its board's camera can be kept open between photos.</summary>
    private void LogKeptOpen()
    {
        if (_app.Services.GetService<ICameraHardware>() is not { CanStayOpen: true })
            return;

        var logger = _app.Services.GetRequiredService<ILogger<DeviceHost>>();
        logger.LogInformation("{Started}", MessageText.Template(DeviceServiceStartMessage.CameraKeptOpen));
    }

    /// <summary>
    /// Warns whoever runs a device with a camera, once, that its usual photos are set to look for focus, or that the
    /// setting does nothing beside a camera that can be kept open.
    /// </summary>
    private void LogUsualFocus()
    {
        if (_app.Services.GetService<ICamera>() is not { } camera)
            return;
        if (!_app.Services.GetRequiredService<IOptions<CameraStillOptions>>().Value.UsualPicturesSearchForFocus)
            return;

        var warning = camera.MayKeepItsModuleOpen
            ? DeviceServiceStartMessage.UsualPicturesSearchBesideOpenCamera
            : DeviceServiceStartMessage.UsualPicturesSearchForFocus;
        var logger = _app.Services.GetRequiredService<ILogger<DeviceHost>>();
        logger.LogWarning("{Setting}", MessageText.Template(warning));
    }

    /// <summary>Names, once, the settings that aren't at their default.</summary>
    private void LogChangedSettings()
    {
        // A category of its own, so the line stands apart from what the host warns of.
        var logger = _app.Services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(ChangedSettings));
        var changed = ChangedSettings.DescribeFrom(_app.Configuration, OwnSettings.Sections);
        logger.LogInformation("{Settings}", changed);
    }

    /// <summary>What the start warns of a picture switch that stands like this; nothing for a plain off.</summary>
    internal static DeviceServiceStartMessage? WarningOf(SwitchState pictures) => pictures switch
    {
        SwitchState.Off => null,
        SwitchState.On => DeviceServiceStartMessage.PicturesInWatchingOn,
        SwitchState.OffWithAMotor => DeviceServiceStartMessage.PicturesInWatchingWithAMotor,
        SwitchState.OffBesideThisFlow => DeviceServiceStartMessage.PicturesInWatchingBesideThisFlow,
        SwitchState.OffUnreadable => DeviceServiceStartMessage.PicturesInWatchingUnreadable,
        _ => throw new ArgumentOutOfRangeException(nameof(pictures), pictures, null)
    };

    /// <summary>
    /// Qualifies the drivers. A start that fails here, a stop of the program included, stops the app first and then
    /// runs the device's orderly stop, and the caller hears the start's failure, with a failed app stop and any of the
    /// stop's beside it.
    /// </summary>
    private async Task QualifyAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _app.Services.GetRequiredService<StartupQualification>().RunAsync(cancellationToken);
        }
        catch (Exception failure)
        {
            List<Exception> beside = [];
            await TryAsync(() => _app.StopAsync(CancellationToken.None), beside);
            beside.AddRange(await _app.Services.GetRequiredService<OrderlyStop>().RunAsync());
            if (beside.Count == 0)
                throw;
            throw new AggregateException([failure, .. beside]);
        }
    }

    /// <summary>
    /// Throws what the run came to: the host's failure as it was thrown when the stop was clean, the host's first and
    /// the stop's beside it when both failed, and the stop's own failure after a clean host; nothing when all was
    /// clean.
    /// </summary>
    private static void ThrowIfStopFailed(ExceptionDispatchInfo? hostFailure, IReadOnlyList<Exception> ours)
    {
        if (ours.Count == 0)
        {
            hostFailure?.Throw();
            return;
        }

        if (hostFailure is not null)
            throw new AggregateException([hostFailure.SourceException, .. ours]);
        throw new OrderlyStopFailedException(ours.Count == 1 ? ours[0] : new AggregateException(ours));
    }

    /// <summary>Runs one step of a refusal, keeping its failure to go beneath the refusal.</summary>
    private static async Task TryAsync(Func<Task> step, List<Exception> failures)
    {
        try
        {
            await step();
        }
        catch (Exception failure)
        {
            failures.Add(failure);
        }
    }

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
