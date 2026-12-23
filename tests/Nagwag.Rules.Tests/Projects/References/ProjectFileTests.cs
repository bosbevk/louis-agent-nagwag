namespace Nagwag.Rules.Tests.Projects.References;

/// <summary>
/// A project file's references and packages are read as MSBuild reads them, so no spelling of one slips past a rule
/// that asks what a project takes.
/// </summary>
public sealed class ProjectFileTests
{
    private string _base = "";

    /// <summary>A temporary folder for a planted project, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted project away.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>Both references are found: with either slash, in any case, and two in one list.</summary>
    [Test]
    [TestCase("<ProjectReference Include=\"..\\B\\B.csproj\" /><ProjectReference Include=\"../C/C.csproj\" />")]
    [TestCase("<projectreference Include=\"../B/B.csproj\" /><ProjectReference include=\"../C/C.csproj\" />")]
    [TestCase("<ProjectReference Include=\"../B/B.csproj; ../C/C.csproj;\" />")]
    public void AReference_IsReadHoweverItIsWritten(string references)
    {
        var read = ReadPlanted(references).ReferencedPaths()
            .Select(path => RepositoryFiles.PathFromRoot(_base, path)).ToList();

        Assert.That(read, Is.EqualTo(new[] { "B/B.csproj", "C/C.csproj" }));
    }

    /// <summary>A project that takes the test SDK is a test project, however it writes that.</summary>
    [Test]
    [TestCase("<PackageReference Include=\"Microsoft.NET.Test.Sdk\" />")]
    [TestCase("<packagereference include=\"microsoft.net.test.sdk\" />")]
    [TestCase("<PackageReference Include=\"NUnit; Microsoft.NET.Test.Sdk\" />")]
    public void TheTestSdk_IsReadHoweverItIsWritten(string packages) =>
        Assert.That(ReadPlanted(packages).IsTestProject(), Is.True);

    /// <summary>Plants the project A with these items, and reads it.</summary>
    private ProjectFile ReadPlanted(string items)
    {
        string path = Path.Combine(_base, "A", "A.csproj");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, $"<Project><ItemGroup>{items}</ItemGroup></Project>");

        return ProjectFile.Read(path);
    }
}
