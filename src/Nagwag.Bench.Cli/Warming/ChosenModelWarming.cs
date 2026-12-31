using LouisAgent.Core.Config;
using LouisAgent.Core.Config.Settings;
using LouisAgent.Core.Hosting;
using LouisAgent.Core.Llm;
using LouisAgent.Core.Llm.UsageMapping;
using LouisAgent.Core.Logging;
using LouisAgent.Core.Usage.Sinks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Starting.Models;
using Nagwag.Bench.Cli.Starting.Sections.Warming;

namespace Nagwag.Bench.Cli.Warming;

/// <summary>
/// Keeps the agents' models ready while the chat is open, each where its own settings say so, and has each request
/// counted as every request is. Nothing unloads a model: it goes by itself a while after the last chat that asked, so
/// one chat never takes it from under another.
/// </summary>
/// <param name="services">The chat's own.</param>
/// <param name="profiles">The profiles of the models in use, each once.</param>
internal sealed class ChosenModelWarming(IServiceProvider services, IReadOnlyList<string> profiles) : IAsyncDisposable
{
    private IReadOnlyList<ModelWarmer> _warmers = [];

    /// <summary>Starts it, once the chat is open. It never waits for a model.</summary>
    public void Start()
    {
        var ledger = services.GetRequiredService<AgentHostContext>().Spending;
        var clients = services.GetRequiredService<HostServices>().ClientFactory();
        var settings = services.GetRequiredService<IConfiguration>();
        // A copy of the profiles of its own, which the chat's clients never see.
        var models = CoreSettingsBinding.From(settings).Llm;
        _warmers =
        [
            .. profiles.Select(profile => For(ModelWarmthOptions.ReadFrom(settings, profile),
                ChosenModel.OptionsOf(models, profile), clients, ledger, TimeProvider.System,
                AgentLogging.For<ModelWarmer>())).OfType<ModelWarmer>()
        ];
        foreach (var warmer in _warmers) warmer.Start();
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync() =>
        await Task.WhenAll(_warmers.Select(warmer => warmer.DisposeAsync().AsTask()));

    /// <summary>The warmer for this model, not started yet; none where it isn't to be asked.</summary>
    /// <param name="settings">The profile's own.</param>
    /// <param name="model">The profile, the caller's own copy, since its further tries are taken off.</param>
    /// <param name="clients">Where the framework makes a model's client.</param>
    /// <param name="ledger">Where each request is counted; none where the ledger is off.</param>
    /// <param name="clock">The time.</param>
    /// <param name="log">Where a failure is written.</param>
    public static ModelWarmer? For(ModelWarmthOptions settings, LlmOptions model, ILlmClientFactory clients,
        IUsageSink? ledger, TimeProvider clock, ILogger log)
    {
        if (!settings.Warm || ChatProvider.Of(model.Provider) is not { } provider) return null;

        // The framework would ask a busy server again and say so in a warning, which a person sees.
        model.MaxRetries = 0;
        var client = clients.Create(model);
        if (ledger is not null)
            client = new UsageRecordingChatClient(client, ledger, model.Model, clients.CreateUsageMapper(model));
        return new ModelWarmer(client, WarmRequest.For(provider, settings.StayLoaded), settings.AskEvery, clock, log);
    }
}
