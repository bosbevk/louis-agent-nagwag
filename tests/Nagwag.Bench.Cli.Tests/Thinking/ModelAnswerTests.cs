using System.Net;
using System.Runtime.CompilerServices;
using LouisAgent.Core.Config;
using LouisAgent.Core.Llm.Providers;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.Thinking;

namespace Nagwag.Bench.Cli.Tests.Thinking;

/// <summary>
/// What comes back from a model through the program's provider: the answer and a signed thought as they came, no text
/// of any other thought, and no key in what a failure says.
/// </summary>
public sealed class ModelAnswerTests
{
    private const string Key = "marker-key";

    /// <summary>
    /// A thought with text and no signature is left out. A signed one stays for the history, and so does all else.
    /// </summary>
    [Test]
    public async Task AThoughtsText_IsLeftOut_AndTheRestStays([Values] bool streams)
    {
        AIContent[] sent =
        [
            new TextReasoningContent("a thought"),
            new TextReasoningContent("") { ProtectedData = "a-signature" },
            new TextReasoningContent("signed") { ProtectedData = "another-signature" },
            new TextContent("Hello."),
            new FunctionCallContent("1", "a_tool")
        ];

        var came = await AskAsync(new Answering(sent), streams);

        Assert.That(came, Is.EqualTo(sent[1..]));
    }

    /// <summary>What a server says of a failure is passed on with the key hidden, whichever error carries it.</summary>
    [Test]
    public void AFailureThatHoldsTheKey_IsToldWithoutIt([Values] bool streams)
    {
        var inside = new InvalidOperationException($"inside: {Key}");
        var failure = new HttpRequestException($"401: {Key} is no key here", inside, HttpStatusCode.Unauthorized);

        var told = Assert.CatchAsync(() => AskAsync(new Answering([], failure), streams));

        Assert.Multiple(() =>
        {
            Assert.That(told!.Message, Is.EqualTo("401: *** is no key here"));
            Assert.That((told as HttpRequestException)?.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(told.ToString().Contains(Key), Is.False);
        });
    }

    /// <summary>
    /// Any other failure is the one that came, since the framework tells by its kind whether to ask again.
    /// </summary>
    [Test]
    public void AnyOtherFailure_IsTheOneThatCame([Values] bool streams, [Values(Key, null)] string? key)
    {
        var failure = new HttpRequestException("503: busy");

        var told = Assert.CatchAsync(() => AskAsync(new Answering([], failure), streams, key));

        Assert.That(told, Is.SameAs(failure));
    }

    /// <summary>All that comes back from this model, asked through the program's provider.</summary>
    private static async Task<IReadOnlyList<AIContent>> AskAsync(ILlmProvider model, bool streams, string? key = Key)
    {
        using var client = new UnshownThinkingProvider(model).Create(new LlmOptions { ApiKey = key });
        if (!streams) return [.. (await client.GetResponseAsync([])).Messages.SelectMany(one => one.Contents)];

        var updates = await client.GetStreamingResponseAsync([]).ToListAsync();
        return [.. updates.SelectMany(one => one.Contents)];
    }

    /// <summary>A model that answers with these pieces, one an update, and then fails when given a failure.</summary>
    private sealed class Answering(IReadOnlyList<AIContent> pieces, Exception? failure = null)
        : ILlmProvider, IChatClient
    {
        public string Name => "answering";

        public IChatClient Create(LlmOptions options) => this;

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            CancellationToken cancellationToken = default) => failure is null
            ? Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, [.. pieces])))
            : Task.FromException<ChatResponse>(failure);

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            foreach (var piece in pieces) yield return new ChatResponseUpdate(ChatRole.Assistant, [piece]);
            await Task.Yield();
            if (failure is not null) throw failure;
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
