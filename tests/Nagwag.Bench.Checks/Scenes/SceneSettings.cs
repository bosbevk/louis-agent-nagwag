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
/// The settings of the trial: the person's own key and prices, but always the model that is on trial, whichever they
/// chat with, and no request that is sent again by itself, since each one is counted.
/// </summary>
public static class SceneSettings
{
    /// <summary>The folder each trial and its requests are kept in, among the logs, which git leaves out.</summary>
    public static string Folder => Path.Combine(EvalsSettings.Folder, "scenes");

    /// <summary>The settings that ask this model.</summary>
    public static ConfigurationManager Read(SceneModel asked)
    {
        var settings = EvalsSettings.CreateBuilder().Configuration;
        settings.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Llm:Profile"] = asked.Profile,
            [$"Llm:Profiles:{asked.Profile}:Model"] = asked.Name,
            [$"Llm:Profiles:{asked.Profile}:MaxRetries"] = "0",
            // Blank is the model of the chat. The reader below is made from the Looking agent's profile, and a key is
            // looked for with both.
            ["Agents:LookingAgent:Profile"] = "",
            ["Agents:ManagerAgent:Profile"] = ""
        });
        return settings;
    }

    /// <summary>What the model costs, refused when nobody gave its price.</summary>
    public static TrialPrice FindPrice(IConfiguration settings, SceneModel asked)
    {
        var (agent, _, limits) = CoreSettingsBinding.From(settings);
        var model = new TrialModelHoles(asked.Name);
        return PriceTableLoader.Load(agent, limits.Host).Find(asked.Name) is { } prices
            ? new TrialPrice(prices)
            : throw new InvalidOperationException(MessageText.Format(SceneTrialText.NoPrice, model));
    }

    /// <summary>
    /// The model, refused when these settings would ask another one, or ask a local one on another computer.
    /// </summary>
    public static LiveReader CreateModel(IConfiguration settings, SceneModel asked)
    {
        var address = settings[$"Llm:Profiles:{asked.Profile}:Endpoint"];
        if (asked.IsLocal && !(Uri.TryCreate(address, UriKind.Absolute, out var endpoint) && endpoint.IsLoopback))
            throw new InvalidOperationException(MessageText.Format(SceneTrialText.NotOnThisComputer));

        var reader = LiveReader.Create(settings);
        return reader.Name == asked.Name
            ? reader
            : throw new InvalidOperationException(MessageText.Format(SceneTrialText.OtherModel));
    }
}
