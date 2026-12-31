namespace Nagwag.Spotter.RfDetr.Native.Handles;

/// <summary>The engine.</summary>
internal sealed class CoreHandle(nint pointer, IOpenVinoCalls calls) : OpenVinoHandle(pointer, calls.FreeCore);
