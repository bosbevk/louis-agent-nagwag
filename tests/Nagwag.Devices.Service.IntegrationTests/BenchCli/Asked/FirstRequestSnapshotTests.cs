using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Testing;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Asked;

/// <summary>
/// All the model is sent with a chat's first line is held to a committed golden file, the framework's part of it too.
/// So a new version of the framework that asks in another way is seen, and with it that old recordings no longer fit.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class FirstRequestSnapshotTests
{
    /// <summary>The golden file the request is held to, relative to the repository's root.</summary>
    private const string GoldenFile =
        "tests/Nagwag.Devices.Service.IntegrationTests/BenchCli/Asked/FirstRequestSnapshot.md";

    /// <summary>The request matches the golden file, or it is written again on purpose.</summary>
    [Test]
    public async Task WhatTheModelIsSent_MatchesTheGoldenFile()
    {
        await using var eye = await PretendEye.StartAsync();
        var model = new ScriptedModel();

        await BenchChat.TypeAsync(model, "Go on.");

        var request = model.Requests.All.Single();
        Golden.Match(GoldenFile,
            string.Join("\n\n", request.Parts.Select(part => $"# {part.Key}\n\n{part.Value.Trim()}")));
    }
}
