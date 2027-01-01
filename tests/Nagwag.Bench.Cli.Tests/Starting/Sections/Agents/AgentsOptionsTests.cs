using LouisAgent.Core.Config;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Models;
using Nagwag.Bench.Cli.Starting.Sections.Agents;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Starting.Sections.Agents;

/// <summary>
/// Which model each of the Eye's two agents runs on and how hard it thinks, by the committed settings with a person's
/// own laid over them, and what stops the start.
/// </summary>
public sealed class AgentsOptionsTests
{
    private const string LookingProfile = "Agents:LookingAgent:Profile";
    private const string LookingEffort = "Agents:LookingAgent:Effort";
    private const string ManagerProfile = "Agents:ManagerAgent:Profile";
    private const string ManagerEffort = "Agents:ManagerAgent:Effort";
    private const string ChatProfile = "Llm:Profile";
    private const string AnthropicKey = "Llm:Profiles:anthropic:ApiKey";
    private const string SonnetKey = "Llm:Profiles:sonnet:ApiKey";

    /// <summary>What stands in for a key; it was never one.</summary>
    private const string MadeUp = "marker-key";

    /// <summary>With nothing chosen both agents run on the chat's own profile, and no effort is set.</summary>
    [TestCase("anthropic")]
    [TestCase("sonnet")]
    public void Blank_IsTheChatsProfile(string profile)
    {
        var settings = Settings((ChatProfile, profile), (LookingProfile, " "), (LookingEffort, "  "));

        var expected = new AgentChoice { Profile = profile };
        Assert.That(AgentsOptions.ReadFrom(settings), Is.EqualTo(new AgentsOptions(expected, expected)));
        var limits = ChatLimits.ReadFrom(settings);
        Assert.That((limits.Reading.Effort, limits.ManagerEffort), Is.EqualTo(((ReasoningEffort?)null,
            (ReasoningEffort?)null)));
    }

    /// <summary>Each agent takes its own model and effort, in any case, and nothing of the other's.</summary>
    [Test]
    public void EachAgent_HasItsOwn()
    {
        var settings = Settings((LookingProfile, " Sonnet "), (LookingEffort, "Low"), (ManagerEffort, "off"));

        var agents = AgentsOptions.ReadFrom(settings);
        var limits = ChatLimits.ReadFrom(settings);

        Assert.Multiple(() =>
        {
            Assert.That((agents.Looking.Profile, agents.Manager.Profile), Is.EqualTo(("sonnet", "anthropic")));
            Assert.That(limits.Reading.Effort, Is.EqualTo(ReasoningEffort.Low));
            Assert.That(limits.ManagerEffort, Is.EqualTo(ReasoningEffort.None));
            // Places are the Looking agent's model's, and Sonnet gives none.
            Assert.That(limits.Reading.Places, Is.Null);
        });
    }

    /// <summary>What is chosen for the Manager agent leaves the Looking agent where it was.</summary>
    [Test]
    public void TheLookingAgent_NeverFollowsTheManager()
    {
        var settings = Settings((ManagerProfile, "sonnet"), (ManagerEffort, "high"));

        Assert.That(AgentsOptions.ReadFrom(settings).Looking.Profile, Is.EqualTo("anthropic"));
        Assert.That(ChatLimits.ReadFrom(settings).Reading.Effort, Is.Null);
    }

    /// <summary>Every effort a person can write is one a request can say.</summary>
    [TestCase("off", ReasoningEffort.None)]
    [TestCase("low", ReasoningEffort.Low)]
    [TestCase("medium", ReasoningEffort.Medium)]
    [TestCase("high", ReasoningEffort.High)]
    public void EachEffort_IsTaken(string word, ReasoningEffort effort) =>
        Assert.That(ChatLimits.ReadFrom(Settings((LookingEffort, word))).Reading.Effort, Is.EqualTo(effort));

    /// <summary>
    /// A model there is none of stops the start by its setting and the ones there are, and never says what stood there,
    /// since that may be a key in the wrong place.
    /// </summary>
    [TestCase(LookingProfile)]
    [TestCase(ManagerProfile)]
    public void AnUnknownProfile_StopsTheStart_AndIsNotRepeated(string setting)
    {
        var refused = Refused((setting, MadeUp));

        Assert.That(refused, Does.Contain(setting).And.Contain("anthropic, gemma, ollama, sonnet"));
        Assert.That(refused, Does.Not.Contain(MadeUp));
    }

