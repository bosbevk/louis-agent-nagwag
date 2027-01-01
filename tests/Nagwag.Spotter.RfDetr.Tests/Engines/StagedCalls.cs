using Nagwag.Spotter.RfDetr.Onnx;
using Nagwag.Spotter.RfDetr.Running;

namespace Nagwag.Spotter.RfDetr.Tests.Engines;

/// <summary>Microsoft's runtime with nothing behind it, which notes what it was asked in order.</summary>
internal sealed class StagedCalls : ICardCalls
{
    /// <summary>What it was asked, in order.</summary>
    public List<string> Log { get; } = [];

    /// <summary>The model it opens.</summary>
    public StagedModel Model { get; } = new();

    /// <summary>What opening throws instead, or none.</summary>
    public Exception? Failure { get; init; }

    /// <inheritdoc />
    public void StopUsageData() => Log.Add("usage data off");

    /// <inheritdoc />
    public IRunningModel Open(byte[] bytes, int card)
    {
        Log.Add($"open on card {card}");
        return Failure is null ? Model : throw Failure;
    }
}
