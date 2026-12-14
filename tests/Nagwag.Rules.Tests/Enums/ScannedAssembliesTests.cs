using Nagwag.Rules.Tests.Projects;

namespace Nagwag.Rules.Tests.Enums;

/// <summary>
/// The enum scan reads every src project that holds code, so a project left unreferenced can't pass by being
/// unread.
/// </summary>
public sealed class ScannedAssembliesTests
{
    /// <summary>The assemblies the scan reads are, by name, every src project holding a .cs file.</summary>
    [Test]
    public void TheScannedAssemblies_AreEverySourceProjectWithCode()
    {
        var withCode = FindSourceProjectsWithCode(RepositoryFiles.FindRoot());

        var scanned = EnumToStringScan.FindSourceAssemblies().Select(Path.GetFileNameWithoutExtension);

        Assert.That(scanned, Is.EquivalentTo(withCode),
            "add a ProjectReference to the missing src project in Nagwag.Rules.Tests.csproj");
    }

    /// <summary>The names of the projects in src/ with a C# file of their own, build output left out.</summary>
    private static List<string> FindSourceProjectsWithCode(string root) =>
        ProjectFile.ReadAll(Path.Combine(root, RepositoryFiles.SourceFolder))
            .Where(project => RepositoryFiles.EnumerateFiles(project.Folder, "*.cs").Any())
            .Select(project => Path.GetFileNameWithoutExtension(project.FullPath))
            .Order()
            .ToList();
}
