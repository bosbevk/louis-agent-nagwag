using LouisAgent.Core.Anthropic;
using LouisAgent.Core.Config.Settings;
using LouisAgent.Core.Hosting;
using LouisAgent.Core.Llm;
using LouisAgent.Core.Llm.Providers;
using LouisAgent.Core.Llm.UsageMapping;
using LouisAgent.Core.Usage.Records;
using LouisAgent.Core.Usage.Sinks;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Checks.Judging;
using Nagwag.Bench.Checks.Looking.Asking;
using Nagwag.Bench.Checks.Messages;

namespace Nagwag.Bench.Checks.Looking;

/// <summary>
/// The trial's models, asked as the program asks any: with the person's own key and address, counted in the usage
/// ledger. It asks once for each call, with no retry, so a call costs at most what it was worked out to.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0007-measure-every-request.md">the framework's ADR 0007: measure every request</seealso>
public sealed class LiveLooker : IDisposable
{
    private readonly IConfiguration _settings;
    private readonly ILlmProvider? _standIn;
    private readonly Dictionary<string, IChatClient> _models = [];

    /// <summary>
    /// The models on these settings, at these prices. One more provider, which the settings may name, has a test play
    /// the model.
    /// </summary>
    public LiveLooker(IConfiguration settings, LookPrices prices, ILlmProvider? standIn = null)
    {
        _settings = settings;
        _standIn = standIn;
        Prices = prices;
    }

    /// <summary>The prices it counts by.</summary>
    public LookPrices Prices { get; }

    /// <summary>Asks the model of this call.</summary>
    public Task<ChatResponse> AskAsync(PlannedCall call, CancellationToken stopping)
    {
        var request = LookRequest.Build(call);
        return ModelOf(call.Model).GetResponseAsync(request.Messages, request.Options, stopping);
    }

    /// <summary>Lets go of the models.</summary>
    public void Dispose()
    {
        foreach (var model in _models.Values)
            model.Dispose();
    }

    /// <summary>The client of this model, made once.</summary>
    private IChatClient ModelOf(string model)
    {
        if (_models.TryGetValue(model, out var made)) return made;

        // Bound anew for each model, so only the trial's requests get another one.
        var (agent, models, limits) = CoreSettingsBinding.From(_settings);
        if (UsageLedger.Open(agent, limits.Host, Prices.Table) is not { } ledger)
            throw new InvalidOperationException(LouisAgent.Abstractions.Messages.MessageText.Format(
                JudgeUserText.NoLedger));

        var options = models.HostProfile();
        options.Model = model;
        options.Thinking = LookSettings.Effort;
        options.MaxRetries = 0;

        List<ILlmProvider> providers = [AnthropicProvider.Instance];
        if (_standIn is not null) providers.Add(_standIn);
        var clients = new LlmClientFactory(providers);
        var effort = options.ResolveThinking();
        var thinking = new ChatClientBuilder(clients.Create(options))
            .ConfigureOptions(request => request.Reasoning = new ReasoningOptions { Effort = effort })
            .Build();
        return _models[model] =
            new UsageRecordingChatClient(thinking, ledger, model, clients.CreateUsageMapper(options));
    }
}
