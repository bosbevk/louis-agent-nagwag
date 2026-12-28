using System.Reflection;
using LouisAgent.Abstractions.Packs;

namespace Nagwag.Rules.Tests.Projects;

/// <summary>
/// Keeps the agent's own tools out of the bench's command line, so every other program can offer the same ones: the
/// watch pack is the one pack there is.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0027-engine-identities-and-packs.md">the framework's ADR 0027: engine, identities and packs</seealso>
public sealed class PackPlacementTests
{
    /// <summary>The bench's command line holds no pack of its own; a failure names each.</summary>
    [Test]
    public void TheBench_HoldsNoPackOfItsOwn() => Assert.That(FindPacks("Nagwag.Bench.Cli"), Is.Empty);

    /// <summary>The same search finds the watch pack where it lives, so it can't pass by finding nothing.</summary>
    [Test]
    public void TheWatchPack_IsFoundWhereItLives() =>
        Assert.That(FindPacks("Nagwag.Packs.Watch"), Is.EqualTo(new[] { "Nagwag.Packs.Watch.WatchPack" }));

    /// <summary>The full name of every pack a built project of ours holds.</summary>
    private static List<string?> FindPacks(string project) =>
    [
        .. Assembly.LoadFrom(Path.Combine(AppContext.BaseDirectory, $"{ProjectFile.AssemblyOf(project)}.dll"))
            .GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false } && type.IsAssignableTo(typeof(IAgentPack)))
            .Select(type => type.FullName)
    ];
}
