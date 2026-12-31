using System.Reflection;
using System.Runtime.InteropServices;
using Nagwag.Spotter.RfDetr.Native;

namespace Nagwag.Spotter.RfDetr.Tests.Native;

/// <summary>The project asks Intel's library for nineteen things and no other, written out here.</summary>
public sealed class OpenVinoCallsTests
{
    /// <summary>
    /// Every import anywhere in the project is one of these, from the one library. So nothing adds an extension, which
    /// is the one door by which another library, one that reports to its maker too, could be loaded.
    /// </summary>
    [Test]
    public void TheCalls_AreExactlyThisList()
    {
        var imports = typeof(OpenVinoCalls).Assembly.GetTypes()
            .SelectMany(type => type.GetMethods(
                BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic |
                BindingFlags.DeclaredOnly))
            .Where(method => method.Attributes.HasFlag(MethodAttributes.PinvokeImpl))
            .Select(method => method.GetCustomAttribute<DllImportAttribute>()!)
            .Select(import => import.Value + " " + import.EntryPoint)
            .Order(StringComparer.Ordinal);

        var expected = new[]
        {
            "ov_compiled_model_create_infer_request", "ov_compiled_model_free", "ov_core_compile_model_props",
            "ov_core_create", "ov_core_free", "ov_core_read_model_from_memory_buffer", "ov_free",
            "ov_get_last_err_msg", "ov_infer_request_free", "ov_infer_request_get_tensor", "ov_infer_request_infer",
            "ov_infer_request_set_tensor", "ov_model_free", "ov_shape_free", "ov_tensor_create", "ov_tensor_data",
            "ov_tensor_free", "ov_tensor_get_element_type", "ov_tensor_get_shape"
        };

        Assert.That(imports, Is.EqualTo(expected.Select(name => "openvino_c " + name)));
    }
}
