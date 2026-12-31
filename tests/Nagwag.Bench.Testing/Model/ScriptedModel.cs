using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace Nagwag.Bench.Testing.Model;

/// <summary>
/// A model that thinks nothing: each time it is asked it gives the next reply the test wrote for it, and once those are
/// used up it says it is done, or fails. It keeps every request, the tools it was offered and the last result it read.
/// </summary>
public sealed class ScriptedModel : IChatClient
{
    private readonly Queue<Func<CancellationToken, Task<ChatResponse>>> _replies = [];

    /// <summary>How many calls its script holds so far.</summary>
    private int _calls;

    /// <summary>What it says when it has nothing to call.</summary>
    private static TextContent Done => new("Done.");

    /// <summary>
    /// What it answers a request for a first sight, which is kept out of its script, since that request runs beside
    /// the AI's own turn. Nobody until a test says otherwise, which is never told.
    /// </summary>
    public string FirstSight { get; set; } = """{"count":0,"who":"person","where":"middle","sure":true}""";

    /// <summary>What its answer about a first sight waits for; nothing until a test holds it back.</summary>
    public Func<CancellationToken, Task> BeforeFirstSight { get; init; } = _ => Task.CompletedTask;

    /// <summary>Every request for a first sight.</summary>
    public KeptRequests FirstSightRequests { get; } = new();

    /// <summary>
    /// Answers requests without a script, any number of them, as looks that go on and on need. What its task gives is
    /// the reply. Where it gives no task the request isn't its own, and the script answers it.
    /// </summary>
    public Func<IReadOnlyList<ChatMessage>, ChatOptions?, CancellationToken, Task<AIContent>?>? Standing { get; init; }

    /// <summary>The names of the tools the last request offered it.</summary>
    public IReadOnlyList<string> Offered { get; private set; } = [];

    /// <summary>What a call last came back with, as the model read it; empty while nothing has.</summary>
    public string LastRead { get; private set; } = "";

    /// <summary>Every request it was sent, and the settings its provider was handed.</summary>
    public KeptRequests Requests { get; } = new();

    /// <summary>
    /// The model of the Looking agent, where a test gives that agent one of its own, under the name its profile has;
    /// none, and this one plays both.
    /// </summary>
    public ScriptedModel? Looking { get; init; }

    /// <summary>The name it answers under, which is what its replies are priced by; its provider gives it.</summary>
    public string? Name { get; set; }

    /// <summary>The tokens it says each reply took; none, and what a request cost can't be known.</summary>
    public UsageDetails? Usage { get; init; }

    /// <summary>What goes wrong when it is asked and its script is used up; none, and it says it is done.</summary>
    public Func<Exception>? Failure { get; init; }

    /// <summary>
    /// Adds a reply to its script, one that makes these calls together. Each call gets the next number as its id, so
    /// two models with the same script write the same words.
    /// </summary>
    public void AddReply(params IEnumerable<FunctionCallContent> calls) => Add(Reply(
        [.. calls.Select(call => new FunctionCallContent($"call_{++_calls}", call.Name, call.Arguments))]));

    /// <summary>Adds one call as a late reply: it comes once the test gives this sign, and never before.</summary>
    public void AddReply(FunctionCallContent call, Task sign)
    {
        var reply = Reply([new FunctionCallContent($"call_{++_calls}", call.Name, call.Arguments)]);
        _replies.Enqueue(async stop =>
        {
            await sign.WaitAsync(stop);
            return reply;
        });
    }

    /// <summary>
    /// Adds a reply to its script that makes no call, and says it is done. It may give a reason why it ended there,
    /// such as that it had no room for more.
    /// </summary>
    public void AddDone(ChatFinishReason? because = null) => Add(Reply([Done], because));

    /// <summary>Adds a reply to its script that makes no call, and says these words.</summary>
    public void AddWords(string words) => Add(Reply([new TextContent(words)]));

    /// <summary>Adds the same as a late reply: it comes once the test gives this sign, and never before.</summary>
    public void AddWords(string words, Task sign) => _replies.Enqueue(async stop =>
    {
        await sign.WaitAsync(stop);
        return Reply([new TextContent(words)]);
    });

    /// <summary>
    /// Adds a time that no reply comes. Its request hangs until the test gives this sign, and is broken off then, as
    /// one is whose time is up, so what it cost is never known.
    /// </summary>
    public void AddHanging(Task sign) => _replies.Enqueue(async stop =>
    {
        await sign.WaitAsync(stop);
        throw new OperationCanceledException();
    });

    /// <summary>Forgets the last result, so an old one is never taken for a new one.</summary>
    public void ForgetLastRead() => LastRead = "";

    /// <inheritdoc />
    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        List<ChatMessage> sent = [.. messages];
        if (options?.ResponseFormat is ChatResponseFormatJson { SchemaName: nameof(FirstSight) })
        {
            FirstSightRequests.Keep(sent, options);
            await BeforeFirstSight(cancellationToken);
            var seen = Reply([new TextContent(FirstSight)]);
            (seen.ModelId, seen.Usage) = (Name, Usage);
            return seen;
        }

        if (Standing?.Invoke(sent, options, cancellationToken) is { } standing)
            return await AnswerAsStandingAsync(standing);

        Requests.Keep(sent, options);
        Offered = [.. (options?.Tools ?? []).Select(tool => tool.Name)];

        var result = sent.Last().Contents.OfType<FunctionResultContent>().LastOrDefault();
        LastRead = result?.Result?.ToString() ?? LastRead;

        var scripted = _replies.TryDequeue(out var next);
        if (!scripted && Failure is not null) throw Failure();

        var response = next is null ? Reply([Done]) : await next(cancellationToken);
        response.ModelId = Name;
        response.Usage = Usage;
        return response;
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var response = await GetResponseAsync(messages, options, cancellationToken);
        foreach (var update in response.ToChatResponseUpdates())
            yield return update;
    }

    /// <inheritdoc />
    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    /// <summary>It holds nothing to let go.</summary>
    public void Dispose()
    {
    }

    /// <summary>The reply of a request answered without the script, whose call gets the next id.</summary>
    private async Task<ChatResponse> AnswerAsStandingAsync(Task<AIContent> standing)
    {
        var content = await standing;
        if (content is FunctionCallContent call)
            content = new FunctionCallContent($"call_{Interlocked.Increment(ref _calls)}", call.Name, call.Arguments);

        var reply = Reply([content]);
        (reply.ModelId, reply.Usage) = (Name, Usage);
        return reply;
    }

    /// <summary>Adds a reply that comes at once.</summary>
    private void Add(ChatResponse reply) => _replies.Enqueue(_ => Task.FromResult(reply));

    /// <summary>One reply that holds this, and why it ended when it says so.</summary>
    private static ChatResponse Reply(IList<AIContent> contents, ChatFinishReason? because = null) =>
        new(new ChatMessage(ChatRole.Assistant, contents)) { FinishReason = because };
}
