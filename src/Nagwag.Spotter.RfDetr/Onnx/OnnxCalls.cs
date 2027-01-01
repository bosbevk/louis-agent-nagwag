using Microsoft.ML.OnnxRuntime;
using Nagwag.Spotter.RfDetr.Running;

namespace Nagwag.Spotter.RfDetr.Onnx;

/// <summary>Microsoft's runtime itself. Its libraries are loaded and its imports answered before.</summary>
internal sealed class OnnxCalls : ICardCalls
{
    private readonly OrtEnv _environment;

    /// <summary>Starts the runtime, with its usage data off from the first moment it can be.</summary>
    public OnnxCalls()
    {
        // Else the package would look for its library itself, over the answer that is already set.
        OrtEnv.DisableDllImportResolver = true;
        _environment = OrtEnv.Instance();
        StopUsageData();
    }

    /// <inheritdoc />
    public void StopUsageData() => _environment.DisableTelemetryEvents();

    /// <inheritdoc />
    /// <exception cref="OnnxRuntimeException">
    /// There is no such card, or it can't run the whole model. Its words name paths, so they are never shown.
    /// </exception>
    public IRunningModel Open(byte[] bytes, int card)
    {
        // DirectML needs both: one run at a time, and no memory planned ahead.
        using var options = new SessionOptions
        {
            ExecutionMode = ExecutionMode.ORT_SEQUENTIAL,
            EnableMemoryPattern = false
        };
        options.AddFreeDimensionOverrideByName("batch_size", 1);
        // A step the card can't do is a refusal here, and never quietly done by the processor.
        options.AddSessionConfigEntry("session.disable_cpu_ep_fallback", "1");
        options.AppendExecutionProvider_DML(card);
        return new OnnxModel(new InferenceSession(bytes, options));
    }
}
