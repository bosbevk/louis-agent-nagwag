using LouisAgent.Core.Config.Settings;
using LouisAgent.Core.Pricing.Prices;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Models;
using Nagwag.Bench.Cli.Starting.Sections.Agents;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Settings;

/// <summary>
/// The five small settings files, one for each pair of models. Each is named for the Manager agent's model and then the
/// Looking agent's, and holds those two choices and whether photos stay on this computer.
/// </summary>
public sealed class PairFilesTests
{
    /// <summary>Laid over the committed settings, each gives its pair, and the window says which.</summary>
    [TestCase("haiku-sonnet", "anthropic", "sonnet", "claude-haiku-5-5 : claude-sonnet-5-6")]
    [TestCase("haiku-haiku", "anthropic", "anthropic", "claude-haiku-5-5 : claude-haiku-5-5")]
    [TestCase("haiku-gemma", "anthropic", "gemma", "claude-haiku-5-5 : gemma-4-e4b")]
    [TestCase("gemma-haiku", "gemma", "anthropic", "gemma-4-e4b : claude-haiku-5-5")]
    [TestCase("gemma-gemma", "gemma", "gemma", "gemma-4-e4b : gemma-4-e4b")]
    public void EachFile_GivesItsPair(string file, string manager, string looking, string pair)
    {
        // Other models chosen in the program's own settings, so each file has to name both of its two.
        var theirs = new Dictionary<string, string?>
        {
            ["Agents:ManagerAgent:Profile"] = "ollama",
            ["Agents:LookingAgent:Profile"] = "ollama"
        };
        var settings = new ConfigurationBuilder().AddJsonFile(PathOf("appsettings")).AddInMemoryCollection(theirs)
            .AddJsonFile(PathOf(file)).Build();

        var agents = AgentsOptions.ReadFrom(settings);

        Assert.Multiple(() =>
        {
            Assert.That(agents.Manager.Profile, Is.EqualTo(manager));
            Assert.That(agents.Looking.Profile, Is.EqualTo(looking));
            Assert.That(AgentModels.NameWindow(settings), Is.EqualTo($"{pair} - louis-agent Eye"));
        });
    }

    /// <summary>
    /// Each holds the two profiles, the switch that keeps photos here where the Looking agent runs here, and how hard
    /// a woken Haiku thinks. It holds nothing else, so no key is ever in one.
    /// </summary>
    [TestCase("haiku-sonnet", false)]
    [TestCase("haiku-haiku", false)]
    [TestCase("haiku-gemma", true)]
    [TestCase("gemma-haiku", false)]
    [TestCase("gemma-gemma", true)]
    public void EachFile_HoldsTheTwoProfiles_AndWhetherPhotosStay(string file, bool stays)
    {
        var held = new ConfigurationBuilder().AddJsonFile(PathOf(file)).Build();
        List<string> known = ["Agents:ManagerAgent:Profile", "Agents:LookingAgent:Profile"];
        if (stays) known.Add(PictureConsent.StayHere);
        // Haiku thinks a little when it is woken, and Gemma not at all.
        if (file.StartsWith("haiku", StringComparison.Ordinal)) known.Add("Awake:ManagerThinking");

        Assert.That(held.AsEnumerable().Where(setting => setting.Value is not null).Select(setting => setting.Key),
            Is.EquivalentTo(known));
        Assert.That(held[PictureConsent.StayHere], Is.EqualTo(stays ? "True" : null));
    }

    /// <summary>
    /// With every settings file that ships, and with none, a photo can go only to a model on this computer. Where the
    /// Looking agent runs elsewhere the start stops, with both keys there.
    /// </summary>
    [TestCase(null, "anthropic")]
    [TestCase("haiku-sonnet", "sonnet")]
    [TestCase("haiku-haiku", "anthropic")]
    [TestCase("haiku-gemma", null)]
    [TestCase("gemma-haiku", "anthropic")]
    [TestCase("gemma-gemma", null)]
    public void EachFile_LetsAPhotoGoOnlyToAModelHere(string? file, string? elsewhere)
    {
        var keys = new Dictionary<string, string?>
        {
            ["Llm:Profiles:anthropic:ApiKey"] = "made-up",
            ["Llm:Profiles:sonnet:ApiKey"] = "made-up"
        };
        var builder = new ConfigurationBuilder().AddJsonFile(PathOf("appsettings"));
        if (file is not null) builder.AddJsonFile(PathOf(file));
        var settings = builder.AddInMemoryCollection(keys).Build();

        var why = BenchComposition.FindWhyNoModel(settings);

        var stop = $"Pictures:StayHere keeps your photos on this PC, but the Looking agent runs on {elsewhere},";
        Assert.That(why, elsewhere is null ? Is.Null : Does.StartWith(stop));
        Assert.That(ChosenModel.IsHere(CoreSettingsBinding.From(settings).Llm,
            AgentsOptions.ReadFrom(settings).Looking.Profile), Is.EqualTo(elsewhere is null));
    }

