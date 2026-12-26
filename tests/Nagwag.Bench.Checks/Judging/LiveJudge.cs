using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Anthropic;
using LouisAgent.Core.Config;
using LouisAgent.Core.Config.Choices;
using LouisAgent.Core.Config.Settings;
using LouisAgent.Core.Hosting;
using LouisAgent.Core.Llm;
using LouisAgent.Core.Llm.Providers;
using LouisAgent.Core.Llm.UsageMapping;
using LouisAgent.Core.Pricing.Prices;
using LouisAgent.Core.Pricing.Rates;
using LouisAgent.Core.Usage.Budgets;
using LouisAgent.Core.Usage.Records;
using LouisAgent.Core.Usage.Sinks;
using LouisAgent.Evals.Grading;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Checks.Judging.Marks;
using Nagwag.Bench.Checks.Messages;

namespace Nagwag.Bench.Checks.Judging;

/// <summary>
/// The framework's judge with a real model, a dearer one than the agent's, paid with the same key. It has no agent, no
/// Eye and no tools.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0007-measure-every-request.md">the framework's ADR 0007: measure every request</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0134-an-eval-is-one-file-of-conversations.md">the framework's ADR 0134: an eval is one file of conversations</seealso>
public sealed class LiveJudge : IDisposable
{
    /// <summary>The model that judges.</summary>
    public const string Model = "claude-sonnet-5-6";

    /// <summary>How hard it thinks before it answers.</summary>
    public const ThinkingEffort Effort = ThinkingEffort.High;

    /// <summary>
    /// The most tokens one answer may take, its thinking among them, since a spending limit can be passed by one
    /// request.
    /// </summary>
    public const int MostTokensOut = 4_000;

    private readonly IChatClient _model;
    private readonly Judge _judge;

    /// <summary>The judge on this model, its cost shown in this currency.</summary>
    private LiveJudge(IChatClient model, DisplayCurrency shownIn)
    {
        _model = model;
        _judge = new Judge(model);
        ShownIn = shownIn;
    }

    /// <summary>The currency a person is shown its cost in.</summary>
    public DisplayCurrency ShownIn { get; }

    /// <summary>
    /// The judge on these settings, refused when they keep no count of what it costs. One more provider, which the
    /// settings may name, has a test play the model.
    /// </summary>
    public static LiveJudge Create(IConfiguration settings, ILlmProvider? standIn = null)
    {
        var (agent, models, limits) = CoreSettingsBinding.From(settings);
        var prices = PriceTableLoader.Load(agent, limits.Host);
        if (UsageLedger.Open(agent, limits.Host, prices) is not { } ledger)
            throw new InvalidOperationException(MessageText.Format(JudgeUserText.NoLedger));

        // The settings were bound for this call alone, so only the judge gets another model. The person's own key and
        // address stay as they are.
        var options = models.HostProfile();
        options.Model = Model;
        options.Thinking = Effort;

        var rates = ExchangeRatesLoader.Load(agent, prices.Currency, limits.Host);
        return new LiveJudge(CreateModel(options, ledger, standIn),
            DisplayCurrency.Resolve(agent, prices.Currency, rates));
    }

    /// <summary>
    /// Marks one criterion, and says what that cost. It throws a <see cref="JudgeFailedException"/> when there is no
    /// mark, whose own message is never to be shown or kept, since it repeats what the model's side wrote.
    /// </summary>
    /// <exception cref="InvalidOperationException">It is asked outside a spending limit.</exception>
    public Task<JudgedMark> MarkAsync(CriterionAsk ask, CancellationToken stopping)
    {
        // The framework lets a request through when no limit is there to hold it, and each one here is paid for.
        if (UsageScope.Current?.Check is null)
            throw new InvalidOperationException(MessageText.Format(JudgeUserText.NoLimitSet));

        return _judge.MarkAsync(ask.Criterion, ask.Conversation, stopping);
    }

    /// <summary>Lets go of the model.</summary>
    public void Dispose() => _model.Dispose();

    /// <summary>
    /// The model as every request reaches it: held to the limit first, then counted, then told how to think and how
    /// long it may be.
    /// </summary>
    private static IChatClient CreateModel(LlmOptions options, IUsageSink ledger, ILlmProvider? standIn)
    {
        List<ILlmProvider> providers = [AnthropicProvider.Instance];
        if (standIn is not null) providers.Add(standIn);
        var clients = new LlmClientFactory(providers);

        var thinking = new ChatClientBuilder(clients.Create(options)).ConfigureOptions(request =>
        {
            request.Reasoning = new ReasoningOptions { Effort = options.ResolveThinking() };
            request.MaxOutputTokens = MostTokensOut;
        }).Build();
        var counted = new UsageRecordingChatClient(thinking, ledger, options.Model, clients.CreateUsageMapper(options));
        return new BudgetCheckingChatClient(counted);
    }
}