    /// <summary>An agent there is none of, a setting it hasn't got, and an effort that is none stop it too.</summary>
    [TestCase("Agents:LookinAgent:Profile", "sonnet", "Agents:LookinAgent")]
    [TestCase("Agents:LookingAgent:Model", "sonnet", "Agents:LookingAgent:Model")]
    [TestCase(ManagerEffort, "extreme", ManagerEffort)]
    [TestCase(LookingEffort, "1", LookingEffort)]
    public void WhatNobodyKnows_StopsTheStart(string setting, string value, string named) =>
        Assert.That(Refused((setting, value)), Does.Contain(named));

    /// <summary>
    /// A model that can't see is refused where a person named it for the photos. As the chat's own it isn't, since the
    /// chat goes on without any photo.
    /// </summary>
    [Test]
    public void AModelThatCantSee_IsNoLookingAgent()
    {
        var refused = Assert.Throws<DamagedSettingsException>(() =>
            AgentModels.RequireReadable(Settings((LookingProfile, "ollama"))));

        Assert.That(refused!.Message, Does.Contain(LookingProfile));
        Assert.That(() => AgentModels.RequireReadable(Settings((ChatProfile, "ollama"))), Throws.Nothing);
        Assert.That(() => AgentModels.RequireReadable(Settings((ManagerProfile, "ollama"))), Throws.Nothing);
    }

    /// <summary>
    /// Each agent's model needs its key, and the missing one is named. Where no photo may go to a model, the Looking
    /// agent's is never asked and needs none.
    /// </summary>
    [TestCase("true", MadeUp, MadeUp, null)]
    [TestCase("true", MadeUp, null, SonnetKey)]
    [TestCase("true", null, MadeUp, AnthropicKey)]
    [TestCase("false", MadeUp, null, null)]
    public void AMissingKey_IsNamedForEitherAgent(string photosGo, string? managers, string? lookings,
        string? missing)
    {
        var settings = Settings((PictureConsent.Setting, photosGo), (PictureConsent.StayHere, "false"),
            (LookingProfile, "sonnet"), (AnthropicKey, managers), (SonnetKey, lookings));

        var said = BenchComposition.FindWhyNoModel(settings);

        Assert.That(BenchComposition.FindMissingKey(settings), Is.EqualTo(missing));
        Assert.That(said, missing is null ? Is.Null : Does.Contain(missing).And.Not.Contain(MadeUp));
    }

    /// <summary>What finds people in a photo is no model an agent can run on, whether or not photos go out.</summary>
    [Test]
    public void TheSpottersProfile_IsNoAgents([Values(LookingProfile, ManagerProfile)] string setting,
        [Values("true", "false")] string photosGo)
    {
        var settings = Settings((setting, "spotter"), ("Llm:Profiles:spotter:Alias", "spotter"),
            ("Llm:Profiles:spotter:Provider", "rf-detr"), (PictureConsent.Setting, photosGo),
            (AnthropicKey, MadeUp));

        Assert.That(BenchComposition.FindWhyNoModel(settings), Does.Contain("rf-detr"));
    }

    /// <summary>The profiles kept ready are those asked anything, each once.</summary>
    [TestCase("true", "sonnet", new[] { "anthropic", "sonnet" })]
    [TestCase("true", "", new[] { "anthropic" })]
    [TestCase("false", "sonnet", new[] { "anthropic" })]
    public void OnlyTheModelsAsked_AreInUse(string photosGo, string looking, string[] profiles) =>
        Assert.That(AgentModels.FindProfiles(Settings((PictureConsent.Setting, photosGo), (LookingProfile, looking))),
            Is.EqualTo(profiles));

    /// <summary>What a person reads when the start refuses this.</summary>
    private static string Refused((string Key, string? Value) written) =>
        Assert.Throws<DamagedSettingsException>(() => AgentsOptions.ReadFrom(Settings(written)))!.ToString();

    /// <summary>The committed settings with these over them.</summary>
    private static IConfiguration Settings(params (string Key, string? Value)[] written) => new ConfigurationBuilder()
        .AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"))
        .AddInMemoryCollection(written.ToDictionary(one => one.Key, one => one.Value))
        .Build();
}
