using System.Diagnostics;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting.ChatProgram;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Models;

/// <summary>
/// The chat as a real process, on a model of each provider the program has. Each model's server is a stand-in on this
/// computer, and no key is anybody's.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class ModelProvidersTests
{
    /// <summary>The one question each chat is asked.</summary>
    private const string Question = "Say hello.";

    private ChatProgram _chat = null!;

    /// <summary>The program, in an empty folder of the test's own.</summary>
    [SetUp]
    public void MakeTheProgramReady() => _chat = new ChatProgram();

    /// <summary>The folder goes once the test is done.</summary>
    [TearDown]
    public void RemoveItsFolder() => _chat.Dispose();

    /// <summary>
    /// The chat starts on the profile chosen and asks that profile's address, under its own key alone. Another
    /// profile of the settings needs no key for it.
    /// </summary>
    [TestCase("anthropic", "anthropic", "", "/v1/messages", StandInKey)]
    [TestCase("ollama", "ollama", "", "/api/chat", "")]
    [TestCase("mine", "openai-compatible", "/v1", "/v1/chat/completions", "Bearer none")]
    public async Task EachProvidersChat_AsksItsProfilesAddress(string profile, string provider, string under,
        string path, string key)
    {
        await using var eye = await PretendEye.StartAsync();
        using var model = new ModelStandIn();
        var start = await OnAsync(profile, provider, $"{model.Address}{under}");
        if (profile == "anthropic") start.Environment[KeyVariable] = StandInKey;
        start.ArgumentList.Add(Question);

        var written = await RunToItsEndAsync(start, exitCode: 0);

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain("Hello."), _chat.ReadLog());
            Assert.That(model.Asked, Is.Not.Empty.And.All.EqualTo(path));
            Assert.That(model.Keys, Is.All.EqualTo(key));
        });
    }

    /// <summary>
    /// Hiding the model's thoughts changes nothing else of what each way is sent: with no thinking asked, Ollama is
    /// told not to think and OpenAI's way says nothing of it; asked to think, each still says how hard.
    /// </summary>
    [TestCase("ollama", "ollama", "", "", "\"think\":false")]
    [TestCase("ollama", "ollama", "", "low", "\"think\":\"low\"")]
    [TestCase("mine", "openai-compatible", "/v1", "low", "\"reasoning_effort\":\"low\"")]
    public async Task TheRequest_SaysHowHardToThink(string profile, string provider, string under, string thinking,
        string said)
    {
        await using var eye = await PretendEye.StartAsync();
        using var model = new ModelStandIn();
        var start = await OnAsync(profile, provider, $"{model.Address}{under}");
        start.Environment[$"Llm__Profiles__{profile}__Thinking"] = thinking;
        start.ArgumentList.Add(Question);

        await RunToItsEndAsync(start, exitCode: 0);

        Assert.That(model.Bodies, Is.Not.Empty.And.All.Contains(said));
    }

    /// <summary>
    /// A movement has a model asked whether or not anybody priced it. Of one nobody did, the start says that its cost
    /// can't be counted.
    /// </summary>
    [TestCase("claude-haiku-5-5", false)]
    [TestCase("a-model-nobody-priced", true)]
    public async Task AMovement_IsAskedOfAModelWithoutAPriceToo(string name, bool isSaid)
    {
        // In an alert, since a model is asked only about a photo, and this Eye gives one.
        await using var eye = await StartInAnAlertAsync();
        using var model = new ModelStandIn();
        var start = await OnAsync("anthropic", "anthropic", model.Address);
        start.Environment[KeyVariable] = StandInKey;
        start.Environment["Llm__Profiles__anthropic__Model"] = name;
        start.Environment["Pictures__LookByThemselves"] = "true";
        start.Environment["Pictures__GoToTheAi"] = "true";

        var written = await RunToItsEndAsync(start, exitCode: 0, async _ =>
        {
            // Long enough for the chat to listen and, after the movement, for a turn to reach the model.
            await Task.Delay(TimeSpan.FromSeconds(2));
            eye.Presence.Sense(Reading(someone: true));
            await Task.Delay(TimeSpan.FromSeconds(5));
        });

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain("I'm watching. Your Eye is on."));
            Assert.That(written.Contains($"I can't count what {name} costs"), Is.EqualTo(isSaid));
            Assert.That(model.Asked, Is.Not.Empty, written);
        });
    }

    /// <summary>
    /// Prices from an address say too whether the model's cost can be counted, and no other line speaks of them.
    /// </summary>
    [TestCase("claude-haiku-5-5", false)]
    [TestCase("another-model", true)]
    public async Task PricesFromAnAddress_SayWhetherItsCostIsCounted(string priced, bool isSaid)
    {
        await using var eye = await PretendEye.StartAsync();
        using var model = new ModelStandIn { Prices = ModelStandIn.TableOf(priced) };
        var start = await OnAsync("anthropic", "anthropic", model.Address);
        start.Environment[KeyVariable] = StandInKey;
        start.Environment["Agent__PricesUrl"] = $"{model.Address}/prices.json";
        start.Environment["Pictures__LookByThemselves"] = "true";
        start.Environment["Pictures__GoToTheAi"] = "true";

        var written = await RunToItsEndAsync(start, exitCode: 0);

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain("I'm watching. Your Eye is on."));
            Assert.That(written.Contains("I can't count what claude-haiku-5-5 costs"), Is.EqualTo(isSaid));
            Assert.That(written, Does.Not.Contain("prices"));
        });
    }

    /// <summary>The thoughts a model sends beside its answer are never shown, in either way of sending them.</summary>
    [TestCase("ollama", "ollama", "")]
    [TestCase("mine", "openai-compatible", "/v1")]
    public async Task AModelsThoughts_AreNotShown(string profile, string provider, string under)
    {
        await using var eye = await PretendEye.StartAsync();
        using var model = new ModelStandIn { Thought = "marker-thought" };
        var start = await OnAsync(profile, provider, $"{model.Address}{under}");
        start.ArgumentList.Add(Question);

        var written = await RunToItsEndAsync(start, exitCode: 0);

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain("Hello."));
            Assert.That(written, Does.Not.Contain("marker-thought"));
        });
    }

    /// <summary>A model on this computer is asked straight, whichever proxy the computer uses for the rest.</summary>
    [TestCase("anthropic", "anthropic", "")]
    [TestCase("ollama", "ollama", "")]
    [TestCase("mine", "openai-compatible", "/v1")]
    public async Task AModelOnThisComputer_IsAskedStraight(string profile, string provider, string under)
    {
        await using var eye = await PretendEye.StartAsync();
        using var model = new ModelStandIn();
        using var proxy = new ProxyStandIn();
        var start = await OnAsync(profile, provider, $"{model.Address}{under}");
        start.Environment[KeyVariable] = StandInKey;
        start.Environment[$"Llm__Profiles__{profile}__MaxRetries"] = "0";
        start.Environment.Remove("NO_PROXY");
        start.Environment["HTTP_PROXY"] = proxy.Address;
        start.Environment["HTTPS_PROXY"] = proxy.Address;
        start.ArgumentList.Add(Question);

        await RunToItsEndAsync(start, exitCode: 0);

        Assert.Multiple(() =>
        {
            Assert.That(proxy.Callers, Is.Zero);
            Assert.That(model.Asked, Is.Not.Empty);
        });
    }

    /// <summary>
    /// A model's server that refuses the key and repeats it leaves the person the plain sentence and a run that failed.
    /// Neither its words nor the key is on the screen, in the error stream or in the log.
    /// </summary>
    [Test]
    public async Task AServersWordsOnTheKey_ShowItNowhere()
    {
        await using var eye = await PretendEye.StartAsync();
        using var model = new ModelStandIn { Refusal = "marker-key is no key here" };
        var start = await OnAsync("mine", "openai-compatible", $"{model.Address}/v1");
        start.Environment["Llm__Profiles__mine__ApiKey"] = "marker-key";
        start.ArgumentList.Add(Question);

        var written = await RunToItsEndAsync(start, exitCode: 1);

        Assert.Multiple(() =>
        {
            Assert.That(model.Keys, Is.Not.Empty.And.All.EqualTo("Bearer marker-key"));
            Assert.That(written, Does.Contain("I couldn't reach my AI, so I can't answer now."));
            Assert.That(written, Does.Not.Contain("is no key here"));
            // Only a failure that held the key is made into one of this kind alone, so the words did come in.
            Assert.That(_chat.ReadLog(), Does.Contain("no answer from the AI (HttpRequestException)"));
            Assert.That($"{written}{_chat.ReadLog()}".Contains("marker-key"), Is.False);
        });
    }

    /// <summary>A provider the program hasn't got is said in words, with the ones it has.</summary>
    [Test]
    public async Task AProviderTheProgramHasNot_IsSaidInWords()
    {
        var start = _chat.Prepare();
        start.Environment[KeyVariable] = StandInKey;
        start.Environment["Llm__Profiles__anthropic__Provider"] = "acme";

        var written = await RunToItsStopAsync(start);

        Assert.That(written, Does.Contain(
            "This program can't talk to acme. It can talk to anthropic, ollama, openai-compatible."));
    }

    /// <summary>A model that speaks OpenAI's way has no address of its own, so a missing one is named.</summary>
    [Test]
    public async Task WithNoAddressForOpenAisWay_TheSettingIsNamed()
    {
        var start = _chat.Prepare();
        start.Environment["Llm__Profiles__anthropic__Provider"] = "openai-compatible";
        start.Environment["Llm__Profiles__anthropic__Endpoint"] = "";

        var written = await RunToItsStopAsync(start);

        Assert.That(written, Does.Contain("Llm:Profiles:anthropic:Endpoint is missing or blank"));
    }

    /// <summary>A word for what a model sees that is none of the three stops the start, naming its setting.</summary>
    [Test]
    public async Task AWordForSightNobodyKnows_StopsTheStart()
    {
        var start = _chat.Prepare();
        start.Environment[KeyVariable] = StandInKey;
        start.Environment["ModelPictures__ollama__CanSee"] = "maybe";

        var written = await RunToItsStopAsync(start);

        Assert.That(written, Does.Contain(
            "ModelPictures:ollama:CanSee can't be read. It is yes, no or untried."));
    }

    /// <summary>
    /// What stands in an address beside its host, and the key, are in no line of the start.
    /// </summary>
    [Test]
    public async Task TheStart_SaysNoPathAndNoKey()
    {
        await using var eye = await PretendEye.StartAsync();
        var start = await OnAsync("anthropic", "anthropic", "http://127.0.0.1:9/marker-path");
        start.Environment[KeyVariable] = "marker-key";
        start.Environment["Pictures__GoToTheAi"] = "true";
        // With photos kept here the start names no address at all.
        start.Environment["Pictures__StayHere"] = "false";

        var written = await RunToItsEndAsync(start, exitCode: 0);

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain("Photos go to claude-haiku-5-5 on this computer."));
            Assert.That(written, Does.Not.Contain("marker-"));
        });
    }

    /// <summary>The program on this profile, at this address, with the Eye's tools accepted.</summary>
    private async Task<ProcessStartInfo> OnAsync(string profile, string provider, string address)
    {
        var start = _chat.Prepare();
        start.Environment.Remove(EyeAddressVariable);
        start.Environment[EyeTools.MovingHashSetting.Replace(":", "__")] = await HashOfAsync(hasNoMotors: false);
        start.Environment["Llm__Profile"] = profile;
        start.Environment[$"Llm__Profiles__{profile}__Provider"] = provider;
        start.Environment[$"Llm__Profiles__{profile}__Endpoint"] = address;
        if (profile != "mine") return start;

        start.Environment["Llm__Profiles__mine__Model"] = "a-model";
        start.Environment["Llm__Profiles__mine__Alias"] = "mine";
        return start;
    }
}
