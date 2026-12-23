using LouisAgent.Core.Prompting;
using LouisAgent.Core.Prompting.Headers;
using LouisAgent.Core.Prompting.Roles;
using Nagwag.Bench.Cli.Identity;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Identity;

/// <summary>
/// The bench's voice goes to the model on every request, so it is held to a committed golden file: a change to its
/// words is made on purpose, and its diff is reviewed.
/// </summary>
public sealed class BenchVoiceSnapshotTests
{
    /// <summary>The golden file the voice is held to, relative to the repository's root.</summary>
    private const string GoldenFile = "tests/Nagwag.Bench.Cli.Tests/Identity/BenchVoiceSnapshot.md";

    /// <summary>The voice the agent gets matches the golden file, or it is written again on purpose.</summary>
    [Test]
    public void TheVoiceTheAgentGets_MatchesTheGoldenFile() => Golden.Match(GoldenFile, ReadVoice());

    /// <summary>The identity's default voice, built into the program, as the framework gives it to the model.</summary>
    private static string ReadVoice()
    {
        var identity = new BenchIdentity();
        string path = RoleCatalog.FileName(identity.DefaultVoice, RoleLevel.Agent);
        var file = identity.Prompts.GetFileInfo(path);
        Assert.That(file.Exists, Is.True, $"The program holds no voice at {path}.");

        // The header is for the framework's loader, and the model never reads it.
        using var reader = new StreamReader(file.CreateReadStream());
        return PromptHeaders.Split(path, reader.ReadToEnd()).Body;
    }
}
