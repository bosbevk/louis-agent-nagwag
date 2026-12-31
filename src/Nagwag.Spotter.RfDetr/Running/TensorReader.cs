using System.Runtime.InteropServices;
using Nagwag.Spotter.RfDetr.Native;
using Nagwag.Spotter.RfDetr.Native.Handles;

namespace Nagwag.Spotter.RfDetr.Running;

/// <summary>
/// Reads one output of a request into C#'s own memory, and only after its kind and size are found possible, so that no
/// number is read past the end of Intel's memory.
/// </summary>
internal static class TensorReader
{
    /// <summary>More numbers than any output of ours has: the larger one has 300 boxes of 91 classes.</summary>
    private const long MostNumbers = 1_000_000;

    /// <summary>
    /// The output of this name, read into <paramref name="into"/> when the output holds as many numbers, else into a
    /// new array. Its tensor is freed before this returns.
    /// </summary>
    /// <exception cref="InvalidDataException">It isn't numbers with a point, or has no possible size.</exception>
    /// <exception cref="OpenVinoException">A call failed.</exception>
    public static TensorValues Read(IOpenVinoCalls calls, RequestHandle request, string name, float[] into)
    {
        using var tensor = new TensorHandle(
            OpenVinoCheck.Make(calls, (out nint made) => calls.GetTensor(request.Pointer, name, out made)), calls);

        var element = OpenVinoElement.Dynamic;
        OpenVinoCheck.Call(calls, () => calls.GetElement(tensor.Pointer, out element));
        long[] shape = [];
        OpenVinoCheck.Call(calls, () => calls.GetShape(tensor.Pointer, out shape));
        if (element != OpenVinoElement.F32)
            throw new InvalidDataException();

        var count = CountOf(shape);
        var numbers = into.Length == count ? into : new float[count];
        var data = OpenVinoCheck.Make(calls, (out nint found) => calls.GetData(tensor.Pointer, out found));
        Marshal.Copy(data, numbers, 0, numbers.Length);
        return new TensorValues(shape, numbers);
    }

    /// <summary>How many numbers a tensor of this shape holds, which is refused when no output of ours could.</summary>
    private static int CountOf(long[] shape)
    {
        var count = 1L;
        foreach (var side in shape)
        {
            if (side < 1 || side > MostNumbers / count)
                throw new InvalidDataException();

            count *= side;
        }

        return (int)count;
    }
}
