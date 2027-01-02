using LouisAgent.Core.Config;
using LouisAgent.Core.Config.Limits;
using LouisAgent.Core.Config.Settings;
using LouisAgent.Core.Pricing.Prices;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Models;
using Nagwag.Bench.Cli.Starting.Sections.Agents;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Marks.Scales;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Doing.Asking;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Starting.Models;

/// <summary>
/// What the program says of the model the settings choose: where it runs, told from its address, what it sees and
/// whether its price is known.
/// </summary>
public sealed class ChosenModelTests
{
    /// <summary>The committed prices.</summary>
    private static readonly PriceTable Prices =
        PriceTable.Load(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/prices.json"));

    /// <summary>The model the photos go to by these settings, which is the chat's own where nobody chose.</summary>
    private static ChosenModel LookingOf(IConfiguration settings, PriceTable? prices) =>
        AgentModels.From(settings, prices).Looking;

    /// <summary>Where a model runs is told from its address, whoever's way it speaks.</summary>
    [TestCase("anthropic", "a-model", "https://api.anthropic.com", "at Anthropic")]
    [TestCase("anthropic", "a-model", "https://models.example:8443/v1", "at models.example")]
    [TestCase("openai-compatible", "a-model", "https://api.anthropic.com/v1", "at Anthropic")]
    [TestCase("ollama", "a-model", "https://ollama.com", "in Ollama's cloud")]
    [TestCase("openai-compatible", "a-model", "https://ollama.com/v1", "in Ollama's cloud")]
    [TestCase("ollama", "gpt-oss:120b-cloud", "http://127.0.0.1:11434", "in Ollama's cloud")]
    [TestCase("openai-compatible", "gpt-oss:120b-cloud", "http://127.0.0.1:11434/v1", "in Ollama's cloud")]
    [TestCase("anthropic", "a-model:cloud", "http://127.0.0.1:11434", "in Ollama's cloud")]
    [TestCase("openai-compatible", "a-cloud", "http://127.0.0.1:1234/v1", "on this computer")]
    [TestCase("ollama", "a-model", "http://192.0.2.20:11434", "at 192.0.2.20, and the way there isn't protected")]
    [TestCase("ollama", "a-model:cloud", "http://192.0.2.20:11434",
        "in Ollama's cloud, and the way there isn't protected")]
    [TestCase("ollama", "a-model", "http://127.0.0.1:11434", "on this computer")]
    [TestCase("ollama", "a-model", "http://localhost.:11434/v1", "on this computer")]
    [TestCase("anthropic", "a-model", "", "at an address your settings don't give")]
    [TestCase("ollama", "a-model", "localhost:11434", "at an address your settings don't give")]
    [TestCase("openai-compatible", "a-model", "https://marker-user:marker-key@models.example/marker-path?marker",
        "at models.example")]
    public void Where_IsToldFromTheAddress(string provider, string name, string address, string where)
    {
        var model = LookingOf(Settings(("Llm:Profiles:anthropic:Provider", provider),
            ("Llm:Profiles:anthropic:Model", name), ("Llm:Profiles:anthropic:Endpoint", address)), Prices);

        Assert.That((model.Name, model.Where), Is.EqualTo((name, where)));
    }

    /// <summary>
    /// What a model sees is the word for its profile. Missing or blank, nobody has tried.
    /// </summary>
    [TestCase("yes", PictureSight.Yes)]
    [TestCase(" No ", PictureSight.No)]
    [TestCase("untried", PictureSight.Untried)]
    [TestCase("", PictureSight.Untried)]
    [TestCase(null, PictureSight.Untried)]
    public void Sight_IsTheProfilesWord(string? word, PictureSight sight)
    {
        var model = LookingOf(Settings(("ModelPictures:anthropic:CanSee", word)), Prices);

        Assert.That(model.Sight, Is.EqualTo(sight));
    }

    /// <summary>A profile with no word of its own is one nobody has tried.</summary>
    [Test]
    public void AProfileOfTheirOwn_IsUntried()
    {
        var model = LookingOf(Settings(("Llm:Profile", "mine"), ("Llm:Profiles:mine:Alias", "mine")), Prices);

        Assert.That(model.Sight, Is.EqualTo(PictureSight.Untried));
    }

    /// <summary>Any other word, a number too, stops the start and names its setting.</summary>
    [TestCase("maybe")]
    [TestCase("1")]
    [TestCase("true")]
    public void AnyOtherWord_StopsTheStart(string word) =>
        Assert.That(() => ModelPictures.RequireReadable(Settings(("ModelPictures:ollama:CanSee", word))),
            Throws.TypeOf<DamagedSettingsException>().With.Message.Contains("ModelPictures:ollama:CanSee"));

    /// <summary>A setting nobody has, under a model, stops the start too.</summary>
    [Test]
    public void ASettingNobodyHas_StopsTheStart() =>
        Assert.That(() => ModelPictures.RequireReadable(Settings(("ModelPictures:ollama:CanSees", "yes"))),
            Throws.TypeOf<DamagedSettingsException>().With.Message.Contains("ModelPictures:ollama:CanSees"));

    /// <summary>
    /// The committed model that gives places has the size it sees whole. The dearer one and the one on this computer
    /// give none, and neither does a profile with no entry, or one that says nothing of it.
    /// </summary>
    [TestCase("anthropic", true)]
    [TestCase("sonnet", false)]
    [TestCase("ollama", false)]
    [TestCase("mine", false)]
    public void Places_AreTheProfilesOwn(string profile, bool gives)
    {
        var settings = Settings(("ModelPictures:mine:CanSee", "yes"));
        ModelPictures.RequireReadable(settings);

        Assert.That(ModelPictures.PlacesOf(settings, profile), Is.EqualTo(gives ? new SeenLimits(2576, 4784) : null));
    }

    /// <summary>
    /// The committed model on this computer is slow over a large photo, so its looks are read smaller. Every other's
    /// go out as they were taken, also when nothing is said of it or a blank is written there. Only a model that runs
    /// here has every photo at that size, never one that is passed on to a cloud.
    /// </summary>
    [TestCase("anthropic", null, false)]
    [TestCase("sonnet", null, false)]
    [TestCase("ollama", 1152, true)]
    [TestCase("gemma", 800, true)]
    [TestCase("mine", null, false)]
    [TestCase("yours", 900, false)]
    public void TheSizeOfALook_IsTheProfilesOwn(string profile, int? side, bool keeps)
    {
        var settings = Settings(("Llm:Profile", profile), ("ModelPictures:mine:LookSide", " "),
            ("ModelPictures:yours:LookSide", "900"), ("Llm:Profiles:mine:Alias", "mine"),
            ("Llm:Profiles:yours:Alias", "yours"), ("Llm:Profiles:yours:Model", "big:cloud"),
            ("Llm:Profiles:yours:Endpoint", "http://127.0.0.1:11434"));
        ModelPictures.RequireReadable(settings);

        var limits = ChatLimits.ReadFrom(settings);

        Assert.That((limits.Reading.LookSide, limits.Reading.KeepsToLookSide), Is.EqualTo((side, keeps)));
        Assert.That(limits.Waking.ReadsEveryPacket, Is.EqualTo(keeps), "reading every packet is free only here");
    }

    /// <summary>
    /// How many photos of a packet a model reads, how long it may answer and how many packets it reads at once are its
    /// profile's own too. The paid ones keep to the collage and the usual room, and read two at once.
    /// </summary>
    [TestCase("anthropic", null, null, 2)]
    [TestCase("sonnet", null, null, 2)]
    [TestCase("gemma", 6, 300, 1)]
    [TestCase("ollama", null, null, 1)]
    [TestCase("yours", 1, 1000, 1)]
    public void WhatIsReadOfAPacket_IsTheProfilesOwn(string profile, int? photos, int? tokens, int atOnce)
    {
        var settings = Settings(("Agents:LookingAgent:Profile", profile), ("ModelPictures:ollama:CanSee", "yes"),
            ("ModelPictures:yours:PacketPhotos", "1"), ("ModelPictures:yours:PacketAnswerTokens", "1000"),
            ("Llm:Profiles:yours:Alias", "yours"));

        var limits = ChatLimits.ReadFrom(settings).Waking;

        Assert.That((limits.PacketPhotos, limits.PacketAnswerTokens, limits.PacketsAtOnce),
            Is.EqualTo((photos, tokens, atOnce)));
    }

    /// <summary>
    /// The model on this computer gets a packet as a film strip, and the others keep what they have. A word that is no
    /// way stops the start.
    /// </summary>
    [Test]
    public void TheWayAPacketGoes_IsTheProfilesOwn()
    {
        var ways = new[] { "anthropic", "sonnet", "ollama", "gemma" }
            .Select(profile => ModelPictures.PacketWayOf(Settings(), profile));
        Assert.That(ways, Is.EqualTo(new DoingWay?[] { null, null, null, DoingWay.FilmStrip }));
        Assert.That(ChatLimits.ReadFrom(Settings(("Agents:LookingAgent:Profile", "gemma"))).Waking.PacketWay,
            Is.EqualTo(DoingWay.FilmStrip));

        var refused = Assert.Throws<DamagedSettingsException>(() =>
            ModelPictures.RequireReadable(Settings(("ModelPictures:gemma:PacketWay", "movie"))));
        Assert.That(refused!.Message, Does.StartWith("ModelPictures:gemma:PacketWay can't be read. It is collage,"));
    }

    /// <summary>
    /// How large the earlier photos of a packet are is the profile's own. Only the model on this computer has a size
    /// there, and a blank leaves them as large as a look's.
    /// </summary>
    [TestCase("anthropic", null)]
    [TestCase("sonnet", null)]
    [TestCase("gemma", 576)]
    [TestCase("ollama", null)]
    [TestCase("yours", 640)]
    [TestCase("blank", null)]
    public void TheSizeOfAPacketsEarlierPhotos_IsTheProfilesOwn(string profile, int? side)
    {
        var settings = Settings(("Agents:LookingAgent:Profile", profile), ("ModelPictures:ollama:CanSee", "yes"),
            ("ModelPictures:yours:PacketEarlierSide", "640"), ("Llm:Profiles:yours:Alias", "yours"),
            ("ModelPictures:blank:PacketEarlierSide", " "), ("Llm:Profiles:blank:Alias", "blank"));
        ModelPictures.RequireReadable(settings);

        Assert.That(ChatLimits.ReadFrom(settings).Reading.EarlierSide, Is.EqualTo(side));
    }

    /// <summary>
    /// A size so small that hardly anybody would be seen in it stops the start, and so does one that is no number. The
    /// numbers for a packet are held to their own ranges.
    /// </summary>
    [TestCase("LookSide", "511", "is outside its range", "from 512 to 2576")]
    [TestCase("LookSide", "2577", "is outside its range", "from 512 to 2576")]
    [TestCase("LookSide", "small", "can't be read", "from 512 to 2576")]
    [TestCase("PacketPhotos", "0", "is outside its range", "from 1 to 6")]
    [TestCase("PacketPhotos", "7", "is outside its range", "from 1 to 6")]
    [TestCase("PacketEarlierSide", "511", "is outside its range", "from 512 to 2576")]
    [TestCase("PacketEarlierSide", "small", "can't be read", "from 512 to 2576")]
    [TestCase("PacketAnswerTokens", "79", "is outside its range", "from 80 to 1000")]
    [TestCase("PacketAnswerTokens", "short", "can't be read", "from 80 to 1000")]
    [TestCase("PacketsAtOnce", "0", "is outside its range", "from 1 to 4")]
    public void ANumberThatIsNone_StopsTheStart(string setting, string value, string why, string range)
    {
        var refused = Assert.Throws<DamagedSettingsException>(() =>
            ModelPictures.RequireReadable(Settings(($"ModelPictures:ollama:{setting}", value))));

        Assert.That(refused!.Message, Does.StartWith($"ModelPictures:ollama:{setting} {why}").And.Contain(range));
    }

    /// <summary>
    /// The Manager agent has every place of its model's server, but one where the same model reads photos too, and
    /// never fewer than one.
    /// </summary>
    [TestCase("gemma", "anthropic", "2", true, 2)]
    [TestCase("gemma", "gemma", "2", true, 1)]
    [TestCase("gemma", "gemma", "2", false, 2)]
    [TestCase("gemma", "gemma", "1", true, 1)]
    [TestCase("gemma", "gemma", "3", true, 2)]
    [TestCase("ollama", "gemma", "2", true, 1)]
    public void TheManagersPlaces_LeaveOneForTheLooking(string manager, string looking, string places, bool looks,
        int expected)
    {
        var settings = Settings(("Agents:ManagerAgent:Profile", manager), ("Agents:LookingAgent:Profile", looking),
            ("ModelServers:gemma:AnswersAtOnce", places));

        Assert.That(ModelServers.FindManagerPlaces(settings, AgentsOptions.ReadFrom(settings), looks),
            Is.EqualTo(expected));
    }

    /// <summary>A server that answers nothing, or more at once than anybody means, stops the start.</summary>
    [TestCase("0")]
    [TestCase("9")]
    [TestCase("two")]
    public void APlaceCountThatIsNone_StopsTheStart(string places) => Assert.That(
        () => ModelServers.RequireReadable(Settings(("ModelServers:gemma:AnswersAtOnce", places))),
        Throws.TypeOf<DamagedSettingsException>().With.Message.Contains("ModelServers:gemma:AnswersAtOnce"));

    /// <summary>A misspelt setting for a local server would never be shown, so it stops the start.</summary>
    [Test]
    public void AStraySettingForAServer_StopsTheStart() => Assert.That(
        () => ModelServers.RequireReadable(Settings(("ModelServers:gemma:StartsWith", "llama"))),
        Throws.TypeOf<DamagedSettingsException>().With.Message.Contains("ModelServers:gemma:StartsWith"));

    /// <summary>
    /// A model that says places in thousandths needs no sizes, and any left there from another do no harm.
    /// </summary>
    [TestCase(null)]
    [TestCase("0")]
    public void Thousandths_NeedNoSizes(string? left)
    {
        var settings = Settings(("ModelPictures:ollama:Places", " Thousandths "),
            ("ModelPictures:ollama:LongestSide", left), ("ModelPictures:ollama:MostTokens", left));
        ModelPictures.RequireReadable(settings);

        Assert.That(ModelPictures.PlacesOf(settings, "ollama"), Is.EqualTo(new Thousandths()));
    }

    /// <summary>
    /// A word nobody knows and a size that is no size stop the start by the setting's name, and never repeat what
    /// stands there.
    /// </summary>
    [TestCase("Places", "yards")]
    [TestCase("LongestSide", "")]
    [TestCase("LongestSide", "wide")]
    [TestCase("LongestSide", "0")]
    [TestCase("MostTokens", "-5")]
    [TestCase("MostTokens", "1.5")]
    public void PlacesThatCantBeRead_StopTheStart(string name, string value)
    {
        var setting = $"ModelPictures:anthropic:{name}";

        var refused = Assert.Throws<DamagedSettingsException>(() =>
            ModelPictures.RequireReadable(Settings((setting, value))));

        Assert.That(refused!.Message, Does.StartWith($"{setting} can't be read."));
        if (value.Length > 1) Assert.That(refused.Message, Does.Not.Contain(value));
    }

    /// <summary>
    /// The committed models have their prices, the one on this computer at nothing. Another has none.
    /// </summary>
    [TestCase("anthropic", true)]
    [TestCase("sonnet", true)]
    [TestCase("ollama", true)]
    [TestCase("mine", false)]
    public void APrice_IsKnown_ForEveryCommittedModel(string profile, bool hasPrice)
    {
        var model = LookingOf(Settings(("Llm:Profile", profile), ("Llm:Profiles:mine:Alias", "mine"),
            ("Llm:Profiles:mine:Model", "a-model-nobody-priced")), Prices);

        Assert.That(model.HasPrice, Is.EqualTo(hasPrice));
    }

    /// <summary>
    /// The free price is the committed local model's alone. A paid model whose name starts as that one's does has no
    /// known price, so it is never counted as free.
    /// </summary>
    [Test]
    public void APaidModel_NamedLikeTheFreeOne_HasNoPrice()
    {
        var paid = LookingOf(Settings(("Llm:Profile", "mine"), ("Llm:Profiles:mine:Alias", "mine"),
            ("Llm:Profiles:mine:Model", "qwen3-max")), Prices);
        var local = Prices.Find(LookingOf(Settings(("Llm:Profile", "ollama")), Prices).Name);

        Assert.Multiple(() =>
        {
            Assert.That(paid.HasPrice, Is.False);
            Assert.That((local?.Input, local?.Output), Is.EqualTo(((decimal?)0m, (decimal?)0m)));
        });
    }

    /// <summary>
    /// With neither an address nor a file there are no prices. Where nobody looked, the model is taken to have one.
    /// </summary>
    [Test]
    public async Task WithNoPricesSet_TheModelHasNone()
    {
        var fromNowhere = await ChosenModel.FindPricesAsync(new AgentOptions(), new HostLimits());

        Assert.Multiple(() =>
        {
            Assert.That(LookingOf(Settings(), fromNowhere).HasPrice, Is.False);
            Assert.That(LookingOf(Settings(), prices: null).HasPrice, Is.True);
        });
    }

    /// <summary>
    /// The profiles beside the first are known by aliases of our own, so a person's profile may take the plain word.
    /// </summary>
    [TestCase("anthropic", "sonnet", "low")]
    [TestCase("ollama", "qwen", "off")]
    public void AProfileOfTheirOwn_MayTakeThePlainWord(string provider, string alias, string thinking) =>
        Assert.That(() => CoreSettingsBinding.From(Settings(("Llm:Profile", "mine"),
            ("Llm:Profiles:mine:Provider", provider), ("Llm:Profiles:mine:Alias", alias),
            ("Llm:Profiles:mine:Thinking", thinking))).Llm.HostProfile().Alias, Is.EqualTo(alias));

    /// <summary>The committed settings with these over them.</summary>
    private static IConfiguration Settings(params IReadOnlyList<(string Setting, string? Value)> changed) =>
        new ConfigurationBuilder()
            .AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"))
            .AddInMemoryCollection(changed.ToDictionary(one => one.Setting, one => one.Value))
            .Build();
}
