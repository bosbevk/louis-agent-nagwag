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

    /// <summary>A tree whose lists all match has nothing to report.</summary>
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

    /// <summary>A designer the hook judges is one its suite has to try, in the suite's list of designers.</summary>
    [Test]
    public void ADesigner_IsWantedInTheSuite()
    {
        var tree = new PlantedAgents();
        tree.Hook.Add("graphic-designer");
        tree.Agents.Add("graphic-designer");
        tree.Codex.Add("graphic-designer");
        tree.Table.Add("graphic-designer");
        tree.Write(_base);
        var leftOut = AgentRosterCheck.FindProblems(_base);

        tree.SuiteDesigners.Add("graphic-designer");
        tree.Write(_base);
        var tried = AgentRosterCheck.FindProblems(_base);

        Assert.Multiple(() =>
        {
            Assert.That(leftOut, Is.EqualTo(new[]
            {
                ".claude/hooks/test-agent-model-by-difficulty.sh: graphic-designer is missing"
            }));
            Assert.That(tried, Is.Empty);
        });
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

    /// <summary>The retired implementer, still named in the path guard once its file is gone, is named.</summary>
    [Test]
    public void TheImplementerInThePathGuard_IsNamed()
    {
        var tree = new PlantedAgents();
        tree.Writers.Add("implementer");
        tree.Write(_base);

        Assert.That(
            AgentRosterCheck.FindProblems(_base),
            Does.Contain(".claude/hooks/agent-write-paths.sh: implementer is not an agent file"));
    }

    /// <summary>The implementer's file, left with no line in the model hook, is named like any other agent's.</summary>
    [Test]
    public void TheImplementerMissingFromTheHook_IsNamed()
    {
        var tree = new PlantedAgents();
        tree.Agents.Add("implementer");
        tree.Codex.Add("implementer");
        tree.Write(_base);

        Assert.That(
            AgentRosterCheck.FindProblems(_base),
            Does.Contain(".claude/hooks/agent-model-by-difficulty.sh: implementer is missing"));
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
