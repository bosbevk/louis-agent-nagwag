using LouisAgent.Core.Config;
using LouisAgent.Core.Config.Limits;
using LouisAgent.Core.Hosting;
using LouisAgent.Core.Pricing.Prices;
using LouisAgent.Core.Pricing.Rates;
using LouisAgent.Core.Usage.Records;
using LouisAgent.Core.Usage.Sinks;
using Nagwag.Bench.Cli.Bar;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Bar;

/// <summary>What the bar says was spent, over the framework's own ledger and the shipped prices.</summary>
public sealed class SessionSpendingTests
{
    private const string Haiku = "claude-haiku-5-5";
    private const string Gemma = "gemma-4-e4b";

    private static readonly DisplayCurrency Rands = new("ZAR", "R", 20m, "2026-12-30", "USD", "a test");

    private static readonly PriceTable Prices =
        PriceTable.Load(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/prices.json"));

    private string _folder = string.Empty;

    [SetUp]
    public void MakeTheFolder() => _folder = Directory.CreateTempSubdirectory("nagwag-bar-").FullName;

    [TearDown]
    public void TakeTheFolderAway() => Directory.Delete(_folder, recursive: true);

    /// <summary>Every agent's requests add up, whatever session they are booked under, from the opening on.</summary>
    [Test]
    public void EveryAgentsRequests_AddUp_FromTheChatsOpening()
    {
        var ledger = Open();
        ledger.Record(Asked(Haiku, "cli_before", 50_000));
        var spending = SessionSpending.Of(ledger, Prices, Rands);
        var before = spending.Describe();

        ledger.Record(Asked(Haiku, "cli_1", 100_000));
        ledger.Record(Asked(Haiku, "watchman_1", 100_000));
        ledger.Record(Asked(Haiku, session: null, 10_000));

        Assert.Multiple(() =>
        {
            Assert.That(before, Is.EqualTo("Spent: R0"));
            Assert.That(spending.Describe(), Is.EqualTo("Spent: R0,42"));
        });
    }

    /// <summary>A model on this computer costs nothing, and that is known of a stopped request as well.</summary>
    [Test]
    public void ALocalModel_CostsNothing_StoppedOrNot()
    {
        var ledger = Open();
        var spending = SessionSpending.Of(ledger, Prices, Rands);

        ledger.Record(Asked(Gemma, "cli_1", 5_000));
        ledger.Record(Asked(Gemma, "cli_1", input: null));

        Assert.That(spending.Describe(), Is.EqualTo("Spent: R0"));
    }

    /// <summary>A cost nobody knows never reads as nothing: a model with no price, or a stopped paid request.</summary>
    [TestCase("a-model-nobody-priced", 5_000)]
    [TestCase(Haiku, null)]
    public void AnUnknownCost_MakesTheAmountALeast(string model, int? input)
    {
        var ledger = Open();
        var spending = SessionSpending.Of(ledger, Prices, Rands);

        ledger.Record(Asked(Haiku, "cli_1", 100_000));
        ledger.Record(Asked(model, "cli_1", input));

        Assert.That(spending.Describe(), Is.EqualTo("Spent: at least R0,20"));
    }

    /// <summary>What a subagent used counts once, though its parent's row says it again.</summary>
    [Test]
    public void ASubagentsRequest_CountsOnce()
    {
        var ledger = Open();
        var spending = SessionSpending.Of(ledger, Prices, Rands);

        ledger.Record(Asked(Haiku, "sub_1", 100_000) with { Parent = "cli_1#1" });
        ledger.Record(Asked(Haiku, "cli_1", 100_000) with { Purpose = UsagePurpose.SubSession });

        Assert.That(spending.Describe(), Is.EqualTo("Spent: R0,20"));
    }

    /// <summary>A small amount keeps the digits that show it isn't nothing.</summary>
    [TestCase(1_000, "Spent: R0,002")]
    [TestCase(100_000, "Spent: R0,20")]
    [TestCase(10, "Spent: R0,0001")]
    public void ASmallAmount_StillShows(int input, string words)
    {
        var ledger = Open();
        var spending = SessionSpending.Of(ledger, Prices, Rands);

        ledger.Record(Asked(Haiku, "cli_1", input));

        Assert.That(spending.Describe(), Is.EqualTo(words));
    }

    /// <summary>With the ledger switched off nobody counts, and the bar says so.</summary>
    [Test]
    public void WithNoLedger_NothingIsCounted() =>
        Assert.That(SessionSpending.Of(ledger: null, Prices, Rands).Describe(), Is.EqualTo("Spent: not counted"));

    /// <summary>The framework's own ledger, in a folder of the test's.</summary>
    private SpendTally Open() =>
        UsageLedger.Open(new AgentOptions { LogDirectory = _folder }, new HostLimits(), Prices)!;

    /// <summary>One request that sent this many tokens and got none back; none for one that was stopped.</summary>
    private static UsageRecord Asked(string model, string? session, int? input) =>
        new(DateTimeOffset.UtcNow, 1, UsagePurpose.Turn, "cli", session, 1, null, null, null, model,
            new UsageTokens(input, null, null, input is null ? null : 0, null), 5, "stop");
}
