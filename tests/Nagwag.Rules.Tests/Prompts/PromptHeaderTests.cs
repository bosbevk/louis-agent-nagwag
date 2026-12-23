using LouisAgent.Choices;
using LouisAgent.Core.Prompting;
using LouisAgent.Core.Prompting.Headers;

namespace Nagwag.Rules.Tests.Prompts;

/// <summary>
/// Keeps every prompt in src/ opening with a header the framework's own reader takes, naming the level its folder
/// stands for, so a bad one is found here and not when the agent starts.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0063-a-prompt-says-what-it-is.md">the framework's ADR 0063: a prompt says what it is</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0133-subagents-live-inside-their-agent.md">the framework's ADR 0133: subagents live inside their agent</seealso>
public sealed class PromptHeaderTests
{
    private const string Voice = "src/Nagwag.A/agents/a/voice.md";

    private string _base = "";

    /// <summary>Chooses the folder a test may plant its tree in.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>Every prompt's header is a good one; a failure names each prompt and what to change.</summary>
    [Test]
    public void EveryPrompt_OpensWithAGoodHeader() =>
        Assert.That(FindProblems(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>The check reads the bench's voice, so it can't pass by reading nothing.</summary>
    [Test]
    public void TheCheck_ReadsTheBenchsVoice() =>
        Assert.That(FindPrompts(RepositoryFiles.FindRoot()),
            Does.Contain("src/Nagwag.Bench.Cli/agents/bench/voice.md"));

    /// <summary>A good header passes at every place a prompt can stand.</summary>
    [TestCase(Voice, "voice", "agent")]
    [TestCase("src/Nagwag.A/agents/a/subagents/b/voice.md", "voice", "subagent")]
    [TestCase("src/Nagwag.A/agents/a/lookups/c/voice.md", "voice", "lookup")]
    [TestCase("src/Nagwag.A/agents/a/lookup.md", "lookup", "lookup")]
    public void AGoodHeader_Passes(string path, string name, string level)
    {
        Plant(path, $"---\nname: {name}\ndescription: What it is.\nmetadata:\n  level: {level}\n---\n# A\n");

        Assert.That(FindProblems(_base), Is.Empty);
    }

    /// <summary>A skill is named for its folder, and a skill and a shared prompt run at no level.</summary>
    [TestCase("src/Nagwag.A/agents/a/skills/greet/SKILL.md", "greet")]
    [TestCase("src/Nagwag.A/skills/greet/SKILL.md", "greet")]
    [TestCase("src/Nagwag.A/shared/tone.md", "tone")]
    public void AGoodHeaderWithNoLevel_Passes(string path, string name)
    {
        Plant(path, $"---\nname: {name}\ndescription: What it is.\n---\n# A\n");

        Assert.That(FindProblems(_base), Is.Empty);
    }

    /// <summary>Each header the framework's reader refuses is named, with the reader's own reason.</summary>
    [TestCase("---\nname: voice\ndescription: What it is.\n", "never closes")]
    [TestCase("---\nname: [voice\n---\n", "isn't YAML")]
    [TestCase("---\nname: other\ndescription: What it is.\n---\n", "'other' must be 'voice'")]
    [TestCase("---\nname: voice\n---\n", "needs a description")]
    [TestCase("---\nname: voice\ndescription: What it is.\nlevel: agent\n---\n", "has 'level'")]
    [TestCase("---\nname: voice\ndescription: What it is.\nmetadata:\n  level: boss\n---\n", "'boss' is not a level")]
    public void AHeaderTheReaderRefuses_IsNamed(string text, string reason)
    {
        Plant(Voice, text);

        Assert.That(FindProblems(_base),
            Has.Count.EqualTo(1).And.One.StartsWith($"{Voice}: ").And.One.Contains(reason));
    }

    /// <summary>A prompt that opens with no header is named, though the framework would read it whole.</summary>
    [Test]
    public void APromptWithNoHeader_IsNamed()
    {
        Plant(Voice, "# A\n");

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{Voice}: no header" }));
    }

    /// <summary>A header that names no level, or another than its folder's, is named with both.</summary>
    [TestCase(Voice, "voice", "", "none, not agent")]
    [TestCase(Voice, "voice", "metadata:\n  level: subagent\n", "subagent, not agent")]
    [TestCase("src/Nagwag.A/agents/a/subagents/b/voice.md", "voice", "metadata:\n  level: agent\n",
        "agent, not subagent")]
    [TestCase("src/Nagwag.A/agents/a/lookups/c/voice.md", "voice", "metadata:\n  level: subagent\n",
        "subagent, not lookup")]
    [TestCase("src/Nagwag.A/agents/a/skills/greet/SKILL.md", "greet", "metadata:\n  level: agent\n",
        "agent, not none")]
    public void AnotherLevelThanTheFolders_IsNamed(string path, string name, string metadata, string levels)
    {
        Plant(path, $"---\nname: {name}\ndescription: What it is.\n{metadata}---\n# A\n");

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{path}: names the level {levels}" }));
    }

    /// <summary>A README beside the prompts, and Markdown outside their folders, are no prompts.</summary>
    [Test]
    public void OtherMarkdown_IsNotRead()
    {
        Plant("src/Nagwag.A/agents/README.md", "# The agents\n");
        Plant("src/Nagwag.A/Pictures/CREDITS.md", "# Credits\n");
        Plant("src/README.md", "# The code\n");

        Assert.That(FindPrompts(_base), Is.Empty);
    }

    /// <summary>What is wrong with each prompt's header, as the prompt's path and what to change.</summary>
    private static List<string> FindProblems(string root) =>
        FindPrompts(root)
            .Select(path => ProblemOf(path, File.ReadAllText(Path.Combine(root, path))))
            .OfType<string>()
            .ToList();

    /// <summary>
    /// The prompts in src/, each by its path from the root: the Markdown in a project's own prompt folders, their
    /// READMEs aside.
    /// </summary>
    private static List<string> FindPrompts(string root) =>
        RepositoryFiles.EnumerateFiles(root, "*.md")
            .Select(file => RepositoryFiles.PathFromRoot(root, file))
            .Where(path => path.Split('/') is ["src", _, "agents" or "skills" or "shared", .., not "README.md"])
            .Order(StringComparer.Ordinal)
            .ToList();

    /// <summary>What is wrong with one prompt's header, if anything.</summary>
    private static string? ProblemOf(string path, string text)
    {
        try
        {
            return PromptHeaders.Split(path, text).Header is { } header
                ? LevelProblemOf(path, header.Level)
                : $"{path}: no header";
        }
        catch (PromptHeaderException refused)
        {
            // The reader's own words name the file and what to change.
            return refused.Message;
        }
    }

    /// <summary>What is wrong with the level a header names, if anything.</summary>
    private static string? LevelProblemOf(string path, RoleLevel? named)
    {
        var expected = LevelOf(path);
        return named == expected ? null : $"{path}: names the level {Text(named)}, not {Text(expected)}";
    }

    /// <summary>The level a prompt's folder stands for: none for a skill or a shared prompt.</summary>
    private static RoleLevel? LevelOf(string path) => path.Split('/')[2..] switch
    {
        ["agents", _, "skills", ..] => null,
        ["agents", _, "subagents", ..] => RoleLevel.Subagent,
        ["agents", _, "lookups", ..] or ["agents", _, "lookup.md"] => RoleLevel.Lookup,
        ["agents", ..] => RoleLevel.Agent,
        _ => null
    };

    /// <summary>A level as a header writes it.</summary>
    private static string Text(RoleLevel? level) => level?.Wire() ?? "none";

    /// <summary>Writes a file at this path, from the planted repository's root.</summary>
    private void Plant(string path, string text)
    {
        string file = Path.Combine(_base, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }
}
