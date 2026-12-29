using System.Security.Cryptography;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Nagwag.Rules.Tests.Layout;

namespace Nagwag.Rules.Tests.Projects.Adapters;

/// <summary>
/// Only the spotter's own project loads a native library, and only it, its tests and the command that fills its runtime
/// folder name its runtime. So what is loaded into one of our programs from outside is loaded in one place, where its
/// files are checked first. And what is not ours keeps its licence beside it.
/// </summary>
public sealed class SpotterRuntimeTests
{
    private const string Loader = "NativeLibrary";
    private const string Runtime = "openvino";

    private const string Project = "src/Nagwag.Spotter.RfDetr/";

    /// <summary>
    /// Each licence text as its maker ships it, with its SHA-256: four from Intel's wheel of the runtime, one from
    /// RF-DETR's package.
    /// </summary>
    private static readonly (string Path, string Sha256)[] Licences =
    [
        ("OpenVINO/LICENSE", "c71d239df91726fc519c6eb72d318ec65820627232b2f796219e87dcf35d0ab4"),
        ("OpenVINO/onednn_third-party-programs.txt",
            "f1b16991dfe8488f3f5f07cccba575c31c91175a9f2c8d9e1569665f86e0b2f6"),
        ("OpenVINO/onetbb_third-party-programs.txt",
            "b10997cc50652ba6ab365e3bc43e13057681cd4a56533b46171529bd249749f3"),
        ("OpenVINO/runtime-third-party-programs.txt",
            "caf4040a8c3043c9fdc7638ccc61078b40ce623e69e3bcd2bc544ae70a368b2f"),
        ("RF-DETR/LICENSE", "8cabf52c61130fc97a7e5da5e3685ccf44841c0c53d6f881189369b136603cca")
    ];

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

    /// <summary>The texts are there letter for letter, and the project file publishes them.</summary>
    [Test]
    public void TheLicences_AreThereAndPublished()
    {
        var project = Path.Combine(RepositoryFiles.FindRoot(), Project);

        var wrong = Licences
            .Where(licence => Sha256Of(Path.Combine(project, "Licences", licence.Path)) != licence.Sha256)
            .Select(licence => licence.Path);

        Assert.Multiple(() =>
        {
            Assert.That(wrong, Is.Empty, "Each of these is missing or another text.");
            Assert.That(
                IsSentAlong(Path.Combine(project, "Nagwag.Spotter.RfDetr.csproj")), Is.True,
                "The project file doesn't send the licences along when a program is published.");
        });
    }

    /// <summary>Whether a project file puts its <c>Licences</c> folder beside a published program.</summary>
    private static bool IsSentAlong(string projectFile) =>
        XDocument.Load(projectFile).Descendants("None").Any(item =>
            (string?)item.Attribute("Update") == @"Licences\**\*" &&
            (string?)item.Attribute("CopyToPublishDirectory") == "PreserveNewest");

    /// <summary>The fingerprint of a file's bytes, or nothing when there is no file.</summary>
    private static string Sha256Of(string path) =>
        File.Exists(path) ? Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) : string.Empty;
}
