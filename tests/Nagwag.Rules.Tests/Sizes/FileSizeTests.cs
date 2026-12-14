namespace Nagwag.Rules.Tests.Sizes;

/// <summary>
/// Keeps C# files small enough to read: a source file under src/ holds at most 200 lines of code and a test file
/// under tests/ at most 400, blank and comment lines not counted.
/// </summary>
public sealed class FileSizeTests
{
    private const int SourceLimit = 200;
    private const int TestLimit = 400;

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>No C# file in the repository is over its limit; a failure names each with its count.</summary>
    [Test]
    public void EveryCSharpFile_HoldsWithinItsLimit()
    {
        var over = FindOverLimit(RepositoryFiles.FindRoot());

        Assert.That(over, Is.Empty);
    }

    /// <summary>The scan reads many files in both folders, so it can't pass by reading nothing.</summary>
    [Test]
    public void TheScan_ReadsManyFilesInSrcAndInTests()
    {
        string root = RepositoryFiles.FindRoot();

        var read = FindSizedFiles(root).Select(sized => RepositoryFiles.PathFromRoot(root, sized.File)).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(
                read.Count(file => file.StartsWith($"{RepositoryFiles.SourceFolder}/", StringComparison.Ordinal)),
                Is.GreaterThan(100));
            Assert.That(
                read.Count(file => file.StartsWith($"{RepositoryFiles.TestsFolder}/", StringComparison.Ordinal)),
                Is.GreaterThan(100));
        });
    }

    /// <summary>A file one line over its limit is named with its count, and one at the limit isn't.</summary>
    [Test]
    public void AFileOneLineOver_IsNamedWithItsCount()
    {
        Plant(Path.Combine(RepositoryFiles.SourceFolder, "A", "AtLimit.cs"), SourceLimit);
        Plant(Path.Combine(RepositoryFiles.SourceFolder, "A", "Over.cs"), SourceLimit + 1);
        Plant(Path.Combine(RepositoryFiles.TestsFolder, "A.Tests", "AtLimit.cs"), TestLimit);
        Plant(Path.Combine(RepositoryFiles.TestsFolder, "A.Tests", "Over.cs"), TestLimit + 1);

        var over = FindOverLimit(_base);

        Assert.That(over,
            Is.EqualTo(new[]
            {
                "src/A/Over.cs (201 lines of code, at most 200)",
                "tests/A.Tests/Over.cs (401 lines of code, at most 400)"
            }));
    }

    /// <summary>Comment and blank lines never push a file over, and a file in src/ gets the source limit.</summary>
    [Test]
    public void ACommentOrBlankLine_IsNotCountedTowardTheLimit()
    {
        Plant(Path.Combine(RepositoryFiles.SourceFolder, "A", "Padded.cs"), SourceLimit,
            extra: ["", "// a note", "/// a summary"]);
        Plant(Path.Combine(RepositoryFiles.SourceFolder, "A", "Big.cs"), TestLimit);

        var over = FindOverLimit(_base);

        Assert.That(over, Is.EqualTo(new[] { "src/A/Big.cs (400 lines of code, at most 200)" }));
    }

    /// <summary>Each C# file over its limit, as its path from the root, its count and its limit.</summary>
    private static List<string> FindOverLimit(string root) =>
        FindSizedFiles(root)
            .Select(sized => (File: RepositoryFiles.PathFromRoot(root, sized.File), sized.Limit,
                Lines: CountLines(sized.File)))
            .Where(counted => counted.Lines > counted.Limit)
            .OrderBy(counted => counted.File, StringComparer.Ordinal)
            .Select(counted => $"{counted.File} ({counted.Lines} lines of code, at most {counted.Limit})")
            .ToList();

    /// <summary>The lines of code in the file at this path.</summary>
    private static int CountLines(string file) => CodeLineCount.Of(File.ReadAllText(file));

    /// <summary>Every C# file under src/ with the source limit and under tests/ with the test limit.</summary>
    private static IEnumerable<(string File, int Limit)> FindSizedFiles(string root) =>
        RepositoryFiles.EnumerateFiles(root, "*.cs")
            .Select(file => (File: file, Folder: RepositoryFiles.PathFromRoot(root, file).Split('/')[0]))
            .Where(found => found.Folder is RepositoryFiles.SourceFolder or RepositoryFiles.TestsFolder)
            .Select(found => (found.File, found.Folder == RepositoryFiles.SourceFolder ? SourceLimit : TestLimit));

    /// <summary>Writes a C# file of this many code lines and any extra lines into the planted tree.</summary>
    private void Plant(string path, int codeLines, string[]? extra = null)
    {
        string file = Path.Combine(_base, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllLines(file, Enumerable.Repeat("int a = 1;", codeLines).Concat(extra ?? []));
    }
}
