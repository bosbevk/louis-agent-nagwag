using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Nagwag.Spotter.RfDetr.Loading;
using Nagwag.Spotter.RfDetr.Native.Layouts;

namespace Nagwag.Spotter.RfDetr.Native;

/// <summary>
/// Intel's C interface: the nineteen calls we make and no other, as their headers of release 2026.5.1 declare them. It
/// holds imports only. A <c>size_t</c> is an <c>nuint</c>, and a text is UTF-8.
/// </summary>
internal static partial class OpenVinoCalls
{
    private const string Library = RuntimeLibraries.CallsLibrary;

    /// <summary>Makes the engine.</summary>
    [LibraryImport(Library, EntryPoint = "ov_core_create")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    public static partial OpenVinoStatus CreateCore(out nint core);

    /// <summary>Frees the engine.</summary>
    [LibraryImport(Library, EntryPoint = "ov_core_free")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    public static partial void FreeCore(nint core);

    /// <summary>Reads a model from bytes in memory, which it copies.</summary>
    [LibraryImport(Library, EntryPoint = "ov_core_read_model_from_memory_buffer")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    public static partial OpenVinoStatus ReadModel(
        nint core, byte[] bytes, nuint length, nint weights, out nint model);

    /// <summary>Frees a model.</summary>
    [LibraryImport(Library, EntryPoint = "ov_model_free")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    public static partial void FreeModel(nint model);

    /// <summary>Compiles a model for a device, with an array of settings.</summary>
    [LibraryImport(Library, EntryPoint = "ov_core_compile_model_props", StringMarshalling = StringMarshalling.Utf8)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    public static partial OpenVinoStatus CompileModel(
        nint core, nint model, string device, nuint count, [In] OpenVinoProperty[] settings, out nint compiled);

    /// <summary>Frees a compiled model.</summary>
    [LibraryImport(Library, EntryPoint = "ov_compiled_model_free")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    public static partial void FreeCompiledModel(nint compiled);

    /// <summary>Makes what runs a compiled model.</summary>
    [LibraryImport(Library, EntryPoint = "ov_compiled_model_create_infer_request")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    public static partial OpenVinoStatus CreateRequest(nint compiled, out nint request);

    /// <summary>Frees it.</summary>
    [LibraryImport(Library, EntryPoint = "ov_infer_request_free")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    public static partial void FreeRequest(nint request);

    /// <summary>Hands a request the tensor it reads under this name.</summary>
    [LibraryImport(Library, EntryPoint = "ov_infer_request_set_tensor", StringMarshalling = StringMarshalling.Utf8)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    public static partial OpenVinoStatus SetTensor(nint request, string name, nint tensor);

    /// <summary>Runs the model and waits.</summary>
    [LibraryImport(Library, EntryPoint = "ov_infer_request_infer")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    public static partial OpenVinoStatus Infer(nint request);

    /// <summary>Gets the tensor of this name.</summary>
    [LibraryImport(Library, EntryPoint = "ov_infer_request_get_tensor", StringMarshalling = StringMarshalling.Utf8)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    public static partial OpenVinoStatus GetTensor(nint request, string name, out nint tensor);

    /// <summary>Makes a tensor of a shape, which is handed by value.</summary>
    [LibraryImport(Library, EntryPoint = "ov_tensor_create")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    public static partial OpenVinoStatus CreateTensor(OpenVinoElement element, OpenVinoShape shape, out nint tensor);

    /// <summary>Where a tensor's numbers lie.</summary>
    [LibraryImport(Library, EntryPoint = "ov_tensor_data")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    public static partial OpenVinoStatus GetData(nint tensor, out nint data);

    /// <summary>What a tensor's numbers are.</summary>
    [LibraryImport(Library, EntryPoint = "ov_tensor_get_element_type")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    public static partial OpenVinoStatus GetElement(nint tensor, out OpenVinoElement element);

    /// <summary>A tensor's shape, whose lengths <see cref="FreeShape"/> frees.</summary>
    [LibraryImport(Library, EntryPoint = "ov_tensor_get_shape")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    public static partial OpenVinoStatus GetShape(nint tensor, out OpenVinoShape shape);

    /// <summary>Frees a tensor.</summary>
    [LibraryImport(Library, EntryPoint = "ov_tensor_free")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    public static partial void FreeTensor(nint tensor);

    /// <summary>Frees the lengths of a shape that Intel made, never of one that we made.</summary>
    [LibraryImport(Library, EntryPoint = "ov_shape_free")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    public static partial OpenVinoStatus FreeShape(ref OpenVinoShape shape);

    /// <summary>A copy of the last fault's text, or nothing when there is none.</summary>
    [LibraryImport(Library, EntryPoint = "ov_get_last_err_msg")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    public static partial nint GetLastError();

    /// <summary>Frees that copy, and is given nothing else.</summary>
    [LibraryImport(Library, EntryPoint = "ov_free")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    public static partial void Free(nint text);
}
