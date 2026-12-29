namespace Nagwag.Spotter.RfDetr.Native.Handles;

/// <summary>Numbers in a shape, in Intel's keeping.</summary>
internal sealed class TensorHandle(nint pointer, IOpenVinoCalls calls) : OpenVinoHandle(pointer, calls.FreeTensor);
