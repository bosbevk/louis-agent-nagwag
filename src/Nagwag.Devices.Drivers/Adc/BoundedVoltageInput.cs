namespace Nagwag.Devices.Drivers.Adc;

/// <summary>
/// A voltage input whose every read ends within its owner's deadline, by volts, by the input's own failure or as a
/// timeout. While a read it gave up on still hangs it starts no other, so reads never pile up on a chip that is stuck.
/// </summary>
/// <remarks>
/// Decorator, with a bounded Guarded Suspension. Several owners read one chip, each with a deadline of its own, so the
/// deadline is wrapped round the input and neither the chip nor the driver knows of it. A token can't end a read that
/// has reached the hardware, so such a read is left behind, and it keeps the turn until it really returns.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class BoundedVoltageInput : IVoltageInput
{
    private readonly IVoltageInput _input;
    private readonly TimeSpan _deadline;
    private readonly TimeProvider _time;
    private readonly SemaphoreSlim _turn = new(1, 1);

    /// <summary>This input with this deadline for every read, on this clock.</summary>
    public BoundedVoltageInput(IVoltageInput input, TimeSpan deadline, TimeProvider time)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(deadline, TimeSpan.Zero);

        _input = input;
        _deadline = deadline;
        _time = time;
    }

    /// <summary>
    /// Reads the wire's volts now, never a read begun for someone else. Past the deadline it throws a
    /// <see cref="TimeoutException"/>, and a caller that gives up gets its own cancellation.
    /// </summary>
    public async Task<double> ReadVoltsAsync(CancellationToken cancellationToken)
    {
        using var deadline = new CancellationTokenSource(_deadline, _time);
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadline.Token);

        try
        {
            // One deadline covers the wait for a read still running and the read itself.
            await _turn.WaitAsync(ending.Token);
            var read = ReadInTurnAsync(ending.Token);
            _ = SeeTheEndOfAsync(read);
            return await read.WaitAsync(ending.Token);
        }
        catch (OperationCanceledException)
            when (deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException();
        }
    }

    /// <summary>
    /// Reads the input and gives the turn back only once it has answered, long after its caller has left if need be.
    /// </summary>
    private async Task<double> ReadInTurnAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _input.ReadVoltsAsync(cancellationToken);
        }
        finally
        {
            _turn.Release();
        }
    }

    /// <summary>Waits for the read to end, so one that fails after its caller has left is still seen to fail.</summary>
    private static async Task SeeTheEndOfAsync(Task read) =>
        await read.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
}
