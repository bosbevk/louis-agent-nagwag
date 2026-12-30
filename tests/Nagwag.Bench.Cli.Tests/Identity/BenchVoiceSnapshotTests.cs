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
    public void TheVoiceTheAgentGets_MatchesTheGoldenFile()
    {
        var (path, text) = ReadVoiceFile();

        // The header is for the framework's loader, and the model never reads it.
        Golden.Match(GoldenFile, PromptHeaders.Split(path, text).Body);
    }

    /// <summary>
    /// The voice fits any program that has a person and the Eye's tools, so neither its words nor its header say that
    /// the person sits at a terminal.
    /// </summary>
    [Test]
    public void TheVoice_NamesNoTerminal() =>
        Assert.That(ReadVoiceFile().Text, Does.Not.Contain("terminal").IgnoreCase);

    /// <summary>
    /// The voice is the same for an Eye that can't turn, which has no raw picture tool, so it never names that one.
    /// Nor does it have the AI say that a photo was sent: the program says when one opened.
    /// </summary>
    [Test]
    public void TheVoice_NamesNoRawPictureTool_AndClaimsNoPhoto() => Assert.That(ReadVoiceFile().Text,
        Does.Not.Contain("eye_camera_capture_frame").And.Not.Contain("say that the photo was sent"));

    /// <summary>The identity's default voice, built into the program, with its header and where it was found.</summary>
    private static (string Path, string Text) ReadVoiceFile()
    {
        var identity = new BenchIdentity();
        string path = RoleCatalog.FileName(identity.DefaultVoice, RoleLevel.Agent);
        var file = identity.Prompts.GetFileInfo(path);
        Assert.That(file.Exists, Is.True, $"The program holds no voice at {path}.");

        using var reader = new StreamReader(file.CreateReadStream());
        return (path, reader.ReadToEnd());
    }
}
