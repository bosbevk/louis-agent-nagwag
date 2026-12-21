namespace Nagwag.Rules.Tests.Docs;

/// <summary>
/// Keeps Codex's pointers true to the skills they point at: each .agents/skills folder has a source skill, each
/// skill has a pointer, and the pointer says the same description its source does.
/// </summary>
public sealed class SkillPointerTests
{
    private string _base = "";

    /// <summary>Chooses the folder a test may plant its tree in.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>The check reads the repository's pointers, so no rule below can pass by reading nothing.</summary>
    [Test]
    public void TheCheck_ReadsThePointers() =>
        Assert.That(FolderNames(RepositoryFiles.FindRoot(), ".agents"), Is.Not.Empty);

    /// <summary>Every pointer says the description its source skill says.</summary>
    [Test]
    public void EveryPointer_SaysItsSourcesDescription() =>
        Assert.That(FindStaleDescriptions(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>Every pointer has a source skill, and every skill has a pointer.</summary>
    [Test]
    public void EverySkill_AndItsPointer_HaveEachOther() =>
        Assert.That(FindUnpairedFolders(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>A pointer whose description differs is named, and a matching one is not.</summary>
    [Test]
    public void AStaleDescription_IsNamed()
    {
        Plant(".claude/skills/alpha/SKILL.md", "---\nname: alpha\ndescription: Does a thing. Use for a thing.\n---\n");
        Plant(".agents/skills/alpha/SKILL.md", "---\nname: alpha\ndescription: \"Does a thing.\"\n---\n");
        Plant(".claude/skills/beta/SKILL.md", "---\nname: beta\ndescription: Does a thing. Use for a thing.\n---\n");
        Plant(".agents/skills/beta/SKILL.md", "---\nname: beta\ndescription: \"Did a thing.\"\n---\n");

        Assert.That(FindStaleDescriptions(_base), Is.EqualTo(new[] { "beta (pointer's description differs)" }));
    }

    /// <summary>A pointer with no skill, and a skill with no pointer, are each named.</summary>
    [Test]
    public void AnUnpairedFolder_IsNamed()
    {
        Plant(".claude/skills/alpha/SKILL.md", "---\nname: alpha\n---\n");
        Plant(".agents/skills/gone/SKILL.md", "---\nname: gone\n---\n");

        Assert.That(FindUnpairedFolders(_base),
            Is.EqualTo(new[] { "alpha (no pointer in .agents/skills)", "gone (no source in .claude/skills)" }));
    }

    /// <summary>The skill folders under a top folder's skills, by name.</summary>
    private static List<string> FolderNames(string root, string top)
    {
        var skills = new DirectoryInfo(Path.Combine(root, top, "skills"));
        return skills.Exists
            ? skills.EnumerateDirectories().Select(folder => folder.Name).Order(StringComparer.Ordinal).ToList()
            : [];
    }

    /// <summary>The pointers whose description is not their source's.</summary>
    private static List<string> FindStaleDescriptions(string root) =>
        FolderNames(root, ".agents")
            .Intersect(FolderNames(root, ".claude"))
            .Where(name => !IsCopyOf(DescriptionOf(root, ".agents", name), DescriptionOf(root, ".claude", name)))
            .Select(name => $"{name} (pointer's description differs)")
            .ToList();

    /// <summary>The skills with no pointer and the pointers with no skill.</summary>
    private static List<string> FindUnpairedFolders(string root)
    {
        var sources = FolderNames(root, ".claude");
        var pointers = FolderNames(root, ".agents");
        return sources.Except(pointers).Select(name => $"{name} (no pointer in .agents/skills)")
            .Concat(pointers.Except(sources).Select(name => $"{name} (no source in .claude/skills)"))
            .ToList();
    }

    /// <summary>
    /// A pointer copies its source's description whole, or only what the skill does, up to the sentence that starts
    /// "Use ", when the trigger text after it is long.
    /// </summary>
    private static bool IsCopyOf(string pointer, string source)
    {
        int trigger = source.IndexOf(" Use ", StringComparison.Ordinal);

        return pointer == source || trigger >= 0 && pointer == source[..trigger];
    }

    /// <summary>A skill file's description with its quotes taken off, or empty when it has none.</summary>
    private static string DescriptionOf(string root, string top, string name)
    {
        string path = Path.Combine(root, top, "skills", name, "SKILL.md");
        string line = File.ReadLines(path).Skip(1).TakeWhile(text => text.Trim() != "---")
            .FirstOrDefault(text => text.StartsWith("description:", StringComparison.Ordinal)) ?? "";
        string value = line["description:".Length..].Trim();
        bool quoted = value.Length > 1 && value[0] == '"' && value[^1] == '"';

        return quoted ? value[1..^1].Replace("\\\"", "\"").Replace("\\\\", "\\") : value;
    }

    /// <summary>Writes a file at this path, from the planted repository's root.</summary>
    private void Plant(string path, string text)
    {
        string file = Path.Combine(_base, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }
}
