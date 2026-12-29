namespace Nagwag.Spotter.RfDetr.Native.Handles;

/// <summary>What runs a compiled model.</summary>
internal sealed class RequestHandle(nint pointer, IOpenVinoCalls calls) : OpenVinoHandle(pointer, calls.FreeRequest);
