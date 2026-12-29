using System.Diagnostics;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting.ChatProgram;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Models;

/// <summary>
/// The chat as a real process having its model ready before anybody comes. The model's server is a stand-in on this
/// computer, and no key is anybody's.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class ModelWarmingTests
{
    private ChatProgram _chat = null!;

    /// <summary>The program, in an empty folder of the test's own.</summary>
    [SetUp]
    public void MakeTheProgramReady() => _chat = new ChatProgram();

    /// <summary>The folder goes once the test is done.</summary>
    [TearDown]
    public void RemoveItsFolder() => _chat.Dispose();

    /// <summary>
    /// The chat on the model on this computer has it loaded as it opens, with nothing typed: one request, with no
    /// message, that keeps it five minutes, and nothing of it on the screen.
    /// </summary>
    [Test]
    public async Task AChatOnTheModelAtHome_HasItLoadedAsItOpens()
    {
        await using var eye = await PretendEye.StartAsync();
        using var model = new ModelStandIn();
        var start = await OnAsync("ollama", model.Address);

        var written = await RunToItsEndAsync(start, exitCode: 0, _ => UntilAsync(() => model.Bodies.Count > 0));

        Assert.Multiple(() =>
        {
            Assert.That(model.Asked, Is.EqualTo(new[] { "/api/chat" }), _chat.ReadLog());
            Assert.That(model.Bodies, Has.All.Contains("\"messages\":[]").And.All.Contains("\"keep_alive\":\"300s\""));
            Assert.That(written, Does.Not.Contain("Hello.").And.Not.Contain("get ready"));
            Assert.That(_chat.ReadLog(), Does.Not.Contain("couldn't be asked to get ready"));
        });
    }

    /// <summary>A model server that isn't on costs the chat nothing: a line in the log, none on the screen.</summary>
    [Test]
    public async Task AModelServerThatIsNotOn_IsALineInTheLog()
    {
        await using var eye = await PretendEye.StartAsync();
        string nobody;
        using (var gone = new ModelStandIn())
            nobody = gone.Address;
        var start = await OnAsync("ollama", nobody);

        var written = await RunToItsEndAsync(start, exitCode: 0,
            _ => UntilAsync(() => _chat.ReadLog().Contains("get ready", StringComparison.Ordinal)));

        Assert.Multiple(() =>
        {
            Assert.That(_chat.ReadLog(), Does.Contain("The model couldn't be asked to get ready"));
            Assert.That(written, Does.Not.Contain("get ready"));
        });
    }

    /// <summary>A model whose profile says nothing of it, as Anthropic's, is asked nothing as the chat opens.</summary>
    [Test]
    public async Task AChatOnAPaidModel_AsksNothingAsItOpens()
    {
        await using var eye = await PretendEye.StartAsync();
        using var model = new ModelStandIn();
        var start = await OnAsync("anthropic", model.Address);
        start.Environment[KeyVariable] = StandInKey;

        await RunToItsEndAsync(start, exitCode: 0, _ => Task.Delay(TimeSpan.FromSeconds(3)));

        Assert.That(model.Asked, Is.Empty);
    }

    /// <summary>Waits until this is so, and no longer than a chat may take to ask.</summary>
    private static async Task UntilAsync(Func<bool> isSo)
    {
        using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        while (!isSo() && !patience.IsCancellationRequested)
            await Task.Delay(TimeSpan.FromMilliseconds(50), CancellationToken.None);
    }

    /// <summary>The chat, not one question, on this profile at this address, with the Eye's tools accepted.</summary>
    private async Task<ProcessStartInfo> OnAsync(string profile, string address)
    {
        var start = _chat.Prepare();
        start.Environment.Remove(EyeAddressVariable);
        start.Environment[EyeTools.MovingHashSetting.Replace(":", "__")] = await HashOfAsync(hasNoMotors: false);
        start.Environment["Llm__Profile"] = profile;
        start.Environment[$"Llm__Profiles__{profile}__Endpoint"] = address;
        return start;
    }
}
