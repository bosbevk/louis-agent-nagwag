using System.Globalization;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Models;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting.ChatProgram;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;

/// <summary>
/// The program started as the five desktop icons start it, with one settings file of a pair, and the local model's
/// server running or not. No model is a real one.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class PairStartTests
{
    private ChatProgram _chat = null!;

    [SetUp]
    public void MakeTheProgram() => _chat = new ChatProgram();

    [TearDown]
    public void RemoveIt() => _chat.Dispose();

    /// <summary>
    /// The local model talks, asked under its own name, and the start needs no key at all. A newer server has that name
    /// among its aliases, and one whose aliases say nothing is known by its id.
    /// </summary>
    [TestCase("gemma-4-e4b", "")]
    [TestCase("gemma-4-e4b", "null")]
    [TestCase("gemma-4-e4b", "7")]
    [TestCase("ggml-org/gemma-4-E4B-it-GGUF:Q4_0", "[null, 7, \"gemma-4-e4b\"]")]
    public async Task APairsFile_ChoosesTheModels(string running, string aliases)
    {
        await using var eye = await PretendEye.StartAsync();
        using var gemma = new ModelStandIn { Running = running, Aliases = aliases };
        var start = _chat.PrepareForTheEye(("Llm:Profiles:gemma:Endpoint", $"{gemma.Address}/v1"));
        start.Environment.Remove(KeyVariable);
        foreach (var argument in new[] { "--settings", "gemma-gemma.json", "Say hello." })
            start.ArgumentList.Add(argument);

        var written = await RunToItsEndAsync(start, exitCode: 0);

        Assert.That(written, Does.Contain("Hello."));
        // The first thing asked of it is which model it runs, with nothing in it.
        Assert.That(gemma.Asked[0], Is.EqualTo("/v1/models"));
        Assert.That(gemma.Bodies.Skip(1), Is.Not.Empty.And.All.Contains("\"model\":\"gemma-4-e4b\""));
    }

    /// <summary>A profile set elsewhere wins over the pair's, and then no photo leaves: the start stops.</summary>
    [Test]
    public async Task ACloudModelOverThePair_StopsTheStart_WherePhotosStay()
    {
        var start = _chat.Prepare();
        start.Environment["Agents__LookingAgent__Profile"] = "sonnet";
        start.Environment["Pictures__GoToTheAi"] = "true";
        start.ArgumentList.Add("--settings");
        start.ArgumentList.Add("gemma-gemma.json");

        Assert.That(await RunToItsEndAsync(start, exitCode: 1),
            Does.Contain("Pictures:StayHere keeps your photos on this PC, but the Looking agent runs on sonnet,"));
    }

    /// <summary>
    /// With no server at its address, another model there, or one that doesn't say, the start names what it can and
    /// shows how to start the right one. Nothing but that is asked of the server.
    /// </summary>
    [TestCase(null, "", "The model gemma-4-e4b isn't running: nothing answers at {0}")]
    [TestCase("qwen3-vl-4b", "", "The server at {0} runs qwen3-vl-4b, and these settings ask for gemma-4-e4b.")]
    [TestCase("qwen3-vl-4b", "[\"gemma-4-e4b-it\"]",
        "The server at {0} runs qwen3-vl-4b, and these settings ask for gemma-4-e4b.")]
    [TestCase("", "", "Something answers at {0}, but it doesn't say that it runs gemma-4-e4b.")]
    public async Task TheWrongLocalModel_StopsTheStart_WithHowToStartTheRightOne(string? running, string aliases,
        string said)
    {
        using var server = running is null ? null : new ModelStandIn { Running = running, Aliases = aliases };
        var start = _chat.Prepare();
        var address = new Uri(server?.Address ?? start.Environment[EyeAddressVariable]!).Authority;
        start.Environment["Llm__Profiles__gemma__Endpoint"] = $"http://{address}/v1";
        start.Environment["ModelServers__gemma__StartWith"] = "my-server --port 1";
        start.ArgumentList.Add("--settings");
        start.ArgumentList.Add("gemma-gemma.json");

        var written = await RunToItsEndAsync(start, exitCode: 1);

        Assert.That(written, Does.Contain(string.Format(CultureInfo.InvariantCulture, said, address)));
        Assert.That(written, Does.Contain("  my-server --port 1"));
        Assert.That(server?.Asked ?? ["/v1/models"], Is.EqualTo(new[] { "/v1/models" }));
    }

    /// <summary>A file nobody has, or no name at all, stops the start in plain words.</summary>
    [TestCase("gone.json", "There is no settings file")]
    [TestCase(null, "Write the name of one settings file after --settings")]
    public async Task AFileThatCantBeUsed_StopsTheStart(string? file, string said)
    {
        var start = _chat.Prepare();
        start.ArgumentList.Add("--settings");
        if (file is not null) start.ArgumentList.Add(file);

        Assert.That(await RunToItsEndAsync(start, exitCode: 1), Does.Contain(said));
    }
}
