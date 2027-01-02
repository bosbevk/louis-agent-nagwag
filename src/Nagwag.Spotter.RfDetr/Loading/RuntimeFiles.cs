using System.Reflection;
using Microsoft.ML.OnnxRuntime;
using Nagwag.Spotter.RfDetr.Files;

namespace Nagwag.Spotter.RfDetr.Loading;

/// <summary>One runtime's files, and which code calls into which of them.</summary>
/// <param name="Pins">The files, in the order they are loaded.</param>
/// <param name="CallsLibrary">The name the imports give the library they call.</param>
/// <param name="Importer">The code whose imports are answered with it.</param>
internal sealed record RuntimeFiles(IReadOnlyList<PinnedFile> Pins, string CallsLibrary, Assembly Importer)
{
    /// <summary>The name our code's imports give the library that holds Intel's C interface.</summary>
    public const string IntelsCalls = "openvino_c";

    /// <summary>The name Microsoft's own C# code gives its library.</summary>
    private const string MicrosoftsCalls = "onnxruntime";

    /// <summary>What runs the model on the processor.</summary>
    public static RuntimeFiles Processor { get; } =
        new(PinnedFiles.Runtime, IntelsCalls, typeof(RuntimeFiles).Assembly);

    /// <summary>What runs it on the graphics card.</summary>
    public static RuntimeFiles Card { get; } = new(PinnedFiles.Card, MicrosoftsCalls, typeof(OrtEnv).Assembly);
}
