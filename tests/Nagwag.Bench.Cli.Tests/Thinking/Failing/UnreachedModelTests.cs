using System.Net;
using System.Runtime.CompilerServices;
using LouisAgent.Core.Config;
using LouisAgent.Core.Llm.Failures;
using LouisAgent.Core.Llm.Providers;
using LouisAgent.Core.Llm.UsageMapping;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Bench.Cli.Thinking;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Bench.Cli.Tests.Thinking.Failing;

/// <summary>
/// A model that can't be reached, or that says nothing for a minute, leaves the person one plain sentence in the chat,
/// and the log what it was.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class UnreachedModelTests : ILlmProvider, IChatClient, ILogger
{
    private const string NotReached = "I couldn't reach my AI, so I can't answer now.";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private static readonly ChatOptions Chat = new()
    {
        Tools = [AIFunctionFactory.Create(() => "", nameof(PhotoTools.ShowPhoto))]
    };

    private readonly FakeTimeProvider _clock = new();
    private readonly List<string> _log = [];

    /// <summary>What the model does each time it is asked, in order. The last is done again.</summary>
    private Func<CancellationToken, IAsyncEnumerable<ChatResponseUpdate>>[] _answers = [];

    private int _asked;

    /// <summary>How often the program heard that the person got no answer.</summary>
    private int _unreached;

    /// <summary>Which model the last piece of an answer says it is of.</summary>
    private string? _model;

    /// <inheritdoc />
    public string Name => "unreached";

    /// <summary>A broken line is told plainly, with the watch's own state beside it only while it goes on.</summary>
    [TestCase(true, NotReached + " The watch goes on.")]
    [TestCase(false, NotReached)]
    public async Task ABrokenLine_IsToldPlainly(bool isWatching, string expected)
    {
        _answers = [_ => Break(new IOException("I/O exception", new HttpRequestException("10.0.0.1 refused")))];

        var said = await AskAsync(Chat, isWatching: isWatching);

        Assert.That((said, _unreached), Is.EqualTo((expected, 1)));
        // A warning would stand in the chat too, as would the framework's about a model with no name.
        Assert.That(_log.Single(), Does.StartWith("Information: the chat got no answer").And
            .Contain("(IOException, HttpRequestException)").And.Not.Contain("10.0.0.1"));
        Assert.That(_model, Is.EqualTo("any"));
    }

    /// <summary>Each whole sentence from before the line broke stays, and ours stands under it.</summary>
    [Test]
    public async Task ALineThatBreaksHalfway_KeepsWhatWasSaid()
    {
        _answers = [_ => Break(new IOException(), new TextContent("Good evening. It is a fi"))];

        Assert.That(await AskAsync(Chat), Does.Match($"^Good evening\\. ?\n\n{NotReached}$"));
    }

    /// <summary>An answer of which nothing came for a minute is ended, and not a moment sooner.</summary>
    [Test]
    public async Task AMinuteOfSilence_EndsTheAnswer()
    {
        _answers = [stop => WaitAsync(Timeout.InfiniteTimeSpan, stop)];

        var asking = AskAsync(Chat);
        _clock.Advance(TimeSpan.FromSeconds(59.9));
        await Task.Delay(50);
        Assert.That(asking.IsCompleted, Is.False);

        _clock.Advance(TimeSpan.FromSeconds(0.1));
        Assert.That(await asking.WaitAsync(Patience), Is.EqualTo(NotReached));
        Assert.That(_log, Has.One.Contains("(TimeoutException)"));
    }

    /// <summary>An answer that has begun may take as long as it likes, a thought nobody sees counted too.</summary>
    [Test]
    public async Task AnAnswerThatComesIn_IsNeverCutOff()
    {
        _answers = [stop => WaitAsync(TimeSpan.FromMinutes(5), stop, new TextReasoningContent("Let me see."))];

        var asking = AskAsync(Chat);
        _clock.Advance(TimeSpan.FromMinutes(4));
        await Task.Delay(50);
        Assert.That(asking.IsCompleted, Is.False);

        _clock.Advance(TimeSpan.FromMinutes(1));
        Assert.That((await asking.WaitAsync(Patience), _unreached), Is.EqualTo(("Good evening.", 0)));
    }

    /// <summary>A busy moment is asked again first, and the sentence comes only once that failed too.</summary>
    [TestCase(1, "Good evening.")]
    [TestCase(2, NotReached)]
    public async Task ABusyMoment_IsAskedAgainFirst(int busy, string expected)
    {
        var refused = new HttpRequestException("busy", null, HttpStatusCode.ServiceUnavailable);
        _answers = [.. Enumerable.Repeat(Break(refused), busy).Select(Always), Always(SayAsync("Good evening."))];

        Assert.That((await AskAsync(Chat), _asked), Is.EqualTo((expected, 2)));
    }

    /// <summary>A chat that no longer fits in the model is told as that, at once and with the way out.</summary>
    [Test]
    public async Task AChatThatGotTooLong_IsToldWithTheWayOut()
    {
        // As llama's server says it.
        var refused = new HttpRequestException("request (16507 tokens) exceeds the available context size", null,
            HttpStatusCode.BadRequest);
        _answers = [_ => Break(refused)];

        Assert.That(await AskAsync(Chat, isWatching: true),
            Is.EqualTo("This chat got too long for my AI. Close me and start me again for a new chat."));
        Assert.That(_asked, Is.EqualTo(1));
    }

    /// <summary>A person who stops the answer, and a limit that money sets, are told of as before.</summary>
    [Test]
    public async Task AStopAndAnAccountLimit_ComeThrough()
    {
        using var stop = new CancellationTokenSource();
        _answers = [token => WaitAsync(Timeout.InfiniteTimeSpan, token)];
        var asking = AskAsync(Chat, stop.Token);
        await stop.CancelAsync();
        Assert.That(async () => await asking.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());

        _answers = [_ => Break(new AccountLimitException(ModelFailure.AccountLimit("Your limit.", null)))];
        Assert.That(async () => await AskAsync(Chat), Throws.TypeOf<AccountLimitException>());
        Assert.That(_log, Is.Empty);
    }

    /// <summary>
    /// A call the model made before its line broke must not run as if the answer were whole, and the watch's own turn
    /// has its own words for a failure.
    /// </summary>
    [Test]
    public void ACutOffCall_AndTheWatchsTurn_StillFail()
    {
        _answers = [_ => Break(new IOException(), new FunctionCallContent("1", nameof(PhotoTools.ShowPhoto)))];
        Assert.That(async () => await AskAsync(Chat), Throws.TypeOf<IOException>());

        _answers = [_ => Break(new IOException())];
        Assert.That(async () => await AskAsync(new ChatOptions()), Throws.TypeOf<IOException>());
    }

    /// <summary>
    /// Where a program measures, the failure itself comes through at once, so it never counts as a wrong answer and the
    /// framework's own tries aren't multiplied.
    /// </summary>
    [Test]
    public void AMeasuredLine_Fails()
    {
        var refused = new HttpRequestException("busy", null, HttpStatusCode.ServiceUnavailable);
        _answers = [_ => Break(refused)];

        Assert.That(async () => await AskAsync(Chat, isMeasured: true), Throws.Exception.SameAs(refused));
        Assert.That(_asked, Is.EqualTo(1));
        Assert.That(_log, Is.Empty);
    }

    /// <inheritdoc />
    public IChatClient Create(LlmOptions options) => this;

    /// <inheritdoc />
    public IUsageMapper CreateUsageMapper() => throw new NotSupportedException();

    /// <inheritdoc />
    public IModelFailures CreateFailures(LlmOptions options) => new Busy();

    /// <inheritdoc />
    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();

    /// <inheritdoc />
    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        _answers[Math.Min(_asked++, _answers.Length - 1)](cancellationToken);

    /// <inheritdoc />
    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    /// <inheritdoc />
    public void Dispose()
    {
    }

    /// <inheritdoc />
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    /// <inheritdoc />
    public bool IsEnabled(LogLevel logLevel) => true;

    /// <inheritdoc />
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter) => _log.Add($"{logLevel}: {formatter(state, exception)}");

    private async Task<string> AskAsync(ChatOptions options, CancellationToken stop = default, bool isWatching = false,
        bool isMeasured = false)
    {
        _asked = 0;
        var provider = new UnshownThinkingProvider(this)
        {
            FindLog = () => this,
            Clock = _clock,
            IsWatching = () => isWatching,
            WhenUnreached = () => _unreached++,
            IsMeasured = isMeasured
        };
        var client = provider.Create(new LlmOptions { Model = "any", MaxRetries = 1 });
        var updates = await client.GetStreamingResponseAsync("who?", options, stop).ToListAsync(CancellationToken.None);
        _model = updates[^1].ModelId;
        return string.Concat(updates.Select(update => update.Text));
    }

    private static Func<CancellationToken, IAsyncEnumerable<ChatResponseUpdate>> Always(
        IAsyncEnumerable<ChatResponseUpdate> answer) => _ => answer;

    /// <summary>An answer that breaks with this failure, after these pieces.</summary>
    private static async IAsyncEnumerable<ChatResponseUpdate> Break(Exception failure, params AIContent[] before)
    {
        await Task.Yield();
        foreach (var piece in before) yield return new ChatResponseUpdate(ChatRole.Assistant, [piece]);
        throw failure;
    }

    /// <summary>An answer that stands still for so long after these pieces, and then says something.</summary>
    private async IAsyncEnumerable<ChatResponseUpdate> WaitAsync(TimeSpan time,
        [EnumeratorCancellation] CancellationToken stop, params AIContent[] before)
    {
        foreach (var piece in before) yield return new ChatResponseUpdate(ChatRole.Assistant, [piece]);
        await Task.Delay(time, _clock, stop);
        yield return new ChatResponseUpdate(ChatRole.Assistant, "Good evening.");
    }

    private static async IAsyncEnumerable<ChatResponseUpdate> SayAsync(string words)
    {
        await Task.Yield();
        yield return new ChatResponseUpdate(ChatRole.Assistant, words);
    }

    /// <summary>Takes a server that is busy for a moment for what it is, as a real provider does.</summary>
    private sealed class Busy : IModelFailures
    {
        public ModelFailure Of(Exception failure) =>
            failure is HttpRequestException { StatusCode: HttpStatusCode.ServiceUnavailable }
                ? ModelFailure.Transient
                : ModelFailure.Other;
    }
}
