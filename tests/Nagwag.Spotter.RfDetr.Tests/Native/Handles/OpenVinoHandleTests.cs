using Nagwag.Spotter.RfDetr.Native.Handles;
using Nagwag.Spotter.RfDetr.Tests.Running;

namespace Nagwag.Spotter.RfDetr.Tests.Native.Handles;

/// <summary>Each pointer is freed by its own free, and once.</summary>
public sealed class OpenVinoHandleTests
{
    /// <summary>Letting a handle go twice frees once, and a pointer that was never made is never freed.</summary>
    [Test]
    public void AHandle_IsFreedOnce()
    {
        using var calls = new FakeOpenVino();
        OpenVinoHandle[] handles =
        [
            new CoreHandle(1, calls), new ModelHandle(2, calls), new CompiledModelHandle(3, calls),
            new RequestHandle(4, calls), new TensorHandle(5, calls), new TensorHandle(0, calls)
        ];

        foreach (var handle in handles.Concat(handles))
            handle.Dispose();

        Assert.That(
            calls.Log,
            Is.EqualTo(new[] { "FreeCore", "FreeModel", "FreeCompiledModel", "FreeRequest", "FreeTensor" }));
    }
}
