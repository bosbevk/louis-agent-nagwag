namespace Nagwag.Rules.Tests.Agents;

/// <summary>
/// Keeps the agents' lists in step: the model hook, its suite, the read-only, path and git guards, the routing
/// skill's Owners table and the Codex pairing all name agents that have a file, and no agent goes missing from the
/// lists that must hold it. Each rule is proved on a planted tree.
/// </summary>
public sealed class AgentRosterTests
{
    private string _base = "";

    /// <summary>Chooses the folder a test may plant its tree in.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>The repository's own lists agree.</summary>
    [Test]
    public void TheRepositorysLists_Agree() =>
        Assert.That(AgentRosterCheck.FindProblems(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>A tree whose lists all match has nothing to report, and the implementer's exceptions pass.</summary>
    [Test]
    public void ATreeThatMatches_HasNoProblem()
    {
        new PlantedAgents().Write(_base);

        Assert.That(AgentRosterCheck.FindProblems(_base), Is.Empty);
    }

    /// <summary>An agent left out of the model hook is named, with the hook.</summary>
    [Test]
    public void AnAgentMissingFromTheHook_IsNamed()
    {
        var tree = new PlantedAgents();
        tree.Hook.Remove("software-engineer");
        tree.Write(_base);

        Assert.That(
            AgentRosterCheck.FindProblems(_base),
            Does.Contain(".claude/hooks/agent-model-by-difficulty.sh: software-engineer is missing"));
    }

    /// <summary>An agent left out of the Owners table is named, with the file that holds it.</summary>
    [Test]
    public void AnAgentMissingFromTheTable_IsNamed()
    {
        var tree = new PlantedAgents();
        tree.Table.Remove("mechanical-reviewer");
        tree.Write(_base);

        Assert.That(
            AgentRosterCheck.FindProblems(_base),
            Does.Contain(".claude/skills/route-specialist-work/SKILL.md: mechanical-reviewer is missing"));
    }

    /// <summary>A run that finds no list fails, whichever list it is.</summary>
    [Test]
    public void ARunThatFindsNoList_Fails()
    {
        Directory.CreateDirectory(Path.Combine(_base, ".claude", "agents"));
        File.WriteAllText(Path.Combine(_base, ".claude", "agents", "investigator.md"), "---\n");

        Assert.That(
            AgentRosterCheck.FindProblems(_base),
            Does.Contain(".claude/hooks/agent-model-by-difficulty.sh: no list of agents found"));
    }

    /// <summary>The implementer is accepted in the path guard's list, and missing from the model hook's.</summary>
    [Test]
    public void TheImplementer_IsAcceptedInThePathGuardAndMissingFromTheHook()
    {
        var tree = new PlantedAgents();
        tree.Write(_base);

        Assert.That(tree.Hook, Does.Not.Contain(ImplementerExceptions.Name));
        Assert.That(tree.Writers, Does.Contain(ImplementerExceptions.Name));
        Assert.That(AgentRosterCheck.FindProblems(_base), Is.Empty);
    }

    /// <summary>The implementer in the Owners table is named.</summary>
    [Test]
    public void TheImplementerInTheTable_IsNamed()
    {
        var tree = new PlantedAgents();
        tree.Table.Add(ImplementerExceptions.Name);
        tree.Write(_base);

        Assert.That(
            AgentRosterCheck.FindProblems(_base),
            Does.Contain(".claude/skills/route-specialist-work/SKILL.md: implementer is not expected"));
    }

    /// <summary>A name in a guard's list that has no agent file is named.</summary>
    [Test]
    public void ANameWithNoAgentFile_IsNamed()
    {
        var tree = new PlantedAgents();
        tree.Fetchers.Add("ghost-reviewer");
        tree.Write(_base);

        Assert.That(
            AgentRosterCheck.FindProblems(_base),
            Does.Contain(".claude/hooks/agent-git-read-only.sh: ghost-reviewer is not an agent file"));
    }

    /// <summary>An agent file with no Codex pairing is named.</summary>
    [Test]
    public void AnAgentWithNoCodexPairing_IsNamed()
    {
        var tree = new PlantedAgents();
        tree.Codex.Remove("product-manager");
        tree.Write(_base);

        Assert.That(
            AgentRosterCheck.FindProblems(_base),
            Does.Contain(".codex/agents: product-manager is missing"));
    }
}
