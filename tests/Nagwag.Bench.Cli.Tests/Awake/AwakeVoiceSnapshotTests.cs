using LouisAgent.Core.Prompting;
using LouisAgent.Core.Prompting.Headers;
using LouisAgent.Core.Prompting.Roles;
using Nagwag.Bench.Cli.Awake;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Awake;

/// <summary>
/// The instructions of the AI that is woken are held to a committed golden file: a change to them is made on purpose,
/// and its diff is reviewed.
/// </summary>
public sealed class AwakeVoiceSnapshotTests
{
    /// <summary>The golden file they are held to, relative to the repository's root.</summary>
    private const string GoldenFile = "tests/Nagwag.Bench.Cli.Tests/Awake/AwakeVoiceSnapshot.md";

    /// <summary>What it gets matches the golden file, or that is written again on purpose.</summary>
    [Test]
    public void ItsVoice_MatchesTheGoldenFile()
    {
        var identity = new AwakeIdentity();
        var path = RoleCatalog.FileName(identity.DefaultVoice, RoleLevel.Agent);
        var file = identity.Prompts.GetFileInfo(path);
        Assert.That(file.Exists, Is.True, $"The program holds no voice at {path}.");
        using var reader = new StreamReader(file.CreateReadStream());

        var voice = PromptHeaders.Split(path, reader.ReadToEnd()).Body;
        Assert.That(voice, Does.Contain("Say nothing of origin."));
        Golden.Match(GoldenFile, voice);
    }
}
