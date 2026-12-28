using System.Text.Json.Nodes;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Warmth;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Typed;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting.ChatProgram;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Thinking;

/// <summary>
/// The program asks its model to think as hard as its settings say and to send no text of it, and hands each thought
/// back as it came.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class UnshownThinkingRequestTests
{
    private const string Signature = "the-thoughts-signature";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private ChatProgram _chat = null!;

    /// <summary>The program, in an empty folder of the test's own.</summary>
    [SetUp]
    public void MakeTheProgramReady() => _chat = new ChatProgram();

    /// <summary>The folder goes once the test is done, with any logs in it.</summary>
    [TearDown]
    public void RemoveItsFolder() => _chat.Dispose();

    /// <summary>
    /// The real program, one question that takes a tool: both requests ask for medium effort with the thinking left
    /// out, and the second carries the first reply's thought, with its signature.
    /// </summary>
    [Test]
    public async Task TheRealProgram_AsksForNoThinkingText_AndSendsTheThoughtBack()
    {
        await using var eye = await PretendEye.StartAsync();
        await using var model = await StandInModel.StartAsync();
        model.AddThought(Signature, WarmthCall.Written());
        var start = _chat.PrepareForTheEye((EyeTools.MovingHashSetting, await HashOfAsync(hasNoMotors: false)),
            ("Llm:Profiles:anthropic:Endpoint", model.Address));

        await RunToItsEndAsync(start, exitCode: 0, async input =>
        {
            await input.WriteLineAsync("How is the Eye?");
            using var over = new CancellationTokenSource(Patience);
            while (model.Requests < 2) await Task.Delay(TimeSpan.FromMilliseconds(20), over.Token);
            await input.WriteLineAsync("exit");
        });

        var requests = model.Bodies.Select(body => JsonNode.Parse(body)!).ToList();
        Assert.That(requests, Has.Count.EqualTo(2));
        Assert.Multiple(() =>
        {
            foreach (var request in requests)
            {
                Assert.That(request["output_config"]?["effort"]?.GetValue<string>(), Is.EqualTo("medium"));
                Assert.That(request["thinking"]?["type"]?.GetValue<string>(), Is.EqualTo("adaptive"));
                Assert.That(request["thinking"]?["display"]?.GetValue<string>(), Is.EqualTo("omitted"));
            }

            var thoughts = requests[1]["messages"]!.AsArray()
                .SelectMany(message => message!["content"] as JsonArray ?? [])
                .Where(block => block!["type"]!.GetValue<string>() == "thinking");
            Assert.That(thoughts.Select(block => block!["signature"]!.GetValue<string>()),
                Is.EqualTo(new[] { Signature }));
        });
    }
}
