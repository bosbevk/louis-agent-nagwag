using System.Text.Json.Nodes;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Models;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.AwakeStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting.ChatProgram;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Thinking.IconProgram;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Thinking;

/// <summary>
/// The program as each of the three Haiku icons starts it. A woken Haiku thinks a little about the scene, a question
/// somebody types gets the thought its profile asks for, and a look by itself gets none, whichever model looks.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class IconEffortTests
{
    /// <summary>
    /// Each request carries its own effort, with both of the Manager's open at once, and the woken one the JSON scene
    /// and room to think.
    /// </summary>
    [TestCase("haiku-haiku.json", "anthropic")]
    [TestCase("haiku-sonnet.json", "sonnet")]
    [TestCase("haiku-gemma.json", "gemma")]
    public async Task EachRequest_CarriesItsOwnEffort(string icon, string looking)
    {
        await using var eye = await StartInAnAlertAsync();
        var typedCame = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var haiku = new ModelStandIn
        {
            Words = OneMan(),
            BeforeAnswer = body => IsWoken(body) ? typedCame.Task : Task.CompletedTask
        };
        using var other = new ModelStandIn { Words = OneMan(), Running = "gemma-4-e4b" };
        using var program = new ChatProgram();
        var looker = looking == "anthropic" ? haiku : other;

        await RunToItsEndAsync(await PrepareAsync(program, icon, haiku, other), exitCode: 0, async typing =>
        {
            await Task.Delay(TimeSpan.FromSeconds(2));
            eye.Presence.Sense(Reading(someone: true));
            await UntilAsync(() => haiku.Bodies.Any(IsWoken), "A wake", program.ReadLog);
            await typing.WriteLineAsync(Question);
            await UntilAsync(() => haiku.Bodies.Any(IsTyped), "An answer", program.ReadLog);
            typedCame.SetResult();
        });

        var woken = Read(haiku.Bodies.First(IsWoken));
        var typed = Read(haiku.Bodies.First(IsTyped));
        var looks = looker.Bodies.Where(body => HoldsAPicture(body) && !IsWoken(body) && !IsTyped(body)).Select(Read);
        Assert.Multiple(() =>
        {
            Assert.That(EffortOf(woken), Is.EqualTo("adaptive low"));
            Assert.That(EffortOf(typed), Is.EqualTo("adaptive medium"));
            Assert.That(looks.Select(EffortOf), Is.Not.Empty.And.All.EqualTo(looking == "gemma" ? "none" : "disabled"));
            Assert.That(woken["max_tokens"]!.GetValue<int>(), Is.GreaterThanOrEqualTo(8000));
            Assert.That(woken["messages"]!.ToJsonString(), Does.Contain("the scene of the visit until now")
                .And.Contain("people").And.Contain("P1"));
        });
    }

    private static bool HoldsAPicture(string body) => body.Contains("image", StringComparison.Ordinal);

    private static JsonNode Read(string body) => JsonNode.Parse(body)!;

    /// <summary>All a request says of thinking, in Anthropic's way or in OpenAI's.</summary>
    private static string EffortOf(JsonNode request) => string.Join(' ',
        new[] { request["thinking"]?["type"], request["output_config"]?["effort"], request["reasoning_effort"] }
            .OfType<JsonNode>().Select(said => said.GetValue<string>()));
}
