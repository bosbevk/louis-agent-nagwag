using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Nagwag.Rules.Tests.Layout;
using Nagwag.Rules.Tests.Projects.Adapters;

namespace Nagwag.Rules.Tests.Limits;

/// <summary>
/// Keeps a failed camera's trial in one pair of hands: only the trials' runner asks for one. A trial goes past the
/// refusal every other still meets, so a second caller could take a picture with a camera that is down.
/// </summary>
public sealed class CameraTrialCallerTests
{
    /// <summary>The call that takes a trial.</summary>
    private const string Trial = "TakeTrialAsync";

    /// <summary>The port that names it, the driver that takes it and the runner that asks for it.</summary>
    private static readonly string[] WhereItStands =
    [
        "src/Nagwag.Devices.Contract/Qualification/IProvesAgain.cs",
        "src/Nagwag.Devices.Drivers/Camera/CameraDriver.cs",
        "src/Nagwag.Devices.Service/Camera/Trials/CameraTrials.cs"
    ];

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>
    /// In src/ the trial's name stands in those three files and no other. It must be found in each of them, so the scan
    /// can't pass by reading nothing.
    /// </summary>
    [Test]
    public void OnlyTheTrialsRunner_CallsATrial() =>
        Assert.That(FilesNamingATrial(CSharpFiles.All), Is.EquivalentTo(WhereItStands));

    /// <summary>
    /// A file that calls a trial, or hands it on as a delegate, is named. One with the name only in a comment or a
    /// string, and a test's own call, aren't.
    /// </summary>
    [Test]
    public void ATrialAskedForElsewhere_IsNamed()
    {
        const string call = "{ void M(IProvesAgain camera) => camera.TakeTrialAsync(default); }";
        const string handOn = "{ object M(IProvesAgain camera) => Run(camera.TakeTrialAsync); }";
        Plant("src/Nagwag.A/Caller.cs", $"class Caller {call}");
        Plant("src/Nagwag.A/HandOn.cs", $"class HandOn {handOn}");
        Plant("src/Nagwag.A/Quiet.cs", "// TakeTrialAsync()\nclass Quiet { string s = \"TakeTrialAsync\"; }");
        Plant("tests/Nagwag.A.Tests/T.cs", $"class T {call}");

        Assert.That(FilesNamingATrial(CSharpFiles.In(_base)),
            Is.EqualTo(new[] { "src/Nagwag.A/Caller.cs", "src/Nagwag.A/HandOn.cs" }));
    }

    /// <summary>
    /// Each file in src/ whose code holds the trial's name, its declaration too. It reads names, not types, so nothing
    /// else in src/ may share it.
    /// </summary>
    private static List<string> FilesNamingATrial(IReadOnlyList<CSharpFiles.CSharpFile> files) =>
        files.Where(file => AdapterFolders.IsInsideAny(file.Path, [RepositoryFiles.SourceFolder]))
            .Where(file => file.Root.DescendantTokens()
                .Any(token => token.IsKind(SyntaxKind.IdentifierToken) && token.ValueText == Trial))
            .Select(file => file.Path)
            .ToList();

    /// <summary>Writes a file, and its folder, into this test's own planted tree.</summary>
    private void Plant(string relativePath, string content) =>
        HardwareLibrariesTests.Plant(_base, relativePath, content);
}
