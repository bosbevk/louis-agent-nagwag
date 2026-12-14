namespace Nagwag.Rules.Tests.Sizes;

/// <summary>
/// Keeps folders small enough to find your way in: a folder under src/ or tests/ holds at most six source files,
/// .cs and .razor, and a page's code-behind counts with its page as one.
/// </summary>
public sealed class FolderSizeTests
{
    private const int Limit = 6;

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>No folder under src/ or tests/ is over the limit; a failure names each with its count.</summary>
    [Test]
    public void EveryFolder_HoldsAtMostSixSourceFiles()
    {
        var over = FindOverLimit(RepositoryFiles.FindRoot());

        Assert.That(over, Is.Empty);
    }

    /// <summary>The scan reads many folders in both roots, so it can't pass by reading nothing.</summary>
    [Test]
    public void TheScan_ReadsManyFoldersInSrcAndInTests()
    {
        string root = RepositoryFiles.FindRoot();

        var read = CountFolders(root).Select(counted => counted.Folder).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(read.Count(folder => InFolder(folder, RepositoryFiles.SourceFolder)), Is.GreaterThan(50));
            Assert.That(read.Count(folder => InFolder(folder, RepositoryFiles.TestsFolder)), Is.GreaterThan(50));
        });
    }

    /// <summary>A folder with seven C# files is named with its count, and one with six isn't.</summary>
    [Test]
    public void AFolderWithSevenFiles_IsNamedWithItsCount()
    {
        Plant("src/A/Seven", "1.cs", "2.cs", "3.cs", "4.cs", "5.cs", "6.cs", "7.cs");
        Plant("src/A/Six", "1.cs", "2.cs", "3.cs", "4.cs", "5.cs", "6.cs");

        var over = FindOverLimit(_base);

        Assert.That(over, Is.EqualTo(new[] { "src/A/Seven (7 source files, at most 6)" }));
    }

    /// <summary>A page and its code-behind count as one file, so six such pages are within the limit.</summary>
    [Test]
    public void APageAndItsCodeBehind_CountAsOne()
    {
        Plant("src/A/Pages", "1.razor", "1.razor.cs", "2.razor", "2.razor.cs", "3.razor", "3.razor.cs",
            "4.razor", "4.razor.cs", "5.razor", "5.razor.cs", "6.razor", "6.razor.cs");
        Plant("src/A/Other", "1.cs", "2.cs", "3.cs", "4.cs", "5.cs", "6.cs", "7.razor", "7.razor.cs");

        var over = FindOverLimit(_base);

        Assert.That(over, Is.EqualTo(new[] { "src/A/Other (7 source files, at most 6)" }));
    }

    /// <summary>A .razor file counts like a .cs file, and other files don't count at all.</summary>
    [Test]
    public void ARazorFile_Counts_AndOtherFilesDoNot()
    {
        Plant("src/A/Mixed", "1.cs", "2.cs", "3.cs", "4.razor", "5.razor", "6.razor", "7.razor", "notes.md", "a.json");
        Plant("src/A/Docs", "1.md", "2.md", "3.md", "4.md", "5.md", "6.md", "7.md", "8.json");

        var over = FindOverLimit(_base);

        Assert.That(over, Is.EqualTo(new[] { "src/A/Mixed (7 source files, at most 6)" }));
    }

    /// <summary>Each folder over the limit, as its path from the root, its count and the limit.</summary>
    private static List<string> FindOverLimit(string root) =>
        CountFolders(root)
            .Where(counted => counted.Count > Limit)
            .OrderBy(counted => counted.Folder, StringComparer.Ordinal)
            .Select(counted => $"{counted.Folder} ({counted.Count} source files, at most {Limit})")
            .ToList();

    /// <summary>Every folder under src/ or tests/ that holds source files, with how many it holds.</summary>
    private static IEnumerable<(string Folder, int Count)> CountFolders(string root) =>
        RepositoryFiles.EnumerateFiles(root, "*")
            .Select(file => RepositoryFiles.PathFromRoot(root, file))
            .Where(file => InFolder(file, RepositoryFiles.SourceFolder) ||
                           InFolder(file, RepositoryFiles.TestsFolder))
            .GroupBy(file => file[..file.LastIndexOf('/')])
            .Select(folder =>
                (folder.Key, CountSourceFiles(folder.Select(file => file[(file.LastIndexOf('/') + 1)..]))))
            .Where(counted => counted.Item2 > 0);

    /// <summary>Whether a path from the root lies below this top folder.</summary>
    private static bool InFolder(string path, string topFolder) =>
        path.StartsWith($"{topFolder}/", StringComparison.Ordinal);

    /// <summary>How many source files these names make: .cs and .razor, a code-behind counted with its page.</summary>
    private static int CountSourceFiles(IEnumerable<string> names)
    {
        var all = names.ToList();
        var pages = all.Where(name => name.EndsWith(".razor", StringComparison.Ordinal)).ToHashSet();
        return all.Count(name => pages.Contains(name) ||
                                 (name.EndsWith(".cs", StringComparison.Ordinal) && !pages.Contains(name[..^3])));
    }

    /// <summary>Writes empty files of these names into a folder of the planted tree.</summary>
    private void Plant(string folder, params string[] names)
    {
        string path = Path.Combine(_base, folder);
        Directory.CreateDirectory(path);
        foreach (string name in names) File.WriteAllText(Path.Combine(path, name), "");
        File.WriteAllText(Path.Combine(_base, "Nagwag.slnx"), "");
    }
}
