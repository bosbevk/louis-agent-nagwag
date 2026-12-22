using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Speech;

namespace Nagwag.Rules.Tests.Projects.CaughtCases;

/// <summary>A caught case for the drivers' wall, never run: a speaker's driver written in no driver project.</summary>
internal sealed class StraySpeaker : ISpeaker
{
    /// <inheritdoc />
    public Task SpeakAsync(string text, int volumePercent, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        throw new NotSupportedException();
}
