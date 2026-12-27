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

    /// <summary>The golden file of the request on an Eye without motors.</summary>
    private const string FixedEyeGoldenFile =
        "tests/Nagwag.Devices.Service.IntegrationTests/BenchCli/Asked/FirstRequestFixedEyeSnapshot.md";

    /// <summary>The request matches the golden file, or it is written again on purpose.</summary>
    [Test]
    public async Task WhatTheModelIsSent_MatchesTheGoldenFile()
    {
        await using var eye = await PretendEye.StartAsync();
        var model = new ScriptedModel();

        await BenchChat.TypeAsync(model, "Go on.");

        MatchTheFirstRequest(GoldenFile, model);
    }

    /// <summary>
    /// The request of an agent on an Eye without motors matches its own golden file, the guide after the voice too.
    /// </summary>
    [Test]
    public async Task WhatAFixedEyesAgentIsSent_MatchesItsGoldenFile()
    {
        await using var eye = await PretendEye.StartAsync(hasNoMotors: true);
        var model = new ScriptedModel();

        await BenchChat.TypeOnAsync(model, hasNoMotors: true, "Go on.");

        MatchTheFirstRequest(FixedEyeGoldenFile, model);
    }

    /// <summary>The model is told that the Eye can't turn, once, and only of an Eye without motors.</summary>
    [Test]
    public async Task TheModel_IsToldThatTheEyeCantTurn_OnlyWhenItCant([Values] bool hasNoMotors)
    {
        await using var eye = await PretendEye.StartAsync(hasNoMotors: hasNoMotors);
        var model = new ScriptedModel();

        await BenchChat.TypeOnAsync(model, hasNoMotors, "Go on.");

        var prompt = model.Requests.All.Single().Parts["system prompt"];
        Assert.That(prompt.Split("# This Eye can't turn"), Has.Length.EqualTo(hasNoMotors ? 2 : 1), prompt);
    }

    /// <summary>Holds all the model was sent with the chat's one line to this golden file, part by part.</summary>
    private static void MatchTheFirstRequest(string goldenFile, ScriptedModel model)
    {
        var request = model.Requests.All.Single();
        Golden.Match(goldenFile,
            string.Join("\n\n", request.Parts.Select(part => $"# {part.Key}\n\n{part.Value.Trim()}")));
    }
}
