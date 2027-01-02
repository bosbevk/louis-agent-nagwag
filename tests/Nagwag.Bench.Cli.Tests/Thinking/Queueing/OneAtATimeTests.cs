using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.Thinking.Queueing;
using Nagwag.Packs.Watch.Reading.Turns;

namespace Nagwag.Bench.Cli.Tests.Thinking.Queueing;

/// <summary>A model on this computer answers one question at a time, whichever agent asks.</summary>
public sealed class OneAtATimeTests
{
    private static readonly TimeSpan Soon = TimeSpan.FromSeconds(20);

    private readonly QuestionLine _line = new();

    /// <summary>The next question goes out once the one before is answered, in the order they came.</summary>
    [Test]
    public async Task TwoClients_AskInTheOrderTheyCame()
    {
        var model = new HeldModel();
        using var looking = new OneAtATimeClient(model, _line);
        using var manager = new OneAtATimeClient(model, _line);

        var look = looking.GetResponseAsync("look");
        var story = looking.GetResponseAsync("story");
        var words = Task.Run(async () => await manager.GetStreamingResponseAsync("words").ToChatResponseAsync());
        var before = model.Asked.ToArray();
        model.Answer();
        await look.WaitAsync(Soon);
        model.Answer(times: 2);
        await Task.WhenAll(story, words).WaitAsync(Soon);

        Assert.That(before, Is.EqualTo(new[] { "look" }));
        Assert.That(model.Asked, Is.EqualTo(new[] { "look", "story", "words" }));
        Assert.That(model.MostAtOnce, Is.EqualTo(1));
    }

    /// <summary>A question that fails, or that nobody waits for any more, leaves the place to the next.</summary>
    [Test]
    public async Task AQuestionThatEndsBadly_HoldsNobodyUp()
    {
        var model = new HeldModel();
        using var client = new OneAtATimeClient(model, _line);
        using var stop = new CancellationTokenSource();

        var first = client.GetResponseAsync("first", cancellationToken: stop.Token);
        var waiting = client.GetResponseAsync("waiting", cancellationToken: stop.Token);
        var next = client.GetResponseAsync("next");
        await stop.CancelAsync();
        Assert.That(async () => await first.WaitAsync(Soon), Throws.InstanceOf<OperationCanceledException>());
        Assert.That(async () => await waiting.WaitAsync(Soon), Throws.InstanceOf<OperationCanceledException>());
        model.Answer();
        await next.WaitAsync(Soon);

        Assert.That(model.Asked, Is.EqualTo(new[] { "first", "next" }));
    }

    /// <summary>
    /// A first look that lets one question go and asks another is still that look, so nothing that waits comes between.
    /// </summary>
    [Test]
    public async Task AFirstLookThatLetsAQuestionGo_KeepsItsPlace()
    {
        var model = new HeldModel();
        using var client = new OneAtATimeClient(model, _line);
        using var older = new CancellationTokenSource();
        Task packet = Task.CompletedTask;

        var look = FirstInLine.RunAsync(async () =>
        {
            var empty = client.GetResponseAsync("empty photo", cancellationToken: older.Token);
            using (ExecutionContext.SuppressFlow()) packet = Task.Run(() => client.GetResponseAsync("packet"));
            await older.CancelAsync();
            await empty.ContinueWith(_ => { }, TaskScheduler.Default);
            return await client.GetResponseAsync("newer photo");
        });
        using var over = new CancellationTokenSource(Soon);
        while (model.Asked.Count < 2) await Task.Delay(TimeSpan.FromMilliseconds(5), over.Token);
        model.Answer(times: 2);
        await Task.WhenAll(look, packet).WaitAsync(Soon);

        Assert.That(model.Asked, Is.EqualTo(new[] { "empty photo", "newer photo", "packet" }));
    }

    /// <summary>
    /// A first look gives its answer while its last question is still open, and keeps its place until that is answered.
    /// </summary>
    [Test]
    public async Task AFirstLookWithAQuestionOpen_KeepsItsPlace()
    {
        var model = new HeldModel();
        using var client = new OneAtATimeClient(model, _line);
        Task packet = Task.CompletedTask;

        var look = FirstInLine.RunAsync(async () =>
        {
            var photo = client.GetResponseAsync("photo");
            using (ExecutionContext.SuppressFlow()) packet = Task.Run(() => client.GetResponseAsync("packet"));
            await photo;
            return new OpenLook(client.GetResponseAsync("hands"));
        }, first => first.Hands);
        model.Answer();
        var told = await look.WaitAsync(Soon);
        var wasOpen = !told.Hands.IsCompleted;
        model.Answer(times: 2);
        await Task.WhenAll(told.Hands, packet).WaitAsync(Soon);

        Assert.That(wasOpen, Is.True, "the look's answer waits for no hands");
        Assert.That(model.Asked, Is.EqualTo(new[] { "photo", "hands", "packet" }));
    }

    /// <summary>A look that gave its answer, with one question still open.</summary>
    private sealed record OpenLook(Task Hands);

    /// <summary>A model that answers only when the test says so, and counts how many ask it at once.</summary>
    private sealed class HeldModel : IChatClient
    {
        private readonly SemaphoreSlim _answers = new(0);
        private readonly ConcurrentQueue<string> _asked = new();
        private readonly ConcurrentQueue<int> _atOnce = new();
        private int _now;

        /// <summary>What it was asked, in order.</summary>
        public IReadOnlyList<string> Asked => [.. _asked];

        /// <summary>The most questions it had at the same time.</summary>
        public int MostAtOnce => _atOnce.Max();

        /// <summary>It may answer this many more.</summary>
        public void Answer(int times = 1) => _answers.Release(times);

        /// <inheritdoc />
        public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            _asked.Enqueue(messages.Single().Text);
            _atOnce.Enqueue(Interlocked.Increment(ref _now));
            try
            {
                await _answers.WaitAsync(cancellationToken);
                return new ChatResponse(new ChatMessage(ChatRole.Assistant, "yes"));
            }
            finally
            {
                Interlocked.Decrement(ref _now);
            }
        }

        /// <inheritdoc />
        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            foreach (var update in (await GetResponseAsync(messages, options, cancellationToken))
                     .ToChatResponseUpdates())
                yield return update;
        }

        /// <inheritdoc />
        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        /// <inheritdoc />
        public void Dispose() => _answers.Dispose();
    }
}
