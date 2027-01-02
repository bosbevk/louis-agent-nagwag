using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using Nagwag.Spotter.RfDetr.Running;

namespace Nagwag.Spotter.RfDetr.Onnx;

/// <summary>The model, loaded on the graphics card.</summary>
/// <param name="session">Microsoft's side of it, which this one owns.</param>
internal sealed class OnnxModel(InferenceSession session) : IRunningModel
{
    private static readonly long[] Shape = [1, 3, LoadedModel.Side, LoadedModel.Side];
    private static readonly string[] Inputs = ["input"];
    private static readonly string[] Outputs = ["dets", "labels"];

    private float[] _dets = [];
    private float[] _labels = [];

    /// <inheritdoc />
    /// <exception cref="InvalidDataException">An output isn't numbers with a point.</exception>
    /// <exception cref="OnnxRuntimeException">The card failed. Its words are never shown.</exception>
    public (TensorValues Dets, TensorValues Labels) Run(float[] input)
    {
        using var run = new RunOptions();
        // It refuses an input with fewer numbers than the shape has.
        using var given = OrtValue.CreateTensorValueFromMemory(input, Shape);
        using var got = session.Run(run, Inputs, [given], Outputs);
        var (dets, labels) = (Read(got[0], _dets), Read(got[1], _labels));
        (_dets, _labels) = (dets.Numbers, labels.Numbers);
        return (dets, labels);
    }

    /// <inheritdoc />
    public void Dispose() => session.Dispose();

    /// <summary>Copies an output out of Microsoft's memory, into this array when it has the right length.</summary>
    private static TensorValues Read(OrtValue output, float[] into)
    {
        var kind = output.GetTensorTypeAndShape();
        if (kind.ElementDataType != TensorElementType.Float)
            throw new InvalidDataException();

        var read = output.GetTensorDataAsSpan<float>();
        var numbers = into.Length == read.Length ? into : new float[read.Length];
        read.CopyTo(numbers);
        return new TensorValues(kind.Shape, numbers);
    }
}
