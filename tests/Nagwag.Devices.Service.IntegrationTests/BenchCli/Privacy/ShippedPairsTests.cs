using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Testing.Pictures.Leaks;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Models;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.AwakeStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting.ChatProgram;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Thinking.IconProgram;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Privacy;

/// <summary>
/// The program as it ships, with each pair's settings file: a photo never leaves for a model elsewhere. No model is a
/// real one.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class ShippedPairsTests
{
    /// <summary>An address that is nobody's, and not on this computer.</summary>
    private const string Elsewhere = "https://models.invalid";

    /// <summary>
    /// With a Looking agent elsewhere the program stops at the start, in words that name the setting and the profile.
    /// Nothing answers at the Eye's address, and it ends before it says so.
    /// </summary>
    [TestCase(null, "anthropic")]
    [TestCase("haiku-haiku.json", "anthropic")]
    [TestCase("haiku-sonnet.json", "sonnet")]
    [TestCase("gemma-haiku.json", "anthropic")]
    public async Task ALookingAgentElsewhere_StopsTheStart_BeforeTheEyeIsAsked(string? file, string looking)
    {
        using var program = new ChatProgram();
        var start = program.Prepare();
        start.Environment.Remove("Pictures__GoToTheAi");
        foreach (var profile in new[] { "anthropic", "sonnet" })
        {
            start.Environment[$"Llm__Profiles__{profile}__Endpoint"] = Elsewhere;
            start.Environment[$"Llm__Profiles__{profile}__ApiKey"] = StandInKey;
        }

        if (file is not null)
        {
            start.ArgumentList.Add("--settings");
            start.ArgumentList.Add(file);
        }

        var written = await RunToItsStopAsync(start);

        Assert.That(written, Does.Contain(
            $"{PictureConsent.StayHere} keeps your photos on this PC, but the Looking agent runs on {looking},"));
        Assert.That(written, Does.Not.Contain("Your Eye isn't on."));
    }

    /// <summary>
    /// With Haiku as the Manager and Gemma that looks, a movement and a question send Haiku words alone, and the same
    /// search finds the photo at Gemma.
    /// </summary>
    [Test]
    public async Task HaikuAsManager_GetsNoPicture()
    {
        await using var eye = await StartInAnAlertAsync();
        using var haiku = new ModelStandIn();
        using var gemma = new ModelStandIn
        {
            Words = OneMan(),
            Running = "gemma-4-e4b"
        };
        using var program = new ChatProgram();

        var written = await RunToItsEndAsync(await PrepareAsync(program, "haiku-gemma.json", haiku, gemma),
            exitCode: 0, async typing =>
            {
                await PassAsksAsync(eye, 2);
                eye.Presence.Sense(Reading(someone: true));
                await UntilAsync(() => haiku.Bodies.Any(IsWoken), "A wake", program.ReadLog);
                await typing.WriteLineAsync(Question);
                await typing.FlushAsync();
                await UntilAsync(() => haiku.Bodies.Any(IsTyped), "The question at Haiku", program.ReadLog);
            });

        var search = new LeakSearch(Picture, program.Folder);
        Assert.Multiple(() =>
        {
            Assert.That(haiku.Bodies.SelectMany(search.FindIn), Is.Empty);
            Assert.That(gemma.Bodies.SelectMany(search.FindIn).Select(found => found.Leak),
                Does.Contain(PhotoLeak.PictureBytes), "the same search finds it where it went");
            Assert.That(written, Does.Contain("Photos are kept local."));
        });
    }
}
