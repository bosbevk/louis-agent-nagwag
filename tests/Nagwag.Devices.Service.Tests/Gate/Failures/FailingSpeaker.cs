using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Speech;

namespace Nagwag.Devices.Service.Tests.Gate.Failures;

/// <summary>A speaker that reports itself ok, then fails every utterance with the failure a test gives it.</summary>
internal sealed class FailingSpeaker(Exception failure) : ISpeaker
{
    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PartHealth>>([PartHealth.Ok(DevicePart.Speaker)]);

    /// <inheritdoc />
    public Task SpeakAsync(string text, int volumePercent, CancellationToken cancellationToken) =>
        Task.FromException(failure);
}
