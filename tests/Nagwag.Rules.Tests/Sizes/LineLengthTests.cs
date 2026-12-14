namespace Nagwag.Rules.Tests.Sizes;

/// <summary>
/// Keeps C# lines short enough to read: no line under src/ or tests/ is over 120 characters, unless it holds a web
/// address, which can't be wrapped.
/// </summary>
public sealed class LineLengthTests
{
    private const int Limit = 120;

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>No C# line in the repository is over 120 characters; a failure names each with its length.</summary>
    [Test]
    public void EveryCSharpLine_HoldsWithinTheLimit()
    {
        var over = FindLongLines(RepositoryFiles.FindRoot());

        Assert.That(over, Is.Empty);
    }

    /// <summary>The scan reads many files in both folders, so it can't pass by reading nothing.</summary>
    [Test]
    public void TheScan_ReadsManyFilesInSrcAndInTests()
    {
        string root = RepositoryFiles.FindRoot();

        var read = ReadableFiles(root).Select(file => RepositoryFiles.PathFromRoot(root, file)).ToList();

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

    /// <summary>A line of 121 characters is named with its length and its line number.</summary>
    [Test]
    public void ALineOfOneHundredTwentyOneCharacters_IsNamed()
    {
        Plant("src/A/Over.cs", "int a = 1;", new string('x', Limit + 1));

        Assert.That(FindLongLines(_base), Is.EqualTo(new[] { "src/A/Over.cs:2 (121 characters)" }));
    }

    /// <summary>A line of exactly 120 characters passes.</summary>
    [Test]
    public void ALineOfOneHundredTwentyCharacters_Passes()
    {
        Plant("tests/A.Tests/AtLimit.cs", new string('x', Limit));

        Assert.That(FindLongLines(_base), Is.Empty);
    }

    /// <summary>A long line that holds a web address passes, whichever scheme it uses.</summary>
    [Test]
    [TestCase("https://")]
    [TestCase("http://")]
    public void ALongLineHoldingAWebAddress_Passes(string scheme)
    {
        Plant("src/A/Link.cs", $"/// <seealso href=\"{scheme}example.test/{new string('x', Limit)}\"/>");

        Assert.That(FindLongLines(_base), Is.Empty);
    }

    /// <summary>Characters are counted, not bytes, so a line of 120 two-byte characters passes.</summary>
    [Test]
    public void ALineOfTwoByteCharacters_IsCountedByCharacters()
    {
        Plant("src/A/Accents.cs", new string('é', Limit));

        Assert.That(FindLongLines(_base), Is.Empty);
    }

    /// <summary>Each C# line over the limit without a web address, as its path, line number and length.</summary>
    private static List<string> FindLongLines(string root) =>
        ReadableFiles(root)
            .Select(file => RepositoryFiles.PathFromRoot(root, file))
            .OrderBy(file => file, StringComparer.Ordinal)
            .SelectMany(file => File.ReadAllLines(Path.Combine(root, file))
                .Select((line, index) => (File: file, Number: index + 1, Line: line))
                .Where(found => found.Line.Length > Limit && !HoldsWebAddress(found.Line))
                .Select(found => $"{found.File}:{found.Number} ({found.Line.Length} characters)"))
            .ToList();

    /// <summary>Whether the line holds a web address, which can't be wrapped.</summary>
    private static bool HoldsWebAddress(string line) =>
        line.Contains("http://", StringComparison.Ordinal) || line.Contains("https://", StringComparison.Ordinal);

    /// <summary>Every C# file under src/ and tests/.</summary>
    private static IEnumerable<string> ReadableFiles(string root) =>
        RepositoryFiles.EnumerateFiles(root, "*.cs")
            .Where(file => RepositoryFiles.PathFromRoot(root, file).Split('/')[0]
                is RepositoryFiles.SourceFolder or RepositoryFiles.TestsFolder);

    /// <summary>Writes a C# file with these lines into the planted tree.</summary>
    private void Plant(string path, params string[] lines)
    {
        string file = Path.Combine(_base, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllLines(file, lines);
    }
}
