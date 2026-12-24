using Microsoft.CodeAnalysis.CSharp.Syntax;
using Nagwag.Rules.Tests.Layout;

namespace Nagwag.Rules.Tests.Categories;

/// <summary>
/// No test of an integration project is tried again after it failed, since a later pass would hide the first failure of
/// a real part. A test there may run several times, as long as it stops at the first round that isn't a pass.
/// </summary>
public sealed class BenchRepeatTests
{
    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>No repeat in the repository could hide a failure.</summary>
    [Test]
    public void NoRepeatInTheRepository_CouldHideAFailure()
    {
        var hiding = FindHiding(RepositoryFiles.FindRoot());

        Assert.That(hiding, Is.Empty);
    }

    /// <summary>
    /// A retry, by any spelling of its name, and a repeat told anything more than its count are named with their line.
    /// A repeat with its count alone isn't, nor is a retry in a unit project or in a comment.
    /// </summary>
    [Test]
    public void ARepeatThatCouldHideAFailure_IsNamed()
    {
        Plant("A.IntegrationTests/Short.cs", "[Retry(3)]");
        Plant("A.IntegrationTests/Long.cs", "[RetryAttribute(3)]");
        Plant("A.IntegrationTests/Full.cs", "[NUnit.Framework.Retry(3)]");
        Plant("A.IntegrationTests/Told.cs", "[Repeat(3, false)]");
        Plant("A.IntegrationTests/ToldByName.cs", "[Repeat(3, StopOnFailure = false)]");
        Plant("A.IntegrationTests/Counted.cs", "[Repeat(3)]");
        Plant("A.IntegrationTests/Noted.cs", "// [Retry(3)]");
        Plant("A.Tests/Unit.cs", "[Retry(3)]");

        var hiding = FindHiding(_base);

        Assert.That(hiding,
            Is.EqualTo(new[]
            {
                "tests/A.IntegrationTests/Full.cs:3: [NUnit.Framework.Retry(3)] could hide a failure",
                "tests/A.IntegrationTests/Long.cs:3: [RetryAttribute(3)] could hide a failure",
                "tests/A.IntegrationTests/Short.cs:3: [Retry(3)] could hide a failure",
                "tests/A.IntegrationTests/Told.cs:3: [Repeat(3, false)] could hide a failure",
                "tests/A.IntegrationTests/ToldByName.cs:3: [Repeat(3, StopOnFailure = false)] could hide a failure"
            }));
    }

    /// <summary>Each attribute in an integration project that could hide a failure, with its file and line.</summary>
    private static List<string> FindHiding(string root) =>
        CSharpFiles.In(root).Where(file => file.IsInIntegrationProject)
            .SelectMany(file => file.Root.DescendantNodes().OfType<AttributeSyntax>().Where(CouldHideAFailure)
                .Select(found => $"{LineOf(file, found)}: [{found}] could hide a failure"))
            .ToList();

    /// <summary>
    /// Whether NUnit may pass a test with this attribute though a round of it failed. Whatever a repeat is told beside
    /// its count can only be whether it stops at a failure, so any such word is refused.
    /// </summary>
    private static bool CouldHideAFailure(AttributeSyntax attribute) => AttributeSections.NameOf(attribute) switch
    {
        "Retry" => true,
        "Repeat" => attribute.ArgumentList?.Arguments.Count > 1,
        _ => false
    };

    /// <summary>Where an attribute stands, as its file and line.</summary>
    private static string LineOf(CSharpFiles.CSharpFile file, AttributeSyntax attribute) =>
        $"{file.Path}:{CSharpFiles.CSharpFile.FindLine(attribute.GetLocation())}";

    /// <summary>Writes a file under tests/ of the planted tree, whose one test has this line above it.</summary>
    private void Plant(string path, string above)
    {
        string file = Path.Combine(_base, RepositoryFiles.TestsFolder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, $"class Planted\n{{\n    {above}\n    [Test]\n    void Runs() {{ }}\n}}\n");
    }
}
