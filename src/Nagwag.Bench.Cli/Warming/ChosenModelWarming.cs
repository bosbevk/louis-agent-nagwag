using LouisAgent.Abstractions.Logging;
using LouisAgent.Core.Config;
using LouisAgent.Core.Config.Settings;
using LouisAgent.Core.Hosting;
using LouisAgent.Core.Llm;
using LouisAgent.Core.Llm.UsageMapping;
using LouisAgent.Core.Logging;
using LouisAgent.Core.Pricing.Prices;
using LouisAgent.Core.Usage.Sinks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages.Warming;
using Nagwag.Bench.Cli.Messages.Warming.Holes;
using Nagwag.Bench.Cli.Starting.Models;
using Nagwag.Bench.Cli.Starting.Sections.Warming;

namespace Nagwag.Bench.Cli.Warming;

/// <summary>
/// Keeps the chat's model ready while the chat is open, where its settings say so and its price is known, and has each
/// request counted and priced as every request is. Nothing unloads the model: it goes by itself a while after the last
/// chat that asked, so one chat never takes it from under another.
/// </summary>
/// <param name="services">The chat's own.</param>
/// <param name="settings">The chosen profile's own.</param>
internal sealed class ChosenModelWarming(IServiceProvider services, ModelWarmthOptions settings) : IAsyncDisposable
{
    private ModelWarmer? _warmer;

    /// <summary>Starts it, once the chat is open. It never waits for the model.</summary>
    public void Start()
    {
        var context = services.GetRequiredService<AgentHostContext>();
        // A copy of the profile of its own, which the chat's client never sees.
        var model = CoreSettingsBinding.From(services.GetRequiredService<IConfiguration>()).Llm.HostProfile();
        _warmer = For(settings, model, context.Prices, services.GetRequiredService<HostServices>().ClientFactory(),
            context.Spending, TimeProvider.System, AgentLogging.For<ModelWarmer>());
        _warmer?.Start();
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _warmer?.DisposeAsync() ?? ValueTask.CompletedTask;

    /// <summary>The warmer for this model, not started yet; none where it isn't to be asked.</summary>
    /// <param name="settings">The chosen profile's own.</param>
    /// <param name="model">The chosen profile, the caller's own copy, since its further tries are taken off.</param>
    /// <param name="prices">The prices the requests are counted by.</param>
    /// <param name="clients">Where the framework makes a model's client.</param>
    /// <param name="ledger">Where each request is counted; none where the ledger is off.</param>
    /// <param name="clock">The time.</param>
    /// <param name="log">Where a failure is written.</param>
    public static ModelWarmer? For(ModelWarmthOptions settings, LlmOptions model, PriceTable prices,
        ILlmClientFactory clients, IUsageSink? ledger, TimeProvider clock, ILogger log)
    {
        if (!settings.Warm || ChatProvider.Of(model.Provider) is not { } provider) return null;
        if (prices.Find(model.Model) is null)
        {
            var unpriced = new UnpricedModelHoles(model.Model);
            log.Log(LogLevel.Information, WarmingLogMessage.NotPriced, unpriced);
            return null;
        }

        // The framework would ask a busy server again and say so in a warning, which a person sees.
        model.MaxRetries = 0;
        var client = clients.Create(model);
        if (ledger is not null)
            client = new UsageRecordingChatClient(client, ledger, model.Model, clients.CreateUsageMapper(model));
        return new ModelWarmer(client, WarmRequest.For(provider, settings.StayLoaded), settings.AskEvery, clock, log);
    }
}
