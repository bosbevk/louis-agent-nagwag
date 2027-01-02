namespace Nagwag.Spotter.RfDetr.Native.Handles;

/// <summary>A model compiled for the processor.</summary>
internal sealed class CompiledModelHandle(nint pointer, IOpenVinoCalls calls)
    : OpenVinoHandle(pointer, calls.FreeCompiledModel);
