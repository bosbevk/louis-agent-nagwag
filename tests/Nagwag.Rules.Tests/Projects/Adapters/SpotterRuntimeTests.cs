using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Nagwag.Rules.Tests.Layout;

namespace Nagwag.Rules.Tests.Projects.Adapters;

/// <summary>
/// Only the spotter's own project loads a native library, and only it, its tests and the command that fills its runtime
/// folder name its runtime. So what is loaded into one of our programs from outside is loaded in one place, where its
/// files are checked first.
/// </summary>
public sealed class SpotterRuntimeTests
{
    private const string Loader = "NativeLibrary";
    private const string Runtime = "openvino";

    /// <summary>The adapter and its tests, the command with its words and this wall itself.</summary>
    private static readonly string[] MayNameThem =
    [
        "src/Nagwag.Spotter.RfDetr/",
        "tests/Nagwag.Spotter.RfDetr.Tests/",
        "tests/Nagwag.Spotter.RfDetr.IntegrationTests/",
        "tests/Nagwag.Bench.Checks/Unpacking/",
        "tests/Nagwag.Bench.Checks/Messages/Unpacking/",
        "tests/Nagwag.Rules.Tests/Projects/Adapters/SpotterRuntimeTests.cs"
    ];

    /// <summary>Looks at names and texts in code, never at comments.</summary>
    [Test]
    public void OnlyTheSpotter_LoadsNativeLibraries_AndNamesItsRuntime()
    {
        var outside = CSharpFiles.All
            .Where(file => !MayNameThem.Any(place => file.Path.StartsWith(place, StringComparison.Ordinal)))
            .Where(file => file.Root.DescendantTokens().Any(token =>
                (token.IsKind(SyntaxKind.IdentifierToken) && token.ValueText == Loader) ||
                token.ValueText.Contains(Runtime, StringComparison.OrdinalIgnoreCase)))
            .Select(file => file.Path);

        Assert.That(outside, Is.Empty);
    }
}
