namespace Nagwag.Rules.Tests.Agents;

/// <summary>
/// A small repository of agents that matches in every list, for a test to write into a folder and then spoil in one
/// place. It holds only the lines the roster test reads.
/// </summary>
public sealed class PlantedAgents
{
    /// <summary>The agent files in .claude/agents/.</summary>
    public List<string> Agents { get; } =
    [
        "investigator", "product-manager", "software-engineer", "code-reviewer", "plan-reviewer", "mechanical-reviewer"
    ];

    /// <summary>The Codex pairings in .codex/agents/.</summary>
    public List<string> Codex { get; } =
    [
        "investigator", "product-manager", "software-engineer", "code-reviewer", "plan-reviewer", "mechanical-reviewer"
    ];

    /// <summary>The model hook's list of agents it judges.</summary>
    public List<string> Hook { get; } =
    [
        "investigator", "product-manager", "software-engineer", "code-reviewer", "plan-reviewer", "mechanical-reviewer"
    ];

    /// <summary>The hook's suite's owners.</summary>
    public List<string> SuiteOwners { get; } = ["product-manager", "software-engineer"];

    /// <summary>The hook's suite's reviewers.</summary>
    public List<string> SuiteReviewers { get; } = ["code-reviewer", "plan-reviewer", "mechanical-reviewer"];

    /// <summary>The hook's suite's designers.</summary>
    public List<string> SuiteDesigners { get; } = [];

    /// <summary>The read-only guard's list.</summary>
    public List<string> ReadOnly { get; } = ["investigator", "product-manager", "mechanical-reviewer"];

    /// <summary>The path guard's list of writers.</summary>
    public List<string> Writers { get; } = ["software-engineer", "code-reviewer"];

    /// <summary>The reviewers the git guard lets fetch main.</summary>
    public List<string> Fetchers { get; } = ["code-reviewer", "plan-reviewer"];

    /// <summary>The roles of the Owners table.</summary>
    public List<string> Table { get; } = ["product-manager", "software-engineer", "mechanical-reviewer"];

    /// <summary>Writes the files under this root.</summary>
    public void Write(string root)
    {
        foreach (string name in Agents) Put(root, $"{AgentRoster.AgentsFolder}/{name}.md", "---\n");
        foreach (string name in Codex) Put(root, $"{AgentRoster.CodexFolder}/{name}.toml", "name\n");

        Put(root, ".claude/hooks/agent-model-by-difficulty.sh", List("judged", Hook));
        Put(root, ".claude/hooks/test-agent-model-by-difficulty.sh",
            List("owners", SuiteOwners) + List("reviewers", SuiteReviewers) + List("designers", SuiteDesigners));
        Put(root, ".claude/hooks/read-only-agents.sh", List("judged", ReadOnly));
        Put(root, ".claude/hooks/agent-write-paths.sh", List("writers", Writers));
        Put(root, ".claude/hooks/agent-git-read-only.sh", List("fetchers", Fetchers));
        Put(root, AgentRoster.OwnersFile, OwnersText());
    }

    /// <summary>A shell variable's line, as a hook writes its list.</summary>
    private static string List(string variable, List<string> names) => $"{variable}=\"{string.Join(' ', names)}\"\n";

    /// <summary>The routing skill's Owners table, one row for each role, ahead of a table that is not it.</summary>
    private string OwnersText() =>
        "## Owners\n\n| Work | Role |\n|---|---|\n" +
        string.Concat(Table.Select(role => $"| some work | {role}, with its parts |\n")) +
        "\nA finding goes to the owner.\n";

    /// <summary>Writes a file, with its folder.</summary>
    private static void Put(string root, string path, string text)
    {
        string file = Path.Combine(root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }
}
