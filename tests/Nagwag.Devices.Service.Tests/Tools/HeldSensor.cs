using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Thermal;

namespace Nagwag.Devices.Service.Tests.Tools;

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
