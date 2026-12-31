using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Anthropic;
using LouisAgent.Core.Config;
using LouisAgent.Core.Config.Settings;
using LouisAgent.Core.Hosting;
using LouisAgent.Core.Llm;
using LouisAgent.Core.Llm.UsageMapping;
using LouisAgent.Core.Ollama;
using LouisAgent.Core.OpenAi;
using LouisAgent.Core.Pricing.Prices;
using LouisAgent.Core.Pricing.Rates;
using LouisAgent.Core.Usage.Budgets;
using LouisAgent.Core.Usage.Sinks;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Cli.Starting.Sections.Agents;

namespace Nagwag.Bench.Checks.Looks;

/// <summary>The model the chat reads photos with, by the person's own settings, with no agent and no Eye.</summary>
/// <param name="Model">The model, each request held to the run's limit first and then counted.</param>
/// <param name="Name">What it is called.</param>
/// <param name="ShownIn">The currency a person is shown its cost in.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0007-measure-every-request.md">the framework's ADR 0007: measure every request</seealso>
public sealed record LiveReader(IChatClient Model, string Name, DisplayCurrency ShownIn)
{
    /// <summary>The model of these settings, refused when they keep no count of what it costs.</summary>
    public static LiveReader Create(IConfiguration settings)
    {
        var (agent, models, limits) = CoreSettingsBinding.From(settings);
        var prices = PriceTableLoader.Load(agent, limits.Host);
        if (UsageLedger.Open(agent, limits.Host, prices) is not { } ledger)
            throw new InvalidOperationException(MessageText.Format(JudgeUserText.NoLedger));

        var looking = new LlmSettings
        {
            Profile = AgentsOptions.ReadFrom(settings).Looking.Profile,
            Profiles = models.Profiles
        };
        var options = looking.HostProfile();
        var clients = new LlmClientFactory([
            AnthropicProvider.Instance, OllamaProvider.Instance, OpenAiCompatibleProvider.Instance
        ]);
        var counted = new UsageRecordingChatClient(clients.Create(options), ledger, options.Model,
            clients.CreateUsageMapper(options));
        var rates = ExchangeRatesLoader.Load(agent, prices.Currency, limits.Host);
        return new LiveReader(new BudgetCheckingChatClient(counted), options.Model,
            DisplayCurrency.Resolve(agent, prices.Currency, rates));
    }
}
