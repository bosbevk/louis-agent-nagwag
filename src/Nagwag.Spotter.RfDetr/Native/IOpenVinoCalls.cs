namespace Nagwag.Spotter.RfDetr.Native;

/// <summary>
/// What we ask of Intel's C interface, in C#'s own types, so that everything above it is tested with no runtime. A
/// pointer it hands out is freed by its own free, once.
/// </summary>
internal interface IOpenVinoCalls
{
    /// <summary>Makes the engine.</summary>
    OpenVinoStatus CreateCore(out nint core);

    /// <summary>Frees the engine, and with it the text of the last fault.</summary>
    void FreeCore(nint core);

    /// <summary>Reads a model from its bytes, with no weights beside them, as an ONNX file takes none.</summary>
    OpenVinoStatus ReadModel(nint core, byte[] bytes, out nint model);

    /// <summary>Frees a model.</summary>
    void FreeModel(nint model);

    /// <summary>Compiles a model for a device, with these settings.</summary>
    OpenVinoStatus CompileModel(
        nint core, nint model, string device, IReadOnlyList<(string Key, string Value)> settings, out nint compiled);

    /// <summary>Frees a compiled model.</summary>
    void FreeCompiledModel(nint compiled);

    /// <summary>Makes what runs a compiled model.</summary>
    OpenVinoStatus CreateRequest(nint compiled, out nint request);

    /// <summary>Frees it.</summary>
    void FreeRequest(nint request);

    /// <summary>Hands a request the tensor it reads under this name.</summary>
    OpenVinoStatus SetTensor(nint request, string name, nint tensor);

    /// <summary>Runs the model and waits for it.</summary>
    OpenVinoStatus Infer(nint request);

    /// <summary>Gets the tensor of this name, a new pointer each time.</summary>
    OpenVinoStatus GetTensor(nint request, string name, out nint tensor);

    /// <summary>Makes a tensor of this shape, with memory of its own.</summary>
    OpenVinoStatus CreateTensor(OpenVinoElement element, long[] shape, out nint tensor);

    /// <summary>Where a tensor's numbers lie, which is the tensor's own memory.</summary>
    OpenVinoStatus GetData(nint tensor, out nint data);

    /// <summary>What a tensor's numbers are.</summary>
    OpenVinoStatus GetElement(nint tensor, out OpenVinoElement element);

    /// <summary>A tensor's shape, copied out.</summary>
    OpenVinoStatus GetShape(nint tensor, out long[] shape);

    /// <summary>Frees a tensor.</summary>
    void FreeTensor(nint tensor);

    /// <summary>The text of the last fault, or none. The copy Intel makes of it is freed.</summary>
    string? TakeLastError();
}
