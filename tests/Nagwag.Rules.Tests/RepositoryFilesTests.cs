namespace Nagwag.Rules.Tests;

/// <summary>
/// The walk reads the repository's own files and nothing else: a checkout kept inside it, a link and build output
/// are left out, while the root is read even though it is a worktree itself.
/// </summary>
public sealed class RepositoryFilesTests
{
    private string _base = "";
    private string _root = "";

    /// <summary>A root that is a worktree, holding a worktree, a clone, build output and an ordinary folder.</summary>
    [SetUp]
    public void BuildTheTree()
    {
        _base = TemporaryFolder.Make();
        _root = Path.Combine(_base, "repository");

        // The root is a linked worktree: its .git is a file, and it holds the solution.
        Write(_root, ".git");
        Write(_root, "Nagwag.slnx");
        Write(_root, "root.md");

        // A worktree marks its top folder with a .git file, a clone with a .git folder.
        string worktree = Path.Combine(_root, ".claude", "worktrees", "agent");
        Write(worktree, ".git");
        Write(worktree, "worktree.md");
        Directory.CreateDirectory(Path.Combine(_root, "clone", ".git"));
        Write(Path.Combine(_root, "clone"), "clone.md");

        // What a build leaves, and a folder of our own two levels down.
        Write(Path.Combine(_root, "bin"), "bin.md");
        Write(Path.Combine(_root, "obj"), "obj.md");
        Write(Path.Combine(_root, "docs", "guides"), "ordinary.md");
    }

    /// <summary>Takes the whole temporary tree away again.</summary>
    [TearDown]
    public void DeleteTheTree() => TemporaryFolder.Remove(_base);

    /// <summary>Only the root's file and the ordinary folder's are read; the rest belong to someone else.</summary>
    [Test]
    public void TheWalk_ReadsOnlyTheRepositorysOwnFiles()
    {
        var read = RepositoryFiles.EnumerateFiles(_root, "*.md").Select(Relative).Order().ToList();

        Assert.That(read, Is.EqualTo(new[] { "docs/guides/ordinary.md", "root.md" }));
    }

    /// <summary>The pattern picks the files by name, in every folder the walk enters.</summary>
    [Test]
    public void TheWalk_ReadsOnlyTheFilesThePatternNames()
    {
        var read = RepositoryFiles.EnumerateFiles(_root, "ordinary.md").Select(Relative).ToList();

        Assert.That(read, Is.EqualTo(new[] { "docs/guides/ordinary.md" }));
    }

    /// <summary>A link may lead outside the repository or round in a loop, so the walk never follows one.</summary>
    [Test]
    public void TheWalk_LeavesOutALinkedFolder()
    {
        string outside = Path.Combine(_base, "outside");
        Write(outside, "outside.md");
        try
        {
            Directory.CreateSymbolicLink(Path.Combine(_root, "link"), outside);
        }
        catch (IOException error) when (OperatingSystem.IsWindows())
        {
            // Windows lets only an administrator, or a machine in developer mode, make a symbolic link.
            Assert.Ignore($"This machine may not make a symbolic link: {error.Message}");
        }

        var read = RepositoryFiles.EnumerateFiles(_root, "*.md").Select(Relative).Order().ToList();

        Assert.That(read, Is.EqualTo(new[] { "docs/guides/ordinary.md", "root.md" }));
    }

    /// <summary>The root is found from a folder deep inside it, by the solution file it holds.</summary>
    [Test]
    public void FindRoot_WalksUpToTheFolderThatHoldsTheSolution()
    {
        string deep = Path.Combine(_root, "docs", "guides");

        Assert.That(RepositoryFiles.FindRoot(deep), Is.EqualTo(_root));
    }

    /// <summary>A file deep in the tree is named from the root with forward slashes, on any platform.</summary>
    [Test]
    public void PathFromRoot_NamesAFileWithForwardSlashes()
    {
        string file = Path.Combine(_root, "docs", "guides", "ordinary.md");

        Assert.That(RepositoryFiles.PathFromRoot(_root, file), Is.EqualTo("docs/guides/ordinary.md"));
    }

    /// <summary>The file's path from the root, with forward slashes on every platform.</summary>
    private string Relative(string file) => RepositoryFiles.PathFromRoot(_root, file);

    /// <summary>Makes the folder if it is missing, and an empty file of this name in it.</summary>
    private static void Write(string folder, string name)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, name), "");
    }
}
