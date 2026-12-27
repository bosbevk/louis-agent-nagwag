using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Speech;

namespace Nagwag.Devices.Service.Tests.Gate.Codes;

/// <summary>
/// A speaker that is ok and plays on until it is told to stop. It then stops as it should or, when it breaks, fails
/// with an error of its own that names no part.
/// </summary>
internal sealed class StoppedSpeaker(bool breaks) : ISpeaker
{
    private readonly TaskCompletionSource _speaking = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _timesAsked;

    /// <summary>Done once it was asked to say something.</summary>
    public Task Speaking => _speaking.Task;

    /// <summary>How many times it was asked to say something.</summary>
    public int TimesAsked => Volatile.Read(ref _timesAsked);

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PartHealth>>([PartHealth.Ok(DevicePart.Speaker)]);

    /// <inheritdoc />
    public async Task SpeakAsync(string text, int volumePercent, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _timesAsked);
        _speaking.TrySetResult();
        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }
        catch (OperationCanceledException) when (breaks)
        {
            throw new InvalidOperationException();
        }
    }
}
