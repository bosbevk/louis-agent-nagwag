using Nagwag.Spotter.RfDetr.Running;
using Nagwag.Spotter.RfDetr.Tests.Numbers;

namespace Nagwag.Spotter.RfDetr.Tests.Engines;

/// <summary>A model with nothing behind it, which finds what a test says, and fails or hangs when told.</summary>
internal sealed class StagedModel : IRunningModel
{
    private int _runs;

    /// <summary>What every run finds.</summary>
    public Outputs Outputs { get; set; } = new();

    /// <summary>What a test does while a run is on, by the run's number from 1, or nothing.</summary>
    public Action<int>? OnRun { get; set; }

    /// <summary>How many times it has run.</summary>
    public int Runs => Volatile.Read(ref _runs);

    /// <summary>Whether it was let go.</summary>
    public bool IsLetGo { get; private set; }

    /// <inheritdoc />
    public (TensorValues Dets, TensorValues Labels) Run(float[] input)
    {
        var run = Interlocked.Increment(ref _runs);
        OnRun?.Invoke(run);
        return (Outputs.DetsValues, Outputs.LabelsValues);
    }

    /// <inheritdoc />
    public void Dispose() => IsLetGo = true;
}
