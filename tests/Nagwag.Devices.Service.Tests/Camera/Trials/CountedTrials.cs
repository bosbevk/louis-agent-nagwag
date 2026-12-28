using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Qualification;

namespace Nagwag.Devices.Service.Tests.Camera.Trials;

/// <summary>
/// A camera's trials with whoever asks for them counted: each look at whether one is due, and each trial that ended.
/// </summary>
internal sealed class CountedTrials(IProvesAgain camera) : IProvesAgain
{
    private int _ended;
    private int _looks;

    /// <summary>How often it was asked whether a trial is due.</summary>
    public int Looks => Volatile.Read(ref _looks);

    /// <summary>How many trials ended, well or not.</summary>
    public int Ended => Volatile.Read(ref _ended);

    /// <summary>The camera's own answer, with the look counted once it is known.</summary>
    public bool IsTrialDue
    {
        get
        {
            var due = camera.IsTrialDue;
            Interlocked.Increment(ref _looks);
            return due;
        }
    }

    /// <summary>The camera's own trial, counted once it has ended, however it did.</summary>
    public async Task<bool> TakeTrialAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await camera.TakeTrialAsync(cancellationToken);
        }
        finally
        {
            Interlocked.Increment(ref _ended);
        }
    }

    /// <summary>Tells the camera itself.</summary>
    public void KeepTimeout(IReadOnlyList<DevicePart> parts) => camera.KeepTimeout(parts);
}
