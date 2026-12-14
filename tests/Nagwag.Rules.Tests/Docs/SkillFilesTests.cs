using System.Xml.Linq;

namespace Nagwag.Rules.Tests.Docs;

/// <summary>
/// Keeps every skill whole: its folder holds a SKILL.md and a tests.md, its front matter names it and says when it
/// applies, it ends in an example and its references, both tables of skills list it, and the solution lists every
/// file of its folder. Each rule is proved on a planted tree that breaks only it.
/// </summary>
public sealed class SkillFilesTests
{
    private const string SkillFile = "SKILL.md";
    private const string TestsFile = "tests.md";
    private const string ExampleHeading = "## An example";
    private const string ReferencesHeading = "## References";

    private string _base = "";

    /// <summary>Chooses the folder a test may plant its tree in.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>The check reads the repository's skills, so no rule below can pass by reading nothing.</summary>
    [Test]
    public void TheCheck_ReadsTheSkills() =>
        Assert.That(FindSkills(RepositoryFiles.FindRoot()), Is.Not.Empty);

    /// <summary>Every skill folder in the repository holds its SKILL.md.</summary>
    [Test]
    public void EverySkillFolder_HoldsItsSkillFile() =>
        Assert.That(FindFoldersWithoutSkillFile(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>Every skill's front matter names it as its folder is named.</summary>
    [Test]
    public void EverySkill_IsNamedAsItsFolder() =>
        Assert.That(FindNamesThatDiffer(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>Every skill's front matter has a description.</summary>
    [Test]
    public void EverySkill_HasADescription() =>
        Assert.That(FindEmptyDescriptions(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>Every skill has an example and its references.</summary>
    [Test]
    public void EverySkill_HasAnExampleAndItsReferences() =>
        Assert.That(FindMissingSections(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>Every skill folder holds a tests.md.</summary>
    [Test]
    public void EverySkillFolder_HoldsATestsFile() =>
        Assert.That(FindFoldersWithoutTestsFile(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>The skills docs/CLAUDE.md lists are the skills there are.</summary>
    [Test]
    public void TheSkillsInClaudeMd_AreTheSkillsThereAre() =>
        Assert.That(FindClaudeMdRowProblems(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>The skills .claude/README.md lists are the skills there are.</summary>
    [Test]
    public void TheSkillsInTheReadme_AreTheSkillsThereAre() =>
        Assert.That(FindReadmeRowProblems(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>Every file of every skill folder is listed in Nagwag.slnx.</summary>
    [Test]
    public void EverySkillFile_IsListedInTheSolution() =>
        Assert.That(FindFilesOutsideTheSolution(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>A whole skill, with its rows and its solution entries, breaks no rule.</summary>
    [Test]
    public void AWholeSkill_BreaksNoRule()
    {
        PlantTree("alpha");

        Assert.That(FindEveryProblem(_base), Is.Empty);
    }

    /// <summary>A skill folder with no SKILL.md is named.</summary>
    [Test]
    public void AFolderWithoutASkillFile_IsNamed()
    {
        PlantTree("alpha");
        Directory.CreateDirectory(Path.Combine(_base, ".claude", "skills", "beta"));

        Assert.That(FindFoldersWithoutSkillFile(_base), Is.EqualTo(new[] { "beta" }));
    }

    /// <summary>A skill whose front matter name is not its folder's is named, with the name it gives.</summary>
    [Test]
    public void ANameThatIsNotTheFolders_IsNamed()
    {
        PlantTree("alpha");
        Plant(".claude/skills/alpha/SKILL.md", SkillText("other", "Does a thing."));

        Assert.That(FindNamesThatDiffer(_base), Is.EqualTo(new[] { "alpha (name is 'other')" }));
    }

    /// <summary>A skill whose front matter repeats a key is named with that key, not left to throw.</summary>
    [Test]
    public void ARepeatedFrontMatterKey_IsNamedWithTheSkillAndTheKey()
    {
        PlantTree("alpha");
        Plant(".claude/skills/alpha/SKILL.md", "---\nname: alpha\nname: alpha\ndescription: Does a thing.\n---\n");

        Assert.Multiple(() =>
        {
            Assert.That(FindRepeatedFrontMatterKeys(_base), Is.EqualTo(new[] { "alpha (repeats 'name')" }));
            Assert.That(FindNamesThatDiffer(_base), Is.Empty);
        });
    }

    /// <summary>Every skill's front matter says each key once.</summary>
    [Test]
    public void EverySkill_SaysEachFrontMatterKeyOnce() =>
        Assert.That(FindRepeatedFrontMatterKeys(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>A skill with an empty description is named.</summary>
    [Test]
    public void AnEmptyDescription_IsNamed()
    {
        PlantTree("alpha");
        Plant(".claude/skills/alpha/SKILL.md", SkillText("alpha", ""));

        Assert.That(FindEmptyDescriptions(_base), Is.EqualTo(new[] { "alpha" }));
    }

    /// <summary>A skill with no example and one with no references are each named with what they miss.</summary>
    [Test]
    public void AMissingSection_IsNamedWithItsHeading()
    {
        PlantTree("alpha", "beta");
        Plant(".claude/skills/alpha/SKILL.md", SkillText("alpha", "Does a thing.", withExample: false));
        Plant(".claude/skills/beta/SKILL.md", SkillText("beta", "Does a thing.", withReferences: false));

        Assert.That(FindMissingSections(_base),
            Is.EqualTo(new[] { "alpha (no '## An example')", "beta (no '## References')" }));
    }

    /// <summary>A skill folder with no tests.md is named.</summary>
    [Test]
    public void AFolderWithoutATestsFile_IsNamed()
    {
        PlantTree("alpha");
        File.Delete(Path.Combine(_base, ".claude", "skills", "alpha", TestsFile));

        Assert.That(FindFoldersWithoutTestsFile(_base), Is.EqualTo(new[] { "alpha" }));
    }

    /// <summary>docs/CLAUDE.md is held both ways: a skill with no row, and a row with no skill.</summary>
    [Test]
    public void ClaudeMd_IsHeldBothWays()
    {
        PlantTree("alpha");
        Plant(".claude/skills/beta/SKILL.md", SkillText("beta", "Does a thing."));
        Plant("docs/CLAUDE.md", ClaudeMdText("alpha", "gone"));

        Assert.That(FindClaudeMdRowProblems(_base),
            Is.EqualTo(new[]
            {
                "docs/CLAUDE.md: no row for 'beta'", "docs/CLAUDE.md: row for 'gone', which is not a skill"
            }));
    }

    /// <summary>.claude/README.md is held both ways: a skill with no row, and a row with no skill.</summary>
    [Test]
    public void TheReadme_IsHeldBothWays()
    {
        PlantTree("alpha");
        Plant(".claude/skills/beta/SKILL.md", SkillText("beta", "Does a thing."));
        Plant(".claude/README.md", ReadmeText("alpha", "gone"));

        Assert.That(FindReadmeRowProblems(_base),
            Is.EqualTo(new[]
            {
                ".claude/README.md: no row for 'beta'", ".claude/README.md: row for 'gone', which is not a skill"
            }));
    }

    /// <summary>A file in a skill folder that the solution doesn't list is named with its path.</summary>
    [Test]
    public void AFileTheSolutionDoesNotList_IsNamed()
    {
        PlantTree("alpha");
        Plant(".claude/skills/alpha/notes.md", "notes");

        Assert.That(FindFilesOutsideTheSolution(_base),
            Is.EqualTo(new[] { ".claude/skills/alpha/notes.md (not in Nagwag.slnx)" }));
    }

    /// <summary>The folders under .claude/skills, by name.</summary>
    private static List<string> FindSkills(string root)
    {
        var skills = new DirectoryInfo(Path.Combine(root, ".claude", "skills"));
        return skills.Exists
            ? skills.EnumerateDirectories().Select(folder => folder.Name).Order(StringComparer.Ordinal).ToList()
            : [];
    }

    /// <summary>The skills whose folder holds a SKILL.md.</summary>
    private static List<string> FindSkillsWithFile(string root) =>
        FindSkills(root).Where(name => File.Exists(SkillPath(root, name, SkillFile))).ToList();

    /// <summary>The path of a file inside a skill's folder.</summary>
    private static string SkillPath(string root, string name, string file) =>
        Path.Combine(root, ".claude", "skills", name, file);

    /// <summary>Every problem every rule finds, for the tree that should break none.</summary>
    private static List<string> FindEveryProblem(string root) =>
    [
        .. FindFoldersWithoutSkillFile(root),
        .. FindNamesThatDiffer(root),
        .. FindRepeatedFrontMatterKeys(root),
        .. FindEmptyDescriptions(root),
        .. FindMissingSections(root),
        .. FindFoldersWithoutTestsFile(root),
        .. FindClaudeMdRowProblems(root),
        .. FindReadmeRowProblems(root),
        .. FindFilesOutsideTheSolution(root)
    ];

    /// <summary>The skill folders that hold no SKILL.md.</summary>
    private static List<string> FindFoldersWithoutSkillFile(string root) =>
        FindSkills(root).Where(name => !File.Exists(SkillPath(root, name, SkillFile))).ToList();

    /// <summary>The skills whose front matter name is not their folder's, each with the name it gives.</summary>
    private static List<string> FindNamesThatDiffer(string root) =>
        FindSkillsWithFile(root)
            .Select(name => (Name: name,
                Said: ReadFrontMatter(SkillPath(root, name, SkillFile)).GetValueOrDefault("name", "")))
            .Where(skill => skill.Said != skill.Name)
            .Select(skill => $"{skill.Name} (name is '{skill.Said}')")
            .ToList();

    /// <summary>The skills whose front matter repeats a key, each with the key it repeats.</summary>
    private static List<string> FindRepeatedFrontMatterKeys(string root) =>
        FindSkillsWithFile(root)
            .SelectMany(name => ReadFrontMatterPairs(SkillPath(root, name, SkillFile))
                .GroupBy(pair => pair.Key).Where(key => key.Count() > 1)
                .Select(key => $"{name} (repeats '{key.Key}')"))
            .ToList();

    /// <summary>The skills whose front matter has no description, or an empty one.</summary>
    private static List<string> FindEmptyDescriptions(string root) =>
        FindSkillsWithFile(root)
            .Where(name => ReadFrontMatter(SkillPath(root, name, SkillFile)).GetValueOrDefault("description", "") == "")
            .ToList();

    /// <summary>
    /// The skills that lack the example or the references heading, one entry for each heading missing.
    /// </summary>
    private static List<string> FindMissingSections(string root) =>
        FindSkillsWithFile(root)
            .SelectMany(name => new[] { ExampleHeading, ReferencesHeading }
                .Where(heading => !File.ReadAllLines(SkillPath(root, name, SkillFile)).Contains(heading))
                .Select(heading => $"{name} (no '{heading}')"))
            .ToList();

    /// <summary>The skill folders that hold no tests.md.</summary>
    private static List<string> FindFoldersWithoutTestsFile(string root) =>
        FindSkills(root).Where(name => !File.Exists(SkillPath(root, name, TestsFile))).ToList();

    /// <summary>The differences between docs/CLAUDE.md's Skills table and the skills there are.</summary>
    private static List<string> FindClaudeMdRowProblems(string root) =>
        CompareRows(root, "docs/CLAUDE.md", "## Skills", slashed: true);

    /// <summary>The differences between .claude/README.md's table of skills and the skills there are.</summary>
    private static List<string> FindReadmeRowProblems(string root) =>
        CompareRows(root, ".claude/README.md", "## The skills", slashed: false);

    /// <summary>Every file in a skill folder that the solution doesn't list under that folder.</summary>
    private static List<string> FindFilesOutsideTheSolution(string root)
    {
        var listed = XDocument.Load(Path.Combine(root, "Nagwag.slnx")).Descendants("Folder")
            .ToDictionary(folder => (string)folder.Attribute("Name")!,
                folder => folder.Elements("File").Select(file => (string)file.Attribute("Path")!).ToHashSet());
        return FindSkills(root)
            .SelectMany(name => RepositoryFiles.EnumerateFiles(Path.Combine(root, ".claude", "skills", name), "*")
                .Select(file => RepositoryFiles.PathFromRoot(root, file))
                .Where(file => !listed.GetValueOrDefault($"/.claude/skills/{name}/", []).Contains(file)))
            .Order(StringComparer.Ordinal)
            .Select(file => $"{file} (not in Nagwag.slnx)")
            .ToList();
    }

    /// <summary>
    /// What a skill says about itself: its front matter as name and value, the first of a repeated name kept, since
    /// the repeat is named by its own rule.
    /// </summary>
    private static Dictionary<string, string> ReadFrontMatter(string skillFile) =>
        ReadFrontMatterPairs(skillFile).GroupBy(pair => pair.Key)
            .ToDictionary(key => key.Key, key => key.First().Value);

    /// <summary>
    /// The lines between a skill's two --- marks, one name and value each in the order written; empty when the file
    /// does not begin with such a block.
    /// </summary>
    private static List<(string Key, string Value)> ReadFrontMatterPairs(string skillFile)
    {
        string[] lines = File.ReadAllLines(skillFile);
        if (lines.Length == 0 || lines[0].Trim() != "---") return [];

        return lines.Skip(1).TakeWhile(line => line.Trim() != "---")
            .Where(line => line.Contains(':') && !char.IsWhiteSpace(line[0]))
            .Select(line => (line[..line.IndexOf(':')].Trim(), line[(line.IndexOf(':') + 1)..].Trim()))
            .ToList();
    }

    /// <summary>
    /// Compares the skills a doc's table names, found in its own section, with the skills there are: one entry for
    /// a skill with no row and one for a row that names no skill.
    /// </summary>
    private static List<string> CompareRows(string root, string doc, string heading, bool slashed)
    {
        var lines = File.ReadAllLines(Path.Combine(root, doc));
        int start = Array.IndexOf(lines, heading);
        if (start < 0) return [$"{doc}: no '{heading}' section"];

        var named = lines.Skip(start + 1).TakeWhile(line => !line.StartsWith("## ", StringComparison.Ordinal))
            .Where(line => line.StartsWith('|'))
            .SelectMany(line => line.Split('|').Select(text => SkillNameIn(text.Trim(), slashed)))
            .OfType<string>()
            .ToList();
        var skills = FindSkills(root);
        return skills.Except(named).Select(name => $"{doc}: no row for '{name}'")
            .Concat(named.Except(skills).Select(name => $"{doc}: row for '{name}', which is not a skill"))
            .ToList();
    }

    /// <summary>
    /// The skill a table cell names when the cell is only that name in backticks, with a leading slash where the
    /// doc writes the command; otherwise nothing. A skill's name is lowercase letters and hyphens.
    /// </summary>
    private static string? SkillNameIn(string cell, bool slashed)
    {
        string opening = slashed ? "`/" : "`";
        if (cell.Length <= opening.Length + 1) return null;
        if (!cell.StartsWith(opening, StringComparison.Ordinal) || !cell.EndsWith('`')) return null;

        string name = cell[opening.Length..^1];
        return name.All(letter => letter is >= 'a' and <= 'z' or '-') ? name : null;
    }

    /// <summary>Plants a repository for these skills: each whole, listed in both docs and in the solution.</summary>
    private void PlantTree(params string[] names)
    {
        foreach (string name in names)
        {
            Plant($".claude/skills/{name}/{SkillFile}", SkillText(name, "Does a thing."));
            Plant($".claude/skills/{name}/{TestsFile}", "cases");
        }

        Plant("docs/CLAUDE.md", ClaudeMdText(names));
        Plant(".claude/README.md", ReadmeText(names));
        Plant("Nagwag.slnx", SolutionText(names));
    }

    /// <summary>A skill's text, with the front matter given and each closing heading unless left out.</summary>
    private static string SkillText(string name, string description, bool withExample = true,
        bool withReferences = true)
    {
        string example = withExample ? $"{ExampleHeading}\n\nAn example.\n\n" : "";
        string references = withReferences ? $"{ReferencesHeading}\n\n- A source\n" : "";

        return $"---\nname: {name}\ndescription: {description}\n---\n\n# Skill\n\n{example}{references}";
    }

    /// <summary>A docs/CLAUDE.md with a Skills table that has a row for each name, and a section after it.</summary>
    private static string ClaudeMdText(params string[] names)
    {
        string rows = string.Concat(names.Select(name => $"| Build | A job | `/{name}` |\n"));

        return $"# Guide\n\n## Skills\n\n| Group | Job | Skill |\n|---|---|---|\n{rows}\n## After\n\n`/mcp`\n";
    }

    /// <summary>A .claude/README.md with a table of skills that has a row for each name.</summary>
    private static string ReadmeText(params string[] names)
    {
        string rows = string.Concat(names.Select(name => $"| Build | `{name}` | A job |\n"));

        return $"# Claude\n\n## The skills\n\n| Group | Skill | Its job |\n|---|---|---|\n{rows}";
    }

    /// <summary>A Nagwag.slnx that lists SKILL.md and tests.md under each name's folder.</summary>
    private static string SolutionText(params string[] names)
    {
        string folders = string.Concat(names.Select(SolutionFolder));

        return $"<Solution>\n{folders}</Solution>\n";
    }

    /// <summary>The solution's folder for one skill, with its two files, ending in a line break.</summary>
    private static string SolutionFolder(string name) =>
        $"""
         <Folder Name="/.claude/skills/{name}/">
           <File Path=".claude/skills/{name}/{SkillFile}" />
           <File Path=".claude/skills/{name}/{TestsFile}" />
         </Folder>

         """;

    /// <summary>Writes a file at this path, from the planted repository's root.</summary>
    private void Plant(string path, string text)
    {
        string file = Path.Combine(_base, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }
}
