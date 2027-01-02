using System.Text.Json.Nodes;
using LouisAgent.Core.Anthropic;
using LouisAgent.Core.Config;
using LouisAgent.Core.Config.Choices;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Checks.Scenes;
using Nagwag.Bench.Checks.Scenes.Asking;
using Nagwag.Bench.Checks.Scenes.Counting;
using Nagwag.Bench.Checks.Scenes.Kept;
using Nagwag.Bench.Checks.Scenes.Stops;
using Nagwag.Bench.Checks.Scenes.Telling;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Thinking;
using Nagwag.Bench.Testing.Model;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Models;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Reading.Efforts;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting.ChatProgram;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Scenes;

/// <summary>The trial of one form with another effort: what it sends and how it is counted.</summary>
[Category("Integration")]
public sealed class SceneEffortTests
{
    private static readonly TrialPlan JsonOff = TrialPlan.Find(["json", "off"])!.Value.Plan;

    /// <summary>The model's usual effort has its answers already, so naming it chooses no trial.</summary>
    [TestCase("json low")]
    [TestCase("haiku json low")]
    [TestCase("gemma json off")]
    [TestCase("json+svg off")]
    [TestCase("json none")]
    [TestCase("off")]
    public void OtherWords_ChooseNoTrial(string words) =>
        Assert.That(TrialPlan.Find(words.Split(' ')), Is.Null);

    /// <summary>
    /// Off on the wire is what the program sends for a woken Manager by its shipped settings, and isn't what low sends.
    /// </summary>
    [Test]
    public async Task Off_IsSentAsTheProgramSendsIt()
    {
        using var server = new ModelStandIn();
        var options = new LlmOptions
        {
            Model = SceneModel.Haiku.Name,
            Endpoint = server.Address,
            ApiKey = StandInKey,
            MaxRetries = 0
        };
        using var trial = AnthropicProvider.Instance.Create(options);
        using var program = new UnshownThinkingProvider(AnthropicProvider.Instance).Create(options);
        var messages = SceneRequest.Write(JsonOff.Asks[0]);

        TurnThinkingClient.ThinkAs(new LeastThinking(ChatLimits.ReadFrom(Committed).Waking.Thinking));
        await program.GetStreamingResponseAsync(messages, SceneRequest.OptionsWith(ThinkingEffort.High)).ToListAsync();
        await trial.GetStreamingResponseAsync(messages, SceneRequest.OptionsWith(ThinkingEffort.Off)).ToListAsync();
        await trial.GetStreamingResponseAsync(messages, SceneRequest.OptionsWith(ThinkingEffort.Low)).ToListAsync();

        var sent = server.Bodies.Select(body => JsonNode.Parse(body)!)
            .Select(body => $"{body["thinking"]?.ToJsonString()} {body["output_config"]?.ToJsonString()}").ToList();
        TestContext.Out.WriteLine(string.Join('\n', sent));
        Assert.That(sent, Has.Count.EqualTo(3));
        Assert.That(sent[1], Is.EqualTo(sent[0]));
        Assert.That(sent[2], Is.Not.EqualTo(sent[0]));
    }

    /// <summary>
    /// Each request has no thinking and is else the one that was asked with low, and the count sets both side by side.
    /// </summary>
    [Test]
    public async Task TheTrial_AsksWithoutThinking_AndIsCountedBesideTheUsual()
    {
        var folder = Directory.CreateTempSubdirectory("nagwag-scenes-").FullName;
        try
        {
            var usual = new TrialFile(Path.Combine(folder, "trial.jsonl"));
            foreach (var ask in TrialPlan.EachForm.Asks.Where(ask => ask.Form == AskedForm.Json))
                usual.Add(new TrialLine(ask.Key, 1, Answered(tokensOut: 300)));
            var efforts = new HashSet<ReasoningEffort?>();
            using var model = new ScriptedModel
            {
                Usage = new UsageDetails { InputTokenCount = 1000, OutputTokenCount = 50 },
                Standing = (_, options, _) =>
                {
                    efforts.Add(options?.Reasoning?.Effort);
                    return Task.FromResult<AIContent>(new TextContent("There may be somebody there."));
                }
            };
            var kept = new TrialFile(Path.Combine(folder, JsonOff.FileOf(SceneModel.Haiku)));

            await new SceneTrial(model, SceneModel.Haiku, JsonOff, new TrialPrice(0.1m, 0.5m), kept, TextWriter.Null)
                .RunAsync();

            var told = EffortTable.Tell(JsonOff, ThinkingEffort.Off, SceneModel.Haiku, folder);
            Assert.That(efforts, Is.EqualTo(new ReasoningEffort?[] { ReasoningEffort.None }));
            Assert.That(kept.Answers.Keys, Is.EquivalentTo(usual.Answers.Keys), "the same questions");
            Assert.That(told, Does.StartWith("claude-haiku-5-5, the scene as json alone")
                .And.Contain($"{"",22}      off      low\nAnswers, of 72{"",8}       72       72\n")
                .And.Contain($"Tokens out an answer{"",2}       50      300\n"));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static TrialAnswer Answered(long tokensOut) => new(Finding.SomethingNew, "There may be somebody there.",
        IsRightEnding: true, new AnswerCounts(0, 0, 0, 0, 0, 0), 1000, tokensOut, 2, 0.0002m);
}
