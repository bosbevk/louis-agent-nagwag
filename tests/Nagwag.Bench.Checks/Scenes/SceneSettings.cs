using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Config.Settings;
using LouisAgent.Core.Pricing.Prices;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Looks;
using Nagwag.Bench.Checks.Messages.Holes.Scenes;
using Nagwag.Bench.Checks.Messages.Scenes;
using Nagwag.Bench.Checks.Scenes.Stops;

namespace Nagwag.Bench.Checks.Scenes;

/// <summary>
/// The settings of the trial: the person's own key and prices, but always this one model, whichever they chat with, and
/// no request that is sent again by itself, since each one is counted.
/// </summary>
public static class SceneSettings
{
    /// <summary>The model the trial is for.</summary>
    public const string Model = "claude-haiku-5-5";

    /// <summary>The profile that asks it.</summary>
    private const string Profile = "anthropic";

    /// <summary>The folder the trial and its requests are kept in, among the logs, which git leaves out.</summary>
    public static string Folder => Path.Combine(EvalsSettings.Folder, "scenes");

    /// <summary>The settings.</summary>
    public static ConfigurationManager Read()
    {
        var settings = EvalsSettings.CreateBuilder().Configuration;
        settings.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Llm:Profile"] = Profile,
            [$"Llm:Profiles:{Profile}:Model"] = Model,
            [$"Llm:Profiles:{Profile}:MaxRetries"] = "0",
            // Blank is the model of the chat, and the reader below is made from this agent's profile.
            ["Agents:LookingAgent:Profile"] = ""
        });
        return settings;
    }

    /// <summary>What the model costs, refused when nobody gave its price.</summary>
    public static TrialPrice FindPrice(IConfiguration settings)
    {
        var (agent, _, limits) = CoreSettingsBinding.From(settings);
        var model = new TrialModelHoles(Model);
        return PriceTableLoader.Load(agent, limits.Host).Find(Model) is { } prices
            ? new TrialPrice(prices)
            : throw new InvalidOperationException(MessageText.Format(SceneTrialText.NoPrice, model));
    }

    /// <summary>The model, refused when these settings would ask another one.</summary>
    public static LiveReader CreateModel(IConfiguration settings) =>
        LiveReader.Create(settings) is { Name: Model } reader
            ? reader
            : throw new InvalidOperationException(MessageText.Format(SceneTrialText.OtherModel));
}
