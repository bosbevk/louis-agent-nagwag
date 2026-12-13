namespace Nagwag.Rules.Tests.Docs;

/// <summary>
/// Keeps what Claude Code loads as instructions short: every CLAUDE.md, every rules file and every skill holds at
/// most 200 lines, blank lines counted, since each line costs context in every session that loads it.
/// </summary>
public sealed class InstructionFileSizeTests
{
    private const int Limit = 200;

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase()
    {
        if (Directory.Exists(_base)) Directory.Delete(_base, recursive: true);
    }

    /// <summary>No instruction file in the repository is over the limit; a failure names each and its count.</summary>
    [Test]
    public void EveryInstructionFile_HoldsAtMost200Lines()
    {
        var over = FindOverLimit(RepositoryFiles.FindRoot());

        Assert.That(over, Is.Empty);
    }

    /// <summary>The check reads each kind of instruction file, so it can't pass by reading nothing.</summary>
    [Test]
    public void TheCheck_ReadsEveryKindOfInstructionFile()
    {
        string root = RepositoryFiles.FindRoot();

        var read = FindInstructionFiles(root).Select(file => Relative(root, file)).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(read, Does.Contain("docs/CLAUDE.md"));
            Assert.That(read, Has.Some.StartsWith(".claude/rules/"));
            Assert.That(read, Has.Some.EndsWith("/SKILL.md"));
        });
    }

    /// <summary>A rules file and a skill one line over are named with their counts; one at the limit isn't.</summary>
    [Test]
    public void AFileOneLineOver_IsNamedWithItsCount()
    {
        Plant("CLAUDE.md", Limit);
        Plant(Path.Combine(".claude", "rules", "long.md"), Limit + 1);
        Plant(Path.Combine(".claude", "skills", "long", "SKILL.md"), Limit + 1);

        var over = FindOverLimit(_base);

        Assert.That(over,
            Is.EqualTo(new[] { ".claude/rules/long.md (201 lines)", ".claude/skills/long/SKILL.md (201 lines)" }));
    }

    /// <summary>Each instruction file over the limit, as its path from the root and its count of lines.</summary>
    private static List<string> FindOverLimit(string root) =>
        FindInstructionFiles(root)
            .Select(file => (File: Relative(root, file), Lines: File.ReadAllLines(file).Length))
            .Where(counted => counted.Lines > Limit)
            .OrderBy(counted => counted.File, StringComparer.Ordinal)
            .Select(counted => $"{counted.File} ({counted.Lines} lines)")
            .ToList();

    /// <summary>The files Claude Code loads as instructions: every CLAUDE.md, the rules files and the skills.</summary>
    private static IEnumerable<string> FindInstructionFiles(string root)
    {
        var claudeFiles = RepositoryFiles.EnumerateFiles(root, "CLAUDE.md");
        var rulesFiles = RepositoryFiles.EnumerateFiles(root, "*.md")
            .Where(file => Relative(root, file).Split('/') is [".claude", "rules", _]);
        var skillFiles = RepositoryFiles.EnumerateFiles(root, "SKILL.md")
            .Where(file => Relative(root, file).Split('/') is [".claude", "skills", _, _]);
        return claudeFiles.Concat(rulesFiles).Concat(skillFiles);
    }

    /// <summary>The file's path from the root, with forward slashes on every platform.</summary>
    private static string Relative(string root, string file) =>
        Path.GetRelativePath(root, file).Replace('\\', '/');

    /// <summary>Writes a file of this many lines at this path inside the planted tree.</summary>
    private void Plant(string path, int lines)
    {
        string file = Path.Combine(_base, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllLines(file, Enumerable.Repeat("a line", lines));
    }
}
