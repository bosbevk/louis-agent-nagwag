using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.Qualification;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Eye;

/// <summary>
/// Lights that work and light nothing, counting every order they get, so a test can see one more arrive.
/// </summary>
internal sealed class CountedLights : IInfraredLights, IQualifies
{
    private int _orders;

    /// <summary>How many times they were told to go on or off, whoever asked.</summary>
    public int Orders => Volatile.Read(ref _orders);

    /// <inheritdoc />
    public Task TurnOnAsync(CancellationToken cancellationToken) => CountAsync();

    /// <inheritdoc />
    public Task TurnOffAsync(CancellationToken cancellationToken) => CountAsync();

    /// <summary>Always dark.</summary>
    public Task<LightsOutput> ReadOutputAsync(CancellationToken cancellationToken) =>
        Task.FromResult(LightsOutput.Off);

    /// <summary>Not asked in these tests.</summary>
    public LightsSample ReadLatest() => throw new NotSupportedException();

    /// <summary>Always ok, so no order is refused for the lights' own sake.</summary>
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PartHealth>>([PartHealth.Ok(DevicePart.InfraredLights)]);

    /// <summary>Proves itself at once.</summary>
    public Task QualifyAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Nothing is lit, so there is nothing to hold dark.</summary>
    public void AssertInhibit()
    {
    }

    /// <summary>Stops at once, with no work of its own to end.</summary>
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Counts one order.</summary>
    private Task CountAsync()
    {
        Interlocked.Increment(ref _orders);
        return Task.CompletedTask;
    }
}
