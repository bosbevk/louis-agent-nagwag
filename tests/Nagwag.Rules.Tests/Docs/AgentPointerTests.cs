namespace Nagwag.Rules.Tests.Docs;

/// <summary>
/// Keeps Codex's pointers true to the agents they point at: each .codex/agents file has a source agent, each agent
/// has a pointer, and the pointer carries its file's name and says the same description its source does.
/// </summary>
public sealed class AgentPointerTests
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
    public void TheCheck_ReadsThePointers() => Assert.That(PointerNames(RepositoryFiles.FindRoot()), Is.Not.Empty);

    /// <summary>Every pointer says the description its source agent says.</summary>
    [Test]
    public void EveryPointer_SaysItsSourcesDescription() =>
        Assert.That(FindStaleDescriptions(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>Every pointer has a source agent, and every agent has a pointer.</summary>
    [Test]
    public void EveryAgent_AndItsPointer_HaveEachOther() =>
        Assert.That(FindUnpairedFiles(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>Every pointer's name is its file's name, so Codex finds the agent it points at.</summary>
    [Test]
    public void EveryPointer_IsNamedForItsFile() =>
        Assert.That(FindMisnamedPointers(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>
    /// A pointer whose description differs is named, and matching ones are not, whichever way each side quotes it.
    /// </summary>
    [Test]
    public void AStaleDescription_IsNamed()
    {
        // A bare source, and a pointer that keeps only what comes before "Use ".
        Plant(".claude/agents/alpha.md", """
                                         ---
                                         name: alpha
                                         description: Does a thing. Use for a thing.
                                         ---
                                         """);
        Plant(".codex/agents/alpha.toml", """
                                          name = "alpha"
                                          description = "Does a thing."
                                          """);

        // The same text, quoted with escapes in the pointer's basic string, and none in the bare source.
        Plant(".claude/agents/delta.md", """
                                         ---
                                         name: delta
                                         description: Says "hi" in C:\temp.
                                         ---
                                         """);
        Plant(".codex/agents/delta.toml", """
                                          name = "delta"
                                          description = "Says \"hi\" in C:\\temp."
                                          """);

        // A quoted source with escapes, and a literal string in the pointer, which has none.
        Plant(".claude/agents/gamma.md", """
                                         ---
                                         name: gamma
                                         description: "Says \"hi\" in C:\\temp."
                                         ---
                                         """);
        Plant(".codex/agents/gamma.toml", """
                                          name = 'gamma'
                                          description = 'Says "hi" in C:\temp.'
                                          """);

        // A pointer that says something else, and one whose description isn't a TOML string at all.
        Plant(".claude/agents/beta.md", """
                                        ---
                                        name: beta
                                        description: Does a thing. Use for a thing.
                                        ---
                                        """);
        Plant(".codex/agents/beta.toml", """
                                         name = "beta"
                                         description = "Did a thing."
                                         """);
        Plant(".claude/agents/epsilon.md", """
                                           ---
                                           name: epsilon
                                           description: Does a thing.
                                           ---
                                           """);
        Plant(".codex/agents/epsilon.toml", """
                                            name = "epsilon"
                                            description = Does a thing.
                                            """);

        Assert.That(FindStaleDescriptions(_base),
            Is.EqualTo(new[] { "beta (pointer's description differs)", "epsilon (pointer's description differs)" }));
    }

    /// <summary>
    /// A pointer with no agent, and an agent with no pointer, are each named; a pair and other files are not.
    /// </summary>
    [Test]
    public void AnUnpairedFile_IsNamed()
    {
        Plant(".claude/agents/alpha.md", "---\nname: alpha\n---\n");
        Plant(".codex/agents/alpha.toml", "name = \"alpha\"\n");
        Plant(".claude/agents/beta.md", "---\nname: beta\n---\n");
        Plant(".codex/agents/gone.toml", "name = \"gone\"\n");
        Plant(".claude/agents/notes.txt", "not an agent\n");
        Plant(".codex/agents/notes.md", "not a pointer\n");

        Assert.That(FindUnpairedFiles(_base),
            Is.EqualTo(new[] { "beta (no pointer in .codex/agents)", "gone (no source in .claude/agents)" }));
    }

    /// <summary>
    /// A pointer whose name isn't its file's is named, and rightly named ones are not, however they are quoted.
    /// </summary>
    [Test]
    public void AMisnamedPointer_IsNamed()
    {
        Plant(".codex/agents/alpha.toml", "name = 'alpha'\n");
        Plant(".codex/agents/beta.toml", "name = \"beta\"\n");
        Plant(".codex/agents/gamma.toml", "name = \"other\"\n");
        Plant(".codex/agents/delta.toml", "name = delta\n");

        Assert.That(FindMisnamedPointers(_base),
            Is.EqualTo(new[] { "delta (pointer's name differs)", "gamma (pointer's name differs)" }));
    }

    /// <summary>The agents in .claude/agents, by name.</summary>
    private static List<string> SourceNames(string root) => FileNames(Path.Combine(root, ".claude", "agents"), ".md");

    /// <summary>Codex's pointers in .codex/agents, by name.</summary>
    private static List<string> PointerNames(string root) =>
        FileNames(Path.Combine(root, ".codex", "agents"), ".toml");

    /// <summary>The names of a folder's files with this extension, in order.</summary>
    private static List<string> FileNames(string folder, string extension)
    {
        var files = new DirectoryInfo(folder);
        return files.Exists
            ? files.EnumerateFiles()
                .Where(file => file.Extension == extension)
                .Select(file => Path.GetFileNameWithoutExtension(file.Name))
                .Order(StringComparer.Ordinal)
                .ToList()
            : [];
    }

    /// <summary>The pointers whose description is not their source's.</summary>
    private static List<string> FindStaleDescriptions(string root) =>
        PointerNames(root)
            .Intersect(SourceNames(root))
            .Where(name => !IsCopyOf(PointerValueOf(root, name, "description"), DescriptionOf(root, name)))
            .Select(name => $"{name} (pointer's description differs)")
            .ToList();

    /// <summary>The agents with no pointer and the pointers with no agent.</summary>
    private static List<string> FindUnpairedFiles(string root)
    {
        var sources = SourceNames(root);
        var pointers = PointerNames(root);
        return sources.Except(pointers).Select(name => $"{name} (no pointer in .codex/agents)")
            .Concat(pointers.Except(sources).Select(name => $"{name} (no source in .claude/agents)"))
            .ToList();
    }

    /// <summary>The pointers whose name isn't the name of their file.</summary>
    private static List<string> FindMisnamedPointers(string root) =>
        PointerNames(root)
            .Where(name => PointerValueOf(root, name, "name") != name)
            .Select(name => $"{name} (pointer's name differs)")
            .ToList();

    /// <summary>
    /// A pointer copies its source's description whole, or only what the agent does, up to the sentence that starts
    /// "Use ", when the trigger text after it is long.
    /// </summary>
    private static bool IsCopyOf(string pointer, string source)
    {
        int trigger = source.IndexOf(" Use ", StringComparison.Ordinal);

        return pointer == source || trigger >= 0 && pointer == source[..trigger];
    }

    /// <summary>An agent file's description with its quotes taken off, or empty when it has none.</summary>
    private static string DescriptionOf(string root, string name)
    {
        string path = Path.Combine(root, ".claude", "agents", $"{name}.md");
        string line = File.ReadLines(path).Skip(1).TakeWhile(text => text.Trim() != "---")
            .FirstOrDefault(text => text.StartsWith("description:", StringComparison.Ordinal)) ?? "";
        string value = line["description:".Length..].Trim();
        bool quoted = value.Length > 1 && value[0] == '"' && value[^1] == '"';

        return quoted ? value[1..^1].Replace("\\\"", "\"").Replace("\\\\", "\\") : value;
    }

    /// <summary>A pointer's string for this key, or empty when it has none or the value isn't a TOML string.</summary>
    private static string PointerValueOf(string root, string name, string key)
    {
        string path = Path.Combine(root, ".codex", "agents", $"{name}.toml");
        string value = File.ReadLines(path)
            .Select(line => line.Split('=', 2))
            .Where(parts => parts.Length == 2 && parts[0].Trim() == key)
            .Select(parts => parts[1].Trim())
            .FirstOrDefault() ?? "";

        // A literal string keeps every character as it is; a basic string escapes its quotes and backslashes.
        return value switch
        {
            { Length: > 1 } when value[0] == '\'' && value[^1] == '\'' => value[1..^1],
            { Length: > 1 } when value[0] == '"' && value[^1] == '"' =>
                value[1..^1].Replace("\\\"", "\"").Replace("\\\\", "\\"),
            _ => ""
        };
    }

    /// <summary>Writes a file at this path, from the planted repository's root.</summary>
    private void Plant(string path, string text)
    {
        string file = Path.Combine(_base, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }
}
