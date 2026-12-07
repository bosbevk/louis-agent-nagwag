using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Thermal;

namespace Nagwag.Devices.Service.Tests.Tools.Fakes;

/// <summary>
/// A presence and heat sensor that never finishes a reading on its own, so a test can cancel the call mid-read and
/// see the cancellation reach the sensor.
/// </summary>
internal sealed class HeldSensor : IPresenceSensor, IThermalSensor
{
    private readonly TaskCompletionSource _reading = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _cancelled = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Done once a reading has reached the sensor.</summary>
    public Task Reading => _reading.Task;

    /// <summary>Done once a reading's token was cancelled and the sensor stopped.</summary>
    public Task Cancelled => _cancelled.Task;

    /// <summary>Its radar reaches as far as the pretend one's.</summary>
    public double RadarReachMetres => 5.0;

    /// <summary>All three of its parts are ok; a held sensor is only ever slow.</summary>
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PartHealth>>(
        [
            PartHealth.Ok(DevicePart.Radar),
            PartHealth.Ok(DevicePart.HeatSensor),
            PartHealth.Ok(DevicePart.ThermalSensor)
        ]);

    /// <inheritdoc />
    public async Task<PresenceReading> ReadAsync(CancellationToken cancellationToken)
    {
        await HoldAsync(cancellationToken);
        throw new InvalidOperationException("A held sensor only ends when its token is cancelled.");
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Hotspot>> FindHotspotsAsync(CancellationToken cancellationToken)
    {
        await HoldAsync(cancellationToken);
        throw new InvalidOperationException("A held sensor only ends when its token is cancelled.");
    }

    /// <summary>Waits until the token is cancelled, saying so when it is.</summary>
    private async Task HoldAsync(CancellationToken cancellationToken)
    {
        _reading.TrySetResult();
        try
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _cancelled.TrySetResult();
            throw;
        }
    }
}
