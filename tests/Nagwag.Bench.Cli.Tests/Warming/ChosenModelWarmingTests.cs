using System.Text.Json;
using LouisAgent.Core.Config;
using LouisAgent.Core.Llm;
using LouisAgent.Core.Pricing.Prices;
using LouisAgent.Core.Usage.Records;
using LouisAgent.Core.Usage.Sinks;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Bench.Cli.Starting.Models;
using Nagwag.Bench.Cli.Starting.Sections.Warming;
using Nagwag.Bench.Cli.Thinking;
using Nagwag.Bench.Cli.Warming;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Warming;

/// <summary>Which model is asked at all, what goes out to it, and that it is counted.</summary>
public sealed class ChosenModelWarmingTests
{
    private const string Priced = "qwen3:4b-instruct-2507-q4_K_M";
    private const string Unpriced = "a-model-nobody-priced";

    private static readonly PriceTable Prices =
        PriceTable.Load(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/prices.json"));

    /// <summary>
    /// A model is asked where its profile says so, whether or not anybody knows its price.
    /// </summary>
    [TestCase(true, Priced, true)]
    [TestCase(false, Priced, false)]
    [TestCase(true, Unpriced, true)]
    public async Task AModel_IsAsked_WhereItsProfileSaysSo(bool warm, string name, bool asked)
    {
        using var server = new StubbedOllama();

        await using var warmer = Make(warm, name, server, ledger: null);

        Assert.That(warmer is not null, Is.EqualTo(asked));
    }

    /// <summary>
    /// Through the program's own client, as a look goes, Ollama gets a request with no message, which loads the model
    /// and makes no answer, and is told how long to keep it. It holds no tool, no picture and no option that would
    /// have the model loaded anew for a look. It is counted and priced, under a purpose of its own.
    /// </summary>
    [Test]
    public async Task OllamasRequest_HoldsNothing_AndIsCounted()
    {
        using var server = new StubbedOllama();
        var ledger = new Kept();
        await using (var warmer = Make(warm: true, Priced, server, ledger))
        {
            warmer?.Start();
            await UntilAsync(() => ledger.Records.Count > 0);
        }

        Assert.That(server.Asked, Has.Count.EqualTo(1));
        var (path, body) = server.Asked.Single();
        using var sent = JsonDocument.Parse(body);
        var root = sent.RootElement;
        var record = ledger.Records.Single();
        Assert.Multiple(() =>
        {
            Assert.That(path, Is.EqualTo("/api/chat"));
            Assert.That(root.GetProperty("messages").GetArrayLength(), Is.Zero);
            Assert.That(root.TryGetProperty("keep_alive", out var kept) ? kept.ToString() : "", Is.EqualTo("300s"));
            Assert.That(root.GetProperty("model").GetString(), Is.EqualTo(Priced));
            Assert.That(root.TryGetProperty("tools", out var tools) ? tools.GetArrayLength() : 0, Is.Zero);
            Assert.That(body, Does.Not.Contain("num_ctx").And.Not.Contain("images"));
            Assert.That((record.Purpose, record.Host, record.Model), Is.EqualTo(("warm", "warm", Priced)));
            Assert.That(record.Cost?.Amount, Is.Zero);
        });
    }

    /// <summary>What a model nobody priced was asked is counted as unknown, never as nothing.</summary>
    [Test]
    public async Task AnUnpricedModelsRequest_CostsAnUnknownAmount()
    {
        using var server = new StubbedOllama { Model = Unpriced };
        var ledger = new Kept();
        await using (var warmer = Make(warm: true, Unpriced, server, ledger))
        {
            warmer?.Start();
            await UntilAsync(() => ledger.Records.Count > 0);
        }

        Assert.That(ledger.Records.Single().Cost, Is.Null);
    }

    /// <summary>
    /// A busy server is asked once, though its provider would have it tried again: the framework's further tries write
    /// a warning on the screen.
    /// </summary>
    [Test]
    public async Task ABusyServer_IsNotAskedAgainAtOnce()
    {
        using var server = new StubbedOllama { IsBusy = true };
        await using var warmer = Make(warm: true, Priced, server, ledger: null);

        warmer?.Start();
        await UntilAsync(() => server.Asked.Count > 0);
        // Longer than the framework's first two waits before it tries again, half a second and then one.
        await Task.Delay(TimeSpan.FromSeconds(2));

        Assert.That(server.Asked, Has.Count.EqualTo(1));
    }

    /// <summary>
    /// A model that takes no empty request is asked one word and may answer one token, with no tool and no picture.
    /// </summary>
    [TestCase("anthropic")]
    [TestCase("openai-compatible")]
    public void AModelThatNeedsAMessage_IsAskedOneWord(string provider)
    {
        var request = WarmRequest.For(ChatProvider.Of(provider)!, TimeSpan.FromMinutes(5));

        Assert.Multiple(() =>
        {
            Assert.That(request.Messages.Select(message => message.Text), Is.EqualTo(new[] { "ok" }));
            Assert.That(request.Messages.SelectMany(message => message.Contents).Count(), Is.EqualTo(1));
            Assert.That(request.Options.MaxOutputTokens, Is.EqualTo(1));
            Assert.That(request.Options.Tools, Is.Null);
            Assert.That(request.Options.AdditionalProperties, Is.Null);
        });
    }

    private static ModelWarmer? Make(bool warm, string name, StubbedOllama server, IUsageSink? ledger)
    {
        var model = new LlmOptions { Provider = "ollama", Model = name };
        var clients = new LlmClientFactory([new UnshownThinkingProvider(server)]);
        return ChosenModelWarming.For(new ModelWarmthOptions { Warm = warm }, model, clients,
            ledger is null ? null : new PricingUsageSink(ledger, Prices), new FakeTimeProvider(), NullLogger.Instance);
    }

    /// <summary>Waits, in real time and no longer than a test may, until this is so.</summary>
    private static async Task UntilAsync(Func<bool> isSo)
    {
        using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!isSo() && !patience.IsCancellationRequested)
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
    }

    /// <summary>A ledger that keeps what it is given.</summary>
    private sealed class Kept : IUsageSink
    {
        private readonly List<UsageRecord> _records = [];

        public IReadOnlyList<UsageRecord> Records
        {
            get
            {
                lock (_records) return [.. _records];
            }
        }

        public UsageRecord Record(UsageRecord record)
        {
            lock (_records) _records.Add(record);
            return record;
        }
    }
}