    /// <summary>A pair's file that is added is held to the same, since each one that ships is named above.</summary>
    [Test]
    public void EveryPairsFile_IsHeldToThat()
    {
        var pairs = Directory.GetFiles(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli"), "*-*.json")
            .Select(path => Path.GetFileNameWithoutExtension(path)).Where(name => name != "accepted-eyes");

        Assert.That(pairs, Is.EquivalentTo(new[]
        {
            "haiku-sonnet", "haiku-haiku", "haiku-gemma", "gemma-haiku", "gemma-gemma"
        }));
    }

    /// <summary>
    /// Every pair goes on looking while the Manager agent answers, with the photos of every half second, and no
    /// other pace asks the same camera.
    /// </summary>
    [Test]
    public void EachPair_LooksOnWhileTheManagerAnswers(
        [Values("haiku-sonnet", "haiku-haiku", "haiku-gemma", "gemma-haiku", "gemma-gemma")] string file)
    {
        var settings = new ConfigurationBuilder().AddJsonFile(PathOf("appsettings"))
            .AddJsonFile(PathOf(file)).Build();

        var waking = ChatLimits.ReadFrom(settings).Waking;

        Assert.That((waking.PhotoEvery, waking.FastPhotos), Is.EqualTo((TimeSpan.Zero, true)));
    }

    /// <summary>
    /// Whatever counts over a pair whose photos stay here, a model elsewhere stops the start, which names the setting
    /// and the profile. Turned off, nothing stops it.
    /// </summary>
    [TestCase("Agents:LookingAgent:Profile", "sonnet", "sonnet")]
    [TestCase("Llm:Profiles:gemma:Endpoint", "https://192.0.2.20:8080/v1", "gemma")]
    [TestCase("Llm:Profiles:gemma:Endpoint", "http://loopback:8080/v1", "gemma")]
    [TestCase("Llm:Profiles:gemma:Endpoint", "", "gemma")]
    [TestCase("Llm:Profiles:gemma:Model", "big:cloud", "gemma")]
    [TestCase("Llm:Profiles:gemma:Endpoint", "http://localhost:8080/v1", null)]
    [TestCase("Llm:Profiles:gemma:Endpoint", "http://localhost.:8080/v1", null)]
    [TestCase("Llm:Profiles:gemma:Endpoint", "http://[::1]:8080/v1", null)]
    [TestCase("Pictures:GoToTheAi", "false", null)]
    public void PhotosThatStay_StopAModelElsewhere(string setting, string value, string? named)
    {
        var theirs = new Dictionary<string, string?>
        {
            [setting] = value,
            ["Llm:Profiles:anthropic:ApiKey"] = "made-up"
        };
        var settings = new ConfigurationBuilder().AddJsonFile(PathOf("appsettings")).AddJsonFile(PathOf("haiku-gemma"))
            .AddInMemoryCollection(theirs).Build();

        var why = BenchComposition.FindWhyNoModel(settings);

        var stop = $"Pictures:StayHere keeps your photos on this PC, but the Looking agent runs on {named},";
        Assert.That(why, named is null ? Is.Null : Does.StartWith(stop));
    }

    /// <summary>
    /// The local model's photos stay on this computer and cost nothing, and its looks and packets are small.
    /// </summary>
    [Test]
    public void TheLocalModel_IsOnThisComputer_FreeAndAskedLittle()
    {
        var settings = new ConfigurationBuilder().AddJsonFile(PathOf("appsettings"))
            .AddJsonFile(PathOf("gemma-gemma")).Build();

        var looking = AgentModels.From(settings, PriceTable.Load(PathOf("prices"))).Looking;
        var limits = ChatLimits.ReadFrom(settings);

        Assert.Multiple(() =>
        {
            Assert.That(looking.Where, Is.EqualTo("on this computer"));
            Assert.That(looking.HasPrice, Is.True);
            Assert.That(limits.Reading.LookSide, Is.EqualTo(800));
            Assert.That(limits.Reading.EarlierSide, Is.EqualTo(576));
            Assert.That(limits.Waking.PacketPhotos, Is.EqualTo(6));
            Assert.That(limits.Waking.PacketAnswerTokens, Is.EqualTo(300));
            Assert.That(settings["ModelServers:gemma:AnswersAtOnce"], Is.EqualTo("2"), "as --parallel has it");
            // Two questions at once, and the helper model's two flags last, so they are easy to leave off.
            Assert.That(settings["ModelServers:gemma:StartWith"], Does.Contain(" --ctx-size 32768 ")
                .And.Contain(" --parallel 2 ").And.Contain(" --reasoning off ")
                .And.EndsWith(" --jinja --spec-type draft-mtp --spec-draft-n-max 2"));
        });
    }

    /// <summary>A file the program is committed with.</summary>
    private static string PathOf(string file) => RepositoryFolder.PathOf($"src/Nagwag.Bench.Cli/{file}.json");
}
