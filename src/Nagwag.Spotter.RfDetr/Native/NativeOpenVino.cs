using System.Runtime.InteropServices;
using Nagwag.Spotter.RfDetr.Loading;
using Nagwag.Spotter.RfDetr.Native.Layouts;

namespace Nagwag.Spotter.RfDetr.Native;

/// <summary>
/// The calls made on Intel's library itself. Here C#'s texts and arrays become what the calls take, and what they hand
/// out is copied into C#'s own and freed. It is made only with the libraries loaded, since a call before that would
/// have the system search for one by its name.
/// </summary>
internal sealed class NativeOpenVino(RuntimeLibraries loaded) : IOpenVinoCalls
{
    /// <summary>More sides than any tensor of ours has; a shape that claims more isn't read.</summary>
    private const int MostSides = 8;

    /// <summary>The libraries the calls go to, kept as long as the calls are.</summary>
    public RuntimeLibraries Libraries { get; } = loaded;

    /// <inheritdoc />
    public OpenVinoStatus CreateCore(out nint core) => OpenVinoCalls.CreateCore(out core);

    /// <inheritdoc />
    public void FreeCore(nint core) => OpenVinoCalls.FreeCore(core);

    /// <inheritdoc />
    public OpenVinoStatus ReadModel(nint core, byte[] bytes, out nint model) =>
        OpenVinoCalls.ReadModel(core, bytes, (nuint)bytes.Length, nint.Zero, out model);

    /// <inheritdoc />
    public void FreeModel(nint model) => OpenVinoCalls.FreeModel(model);

    /// <inheritdoc />
    public OpenVinoStatus CompileModel(
        nint core, nint model, string device, IReadOnlyList<(string Key, string Value)> settings, out nint compiled)
    {
        var properties = settings.Select(setting => new OpenVinoProperty
        {
            Key = Marshal.StringToCoTaskMemUTF8(setting.Key),
            Value = Marshal.StringToCoTaskMemUTF8(setting.Value)
        }).ToArray();
        try
        {
            return OpenVinoCalls.CompileModel(
                core, model, device, (nuint)properties.Length, properties, out compiled);
        }
        finally
        {
            foreach (var property in properties)
            {
                Marshal.FreeCoTaskMem(property.Key);
                Marshal.FreeCoTaskMem(property.Value);
            }
        }
    }

    /// <inheritdoc />
    public void FreeCompiledModel(nint compiled) => OpenVinoCalls.FreeCompiledModel(compiled);

    /// <inheritdoc />
    public OpenVinoStatus CreateRequest(nint compiled, out nint request) =>
        OpenVinoCalls.CreateRequest(compiled, out request);

    /// <inheritdoc />
    public void FreeRequest(nint request) => OpenVinoCalls.FreeRequest(request);

    /// <inheritdoc />
    public OpenVinoStatus SetTensor(nint request, string name, nint tensor) =>
        OpenVinoCalls.SetTensor(request, name, tensor);

    /// <inheritdoc />
    public OpenVinoStatus Infer(nint request) => OpenVinoCalls.Infer(request);

    /// <inheritdoc />
    public OpenVinoStatus GetTensor(nint request, string name, out nint tensor) =>
        OpenVinoCalls.GetTensor(request, name, out tensor);

    /// <inheritdoc />
    public OpenVinoStatus CreateTensor(OpenVinoElement element, long[] shape, out nint tensor)
    {
        // Intel copies the lengths into a shape of its own, so ours need only stay put for the call.
        var sides = GCHandle.Alloc(shape, GCHandleType.Pinned);
        try
        {
            var given = new OpenVinoShape { Rank = shape.Length, Sides = sides.AddrOfPinnedObject() };
            return OpenVinoCalls.CreateTensor(element, given, out tensor);
        }
        finally
        {
            sides.Free();
        }
    }

    /// <inheritdoc />
    public OpenVinoStatus GetData(nint tensor, out nint data) => OpenVinoCalls.GetData(tensor, out data);

    /// <inheritdoc />
    public OpenVinoStatus GetElement(nint tensor, out OpenVinoElement element) =>
        OpenVinoCalls.GetElement(tensor, out element);

    /// <inheritdoc />
    public OpenVinoStatus GetShape(nint tensor, out long[] shape)
    {
        shape = [];
        var status = OpenVinoCalls.GetShape(tensor, out var found);
        if (status != OpenVinoStatus.Ok)
            return status;

        var isReadable = found.Rank is >= 0 and <= MostSides;
        if (isReadable)
        {
            shape = new long[found.Rank];
            Marshal.Copy(found.Sides, shape, 0, shape.Length);
        }

        var freed = OpenVinoCalls.FreeShape(ref found);
        return isReadable ? freed : OpenVinoStatus.OutOfBounds;
    }

    /// <inheritdoc />
    public void FreeTensor(nint tensor) => OpenVinoCalls.FreeTensor(tensor);

    /// <inheritdoc />
    public string? TakeLastError()
    {
        var text = OpenVinoCalls.GetLastError();
        if (text == nint.Zero)
            return null;

        try
        {
            return Marshal.PtrToStringUTF8(text);
        }
        finally
        {
            OpenVinoCalls.Free(text);
        }
    }
}
