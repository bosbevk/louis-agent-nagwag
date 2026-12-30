using System.Net;
using LouisAgent.Core.Agent.Turns.Ending;
using LouisAgent.Core.Usage.Budgets;
using Nagwag.Bench.Cli.Thinking;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Bench.Cli.Tests.Thinking;

/// <summary>
/// A balance that is used up is told from a request the provider doesn't take, whichever status it sends.
/// </summary>
public sealed class ModelRefusalsTests
{
    private const string NoCredit = "Your credit balance is too low to access the Anthropic API.";

    [TestCase(HttpStatusCode.BadRequest, NoCredit, ModelRefusal.CreditUsedUp)]
    [TestCase(HttpStatusCode.PaymentRequired, "no", ModelRefusal.CreditUsedUp)]
    [TestCase(HttpStatusCode.BadRequest, "no", ModelRefusal.BadRequest)]
    [TestCase(HttpStatusCode.InternalServerError, "no", ModelRefusal.Other)]
    public void EachRefusal_IsTold(HttpStatusCode status, string words, ModelRefusal refusal) =>
        Assert.That(ModelRefusals.Of(new HttpRequestException(words, inner: null, status)), Is.EqualTo(refusal));

    /// <summary>
    /// A turn that ran out of its time or that the AI never ended was refused by nobody, and a line that broke is still
    /// a failure of the provider's.
    /// </summary>
    [Test]
    public void ATurnsOwnEnd_IsNoRefusal() => Assert.That(new Exception[]
        {
            new OperationCanceledException(), new OwedToolMissingException("Conclude", 2), new HttpRequestException()
        }.Select(ModelRefusals.Of),
        Is.EqualTo(new[] { ModelRefusal.NotRefused, ModelRefusal.NotRefused, ModelRefusal.Other }));

    /// <summary>A local spending limit is distinguishable from a provider failure.</summary>
    [Test]
    public void ALocalBudgetRefusal_HasItsOwnReason()
    {
        var stopped = new BudgetReachedException(new BudgetReached("awake-turn", 1, 1, null));
        Assert.That(ModelRefusals.Of(stopped), Is.EqualTo(ModelRefusal.BudgetReached));
    }
}
