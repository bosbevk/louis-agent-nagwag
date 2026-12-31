using System.Diagnostics;
using System.Text.Json.Nodes;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Models;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.AwakeStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting.ChatProgram;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Thinking;

/// <summary>
/// The program as each of the three Haiku icons starts it. A woken Haiku thinks a little about the scene, a question
/// somebody types gets the thought its profile asks for, and a look by itself gets none, whichever model looks.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class IconEffortTests
{
    /// <summary>The tool that ends a turn of the AI that is woken, which no other request offers.</summary>
    private const string Ending = "\"Conclude\"";

    private const string Question = "Say hello.";

    /// <summary>Each request carries its own effort, and the woken one the JSON scene and room to think.</summary>
    [TestCase("haiku-haiku.json", "anthropic")]
    [TestCase("haiku-sonnet.json", "sonnet")]
    [TestCase("haiku-gemma.json", "gemma")]
    public async Task EachRequest_CarriesItsOwnEffort(string icon, string looking)
    {
        await using var eye = await StartInAnAlertAsync();
        using var haiku = new ModelStandIn { Words = OneMan() };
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

    /// <summary>The program with this icon's file, every model it names at a server of the test's.</summary>
    private static async Task<ProcessStartInfo> PrepareAsync(ChatProgram program, string icon, ModelStandIn haiku,
        ModelStandIn other)
    {
        var start = program.PrepareForTheEye(("Llm:Profiles:anthropic:Endpoint", haiku.Address),
            ("Llm:Profiles:sonnet:Endpoint", other.Address), ("Llm:Profiles:sonnet:ApiKey", StandInKey),
            ("Llm:Profiles:gemma:Endpoint", $"{other.Address}/v1"),
            (EyeTools.MovingHashSetting, await HashOfAsync(hasNoMotors: false)),
            ("Pictures:GoToTheAi", "true"), ("Pictures:LookByThemselves", "true"));
        start.ArgumentList.Add("--settings");
        start.ArgumentList.Add(icon);
        return start;
    }

    private static bool IsWoken(string body) => body.Contains(Ending, StringComparison.Ordinal);

    private static bool IsTyped(string body) => !IsWoken(body) && body.Contains(Question, StringComparison.Ordinal);

    private static bool HoldsAPicture(string body) => body.Contains("image", StringComparison.Ordinal);

    private static JsonNode Read(string body) => JsonNode.Parse(body)!;

    /// <summary>All a request says of thinking, in Anthropic's way or in OpenAI's.</summary>
    private static string EffortOf(JsonNode request) => string.Join(' ',
        new[] { request["thinking"]?["type"], request["output_config"]?["effort"], request["reasoning_effort"] }
            .OfType<JsonNode>().Select(said => said.GetValue<string>()));
}
