namespace Nagwag.Rules.Tests.Agents;

/// <summary>
/// Sets every list of agent names side by side and says where they disagree: each name must be an agent file, each
/// agent must be in the lists that have to hold all of them, and each agent file needs its Codex pairing.
/// </summary>
public static class AgentRosterCheck
{
    private const string ModelHook = ".claude/hooks/agent-model-by-difficulty.sh";
    private const string ModelSuite = ".claude/hooks/test-agent-model-by-difficulty.sh";
    private const string ReadOnlyGuard = ".claude/hooks/read-only-agents.sh";
    private const string PathGuard = ".claude/hooks/agent-write-paths.sh";
    private const string GitGuard = ".claude/hooks/agent-git-read-only.sh";
    private const string Investigator = "investigator";

    private static readonly string[] NotOwners = [Investigator, "code-reviewer", "boundary-reviewer", "plan-reviewer"];

    /// <summary>Every disagreement between the lists, each as a line that names the list and the agent.</summary>
    public static List<string> FindProblems(string root)
    {
        List<string> agents = AgentRoster.NamesIn(root, AgentRoster.AgentsFolder, ".md");
        List<string> codex = AgentRoster.NamesIn(root, AgentRoster.CodexFolder, ".toml");
        List<string> hook = AgentRoster.ShellList(root, ModelHook, "judged");
        List<string> suite = AgentRoster.ShellList(root, ModelSuite, "owners")
            .Concat(AgentRoster.ShellList(root, ModelSuite, "reviewers")).ToList();
        List<string> table = AgentRoster.OwnerRoles(root);
        List<string> everyAgentButTheImplementer = agents.Where(name => name != ImplementerExceptions.Name).ToList();
        List<string> owners = everyAgentButTheImplementer.Except(NotOwners).ToList();

        List<string> problems = [];
        problems.AddRange(Named(ModelHook, hook, agents));
        problems.AddRange(Named(ModelSuite, suite, agents));
        problems.AddRange(Named(ReadOnlyGuard, AgentRoster.ShellList(root, ReadOnlyGuard, "judged"), agents));
        problems.AddRange(Named(PathGuard, AgentRoster.ShellList(root, PathGuard, "writers"), agents));
        problems.AddRange(Named(GitGuard, AgentRoster.ShellList(root, GitGuard, "fetchers"), agents));
        problems.AddRange(Named(AgentRoster.OwnersFile, table, agents));
        problems.AddRange(Missing(ModelHook, hook, everyAgentButTheImplementer));
        problems.AddRange(Missing(ModelSuite, suite, hook.Except([Investigator]).ToList()));
        problems.AddRange(Unexpected(ModelSuite, suite, hook.Except([Investigator]).ToList()));
        problems.AddRange(Missing(AgentRoster.OwnersFile, table, owners));
        problems.AddRange(Unexpected(AgentRoster.OwnersFile, table, owners));
        problems.AddRange(Missing(AgentRoster.CodexFolder, codex, agents));
        problems.AddRange(Missing(AgentRoster.AgentsFolder, agents, codex));
        return problems;
    }

    /// <summary>A line for each name that is not an agent file, or one line saying the list was not found.</summary>
    private static IEnumerable<string> Named(string list, List<string> names, List<string> agents) =>
        names.Count == 0
            ? [$"{list}: no list of agents found"]
            : names.Except(agents).Select(name => $"{list}: {name} is not an agent file");

    /// <summary>A line for each wanted name that the list doesn't hold.</summary>
    private static IEnumerable<string> Missing(string list, List<string> names, List<string> wanted) =>
        wanted.Except(names).Select(name => $"{list}: {name} is missing");

    /// <summary>A line for each name the list holds that isn't wanted there.</summary>
    private static IEnumerable<string> Unexpected(string list, List<string> names, List<string> wanted) =>
        names.Except(wanted).Select(name => $"{list}: {name} is not expected");
}
