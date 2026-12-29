namespace Nagwag.Spotter.RfDetr.Native.Handles;

/// <summary>A model that was read.</summary>
internal sealed class ModelHandle(nint pointer, IOpenVinoCalls calls) : OpenVinoHandle(pointer, calls.FreeModel);
