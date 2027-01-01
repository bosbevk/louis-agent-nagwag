using System.ClientModel;
using System.ClientModel.Primitives;
using System.Net;
using System.Text;
using Anthropic;
using Anthropic.Core;
using LouisAgent.Core.Anthropic.Failures;
using LouisAgent.Core.Llm.Failures;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.Thinking;
using Nagwag.Packs.Watch.Reading.Failures;
using OllamaSharp;
using OpenAI;

namespace Nagwag.Bench.Cli.Tests.Thinking;

/// <summary>
/// What each provider the program knows answers with when no money is left, through that provider's own client: no
/// credit and a spending limit stop the looking for a while, and too many requests in a minute don't.
/// </summary>
public sealed class ProviderRefusalTests
{
    private const string Regain = "You will regain access on 2027-02-01 at 00:00 UTC.";

    /// <summary>Claude's: a limit a person set, a workspace's, the tier's own, no credit, and a busy minute.</summary>
    [TestCase(400, "You have reached your specified API usage limits. " + Regain, null, ModelRefusal.CreditUsedUp)]
    [TestCase(400, "You have reached your specified workspace API usage limits. " + Regain, null,
        ModelRefusal.CreditUsedUp)]
    [TestCase(429, "You have reached your API usage limits: your organization has crossed its monthly API usage " +
                   "threshold. " + Regain, "enforced_spend_limit_reached", ModelRefusal.CreditUsedUp)]
    [TestCase(400, "Your credit balance is too low to access the Anthropic API.", null, ModelRefusal.CreditUsedUp)]
    [TestCase(402, "There is an issue with your billing.", null, ModelRefusal.CreditUsedUp)]
    [TestCase(429, "This request would exceed your organization's rate limit.", null, ModelRefusal.Other)]
    [TestCase(429, "Your usage grew too fast.", "ramp_limit_exceeded", ModelRefusal.Other)]
    [TestCase(400, "messages: at least one message is required", null, ModelRefusal.BadRequest)]
    [TestCase(400, "prompt is too long: 210000 tokens > 200000 maximum", null, ModelRefusal.TooLong)]
    public async Task Claudes(int status, string message, string? code, ModelRefusal refusal)
    {
        var details = code is null ? "" : $$""","details":{"error_code":"{{code}}"}""";
        using var http = Answering(status,
            $$$"""{"type":"error","error":{"type":"x","message":"{{{message}}}"{{{details}}}}}""");
        var options = new ClientOptions { ApiKey = "test", HttpClient = http, MaxRetries = 0 };
        // As the framework puts the two together for a chat.
        using var model = new RetryingChatClient(new AnthropicClient(options).AsIChatClient("claude-haiku-5-5", 64),
            new AnthropicFailures(), maxRetries: 0);

        Assert.That(ModelRefusals.Of(await FailAsync(model)), Is.EqualTo(refusal));
    }

    /// <summary>Those of whoever speaks OpenAI's way, which sends both kinds with one status.</summary>
    [TestCase(429, "insufficient_quota", "credit_balance_exhausted", ModelRefusal.CreditUsedUp)]
    [TestCase(429, "insufficient_quota", "insufficient_quota", ModelRefusal.CreditUsedUp)]
    [TestCase(429, "x", "organization_spend_limit_exceeded", ModelRefusal.CreditUsedUp)]
    [TestCase(429, "x", "project_spend_limit_exceeded", ModelRefusal.CreditUsedUp)]
    [TestCase(429, "x", "api_key_spend_limit_exceeded", ModelRefusal.CreditUsedUp)]
    [TestCase(429, "x", "organization_usage_limit_exceeded", ModelRefusal.CreditUsedUp)]
    [TestCase(402, "x", "x", ModelRefusal.CreditUsedUp)]
    [TestCase(429, "requests", "rate_limit_exceeded", ModelRefusal.Other)]
    [TestCase(429, "rate_limit_error", "slow_down", ModelRefusal.Other)]
    [TestCase(400, "invalid_request_error", "x", ModelRefusal.BadRequest)]
    [TestCase(400, "invalid_request_error", "context_length_exceeded", ModelRefusal.TooLong)]
    [TestCase(400, "exceed_context_size_error", "x", ModelRefusal.TooLong)]
    public async Task OpenAis(int status, string type, string code, ModelRefusal refusal)
    {
        using var http = Answering(status,
            $$$"""{"error":{"message":"No.","type":"{{{type}}}","code":"{{{code}}}"}}""");
        var options = new OpenAIClientOptions
        {
            Endpoint = new Uri("http://127.0.0.1:1/v1"),
            Transport = new HttpClientPipelineTransport(http),
            RetryPolicy = new ClientRetryPolicy(maxRetries: 0)
        };
        using var model = new OpenAIClient(new ApiKeyCredential("test"), options).GetChatClient("any").AsIChatClient();

        Assert.That(ModelRefusals.Of(await FailAsync(model)), Is.EqualTo(refusal));
    }

    /// <summary>
    /// Ollama's cloud: the paid use that is over, a plan's limit and a busy minute. Its client drops the words of the
    /// last two, so they can't be told apart.
    /// </summary>
    [TestCase(402, "payment required", ModelRefusal.CreditUsedUp)]
    [TestCase(429, "you have reached your weekly usage limit, upgrade for higher limits", ModelRefusal.Other)]
    [TestCase(429, "too many requests", ModelRefusal.Other)]
    public async Task Ollamas(int status, string message, ModelRefusal refusal)
    {
        using var http = Answering(status, $$"""{"error":"{{message}}"}""");
        using var model = new OllamaApiClient(http, "any");

        var failure = await FailAsync(model);
        Assert.That(ModelRefusals.Of(failure), Is.EqualTo(refusal), $"{failure}");
    }

    /// <summary>What this model's client throws at one question.</summary>
    private static async Task<Exception> FailAsync(IChatClient model)
    {
        try
        {
            await model.GetResponseAsync([new ChatMessage(ChatRole.User, "hi")]);
        }
        catch (Exception failure)
        {
            return failure;
        }

        throw new AssertionException("The provider's client threw nothing.");
    }

    /// <summary>A line to a provider that answers everything with this, and reaches no network.</summary>
    private static HttpClient Answering(int status, string body) =>
        new(new OneAnswer((HttpStatusCode)status, body)) { BaseAddress = new Uri("http://127.0.0.1:1") };

    /// <summary>Gives the same answer to every request.</summary>
    private sealed class OneAnswer(HttpStatusCode status, string body) : HttpMessageHandler
    {
        /// <inheritdoc />
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken) => Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
                RequestMessage = request
            });
    }
}
