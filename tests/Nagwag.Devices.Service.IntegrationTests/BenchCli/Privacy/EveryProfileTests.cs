using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Testing.Pictures.Leaks;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Models;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.AwakeStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting.ChatProgram;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Privacy;

/// <summary>
/// The program itself, with a local Looking agent and each shipped profile in turn as Manager agent, every one at a
/// server of its own. A photo reaches the local model alone, and a profile no agent uses is asked nothing.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class EveryProfileTests
{
    /// <summary>The Looking agent's profile, which no shipped one is called.</summary>
    private const string Local = "local-looker";

    /// <summary>The heading of the instructions of the AI that is woken, which no other request holds.</summary>
    private const string Watchman = "The night watchman of the louis-agent Eye";

    /// <summary>The profiles the program ships with, read from its file, so a new one is tested by itself.</summary>
    private static IEnumerable<string> Shipped =>
        Committed.GetSection("Llm:Profiles").GetChildren().Select(profile => profile.Key);

    /// <summary>After a movement and a question no shipped profile was sent anything of the photo.</summary>
    [Test]
    public async Task AsManager_AProfileGetsNoPhoto_AndTheOthersNothing(
        [ValueSource(nameof(Shipped))] string manager, [Values] bool localRefuses)
    {
        await using var eye = await StartInAnAlertAsync();
        using var local = new ModelStandIn
        {
            Words = OneMan(),
            Refusal = localRefuses ? "Not today." : ""
        };
        using var program = new ChatProgram();
        var servers = Shipped.ToDictionary(profile => profile,
            profile => new ModelStandIn { Running = SettingOf(profile, "Model") });
        try
        {
            var start = await PrepareAsync(program, manager, local, servers);
            var asked = servers[manager];

            var written = await RunToItsEndAsync(start, exitCode: 0, async typing =>
            {
                await Task.Delay(TimeSpan.FromSeconds(2));
                eye.Presence.Sense(Reading(someone: true));
                await UntilAsync(() => local.Bodies.Count > 0, "A look");
                // A look that was refused brings the watchman nothing to tell of.
                if (!localRefuses)
                    await UntilAsync(() => asked.Bodies.Any(Holds(Watchman)), "A wake", program.ReadLog);
                await typing.WriteLineAsync("Say hello.");
                await UntilAsync(() => asked.Bodies.Any(Holds("Say hello.")), "An answer");
            });

            var search = new LeakSearch(Picture, program.Folder);
            Assert.Multiple(() =>
            {
                Assert.That(asked.Bodies.SelectMany(search.FindIn), Is.Empty, written);
                Assert.That(local.Bodies.SelectMany(search.FindIn).Select(found => found.Leak),
                    Does.Contain(PhotoLeak.PictureBytes), "the same search finds it where it went");
                foreach (var (profile, server) in servers.Where(one => one.Key != manager))
                    Assert.That(server.Asked, Is.Empty, profile);
            });
        }
        finally
        {
            foreach (var server in servers.Values) server.Dispose();
        }
    }

    /// <summary>The program with this Manager agent, each profile at its own server, which looks by itself.</summary>
    private static async Task<ProcessStartInfo> PrepareAsync(ChatProgram program, string manager, ModelStandIn local,
        Dictionary<string, ModelStandIn> servers)
    {
        var start = program.Prepare();
        start.Environment.Remove(EyeAddressVariable);
        start.Environment[EyeTools.MovingHashSetting.Replace(":", "__")] = await HashOfAsync(hasNoMotors: false);
        foreach (var (profile, server) in servers)
        {
            var provider = SettingOf(profile, "Provider");
            start.Environment[$"Llm__Profiles__{profile}__Endpoint"] = AddressOf(server, provider);
            if (provider == "anthropic") start.Environment[$"Llm__Profiles__{profile}__ApiKey"] = StandInKey;
        }

        start.Environment[$"Llm__Profiles__{Local}__Provider"] = "openai-compatible";
        start.Environment[$"Llm__Profiles__{Local}__Model"] = "a-local-model";
        start.Environment[$"Llm__Profiles__{Local}__Alias"] = Local;
        start.Environment[$"Llm__Profiles__{Local}__Endpoint"] = AddressOf(local, "openai-compatible");
        start.Environment[$"ModelPictures__{Local}__CanSee"] = "yes";
        start.Environment["Agents__LookingAgent__Profile"] = Local;
        start.Environment["Agents__ManagerAgent__Profile"] = manager;
        start.Environment["Pictures__GoToTheAi"] = "true";
        start.Environment["Pictures__LookByThemselves"] = "true";
        return start;
    }

    /// <summary>Where a provider's client is told to find this server.</summary>
    private static string AddressOf(ModelStandIn server, string provider) =>
        provider == "openai-compatible" ? $"{server.Address}/v1" : server.Address;

    /// <summary>What the shipped file says of a profile.</summary>
    private static string SettingOf(string profile, string setting) =>
        Committed[$"Llm:Profiles:{profile}:{setting}"]!;

    /// <summary>Whether a body holds these words.</summary>
    private static Func<string, bool> Holds(string words) => body => body.Contains(words, StringComparison.Ordinal);
}
