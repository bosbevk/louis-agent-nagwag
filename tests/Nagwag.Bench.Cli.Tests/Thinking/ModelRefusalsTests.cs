using System.Net;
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
}
