using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;

namespace Nagwag.Rules.Tests.Projects.CaughtCases;

/// <summary>
/// A caught case for the lights' wall, never run: hardware for the lights' driver that isn't one of the pretend ones.
/// </summary>
internal sealed class StrayLightsHardware : ILightsHardware
{
    /// <inheritdoc />
    public LightsLimits Limits => throw new NotSupportedException();

    /// <inheritdoc />
    public Task SwitchAsync(LightsOutput output, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    /// <inheritdoc />
    public Task<LightsOutput> ReadOutputAsync(CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    /// <inheritdoc />
    public Task<LightsReading> ReadAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

    /// <inheritdoc />
    public void AssertInhibit() => throw new NotSupportedException();
}
