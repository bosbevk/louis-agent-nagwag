using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Starting.Models;
using Nagwag.Bench.Cli.Warming;
using Nagwag.Testing.Clocks;

namespace Nagwag.Bench.Cli.Tests.Warming;

/// <summary>When the chosen model is asked, and what a model that doesn't answer costs the chat.</summary>
// Each test has a clock and a log of its own.
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class ModelWarmerTests
{
    private static readonly TimeSpan Every = TimeSpan.FromMinutes(4);

    /// <summary>Long enough for work that is due on the fake clock, and short enough to fail in a test run.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly DeadlineClock _clock = new(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
    private readonly KeptLog _log = new();

    /// <summary>It is asked as soon as the chat opens, and again once the time has passed, and not before.</summary>
    [Test]
    public async Task ItIsAskedAtOnce_AndAgainInTime()
    {
        using var model = new Model();
        await using var warmer = Make(model);

        warmer.Start();
        await UntilAsync(() => model.Asked == 1, "The first ask");
        await UntilAsync(() => _clock.CountSet(Every) == 1, "The wait after it");
        _clock.Advance(Every - TimeSpan.FromSeconds(1));
        Assert.That(model.Asked, Is.EqualTo(1));
        _clock.Advance(TimeSpan.FromSeconds(1));

        await UntilAsync(() => model.Asked == 2, "The second ask");
    }

    /// <summary>
    /// A model that can't be asked is one line in the log, which shows on no screen, and it is asked again later. One
    /// that answers again and then fails is told once more.
    /// </summary>
    [Test]
    public async Task AFailingModel_IsOneLineInTheLog_AndIsAskedAgain()
    {
        using var model = new Model { Fails = true };
        await using var warmer = Make(model);
        warmer.Start();

        await RoundsAsync(model, 3);
        var whileItFailed = _log.Lines.ToList();
        model.Fails = false;
        await RoundsAsync(model, 4);
        model.Fails = true;
        await RoundsAsync(model, 5);

        Assert.Multiple(() =>
        {
            Assert.That(whileItFailed, Has.Count.EqualTo(1));
            Assert.That(_log.Lines, Has.Count.EqualTo(2));
            Assert.That(_log.Lines.Select(line => line.Level), Is.All.EqualTo(LogLevel.Information));
            Assert.That(_log.Lines.Select(line => line.Text), Is.All.EqualTo(
                "The model couldn't be asked to get ready (HttpRequestException). The chat goes on, and it is asked " +
                "again later."));
        });
    }

    /// <summary>It ends with the chat, with a request still on its way, and nothing is asked after that.</summary>
    [Test]
    public async Task ItEndsWithTheChat_AndAsksNoMore()
    {
        using var model = new Model { Hangs = true };
        var warmer = Make(model);
        warmer.Start();
        await UntilAsync(() => model.Asked == 1, "The first ask");

        await warmer.DisposeAsync().AsTask().WaitAsync(Patience);
        _clock.Advance(Every + Every);

        Assert.Multiple(() =>
        {
            Assert.That(model.WasBrokenOff, Is.True);
            Assert.That(model.Asked, Is.EqualTo(1));
            Assert.That(_log.Lines, Is.Empty);
        });
    }

    private ModelWarmer Make(IChatClient model) =>
        new(model, WarmRequest.For(ChatProvider.Of("ollama")!, TimeSpan.FromMinutes(5)), Every, _clock, _log);

    /// <summary>Moves the clock until the model was asked this often and its wait after that began.</summary>
    private async Task RoundsAsync(Model model, int asked)
    {
        while (model.Asked < asked)
        {
            var waits = model.Asked;
            await UntilAsync(() => _clock.CountSet(Every) >= waits, "The wait after an ask");
            _clock.Advance(Every);
            await UntilAsync(() => model.Asked > waits, "The next ask");
        }

        await UntilAsync(() => _clock.CountSet(Every) >= asked, "The wait after the last ask");
    }

    /// <summary>Waits, in real time and no longer than a test may, until this is so.</summary>
    private static async Task UntilAsync(Func<bool> isSo, string what)
    {
        using var patience = new CancellationTokenSource(Patience);
        while (!isSo())
        {
            if (patience.IsCancellationRequested) Assert.Fail($"{what} never came.");
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None).ConfigureAwait(false);
        }
    }

    /// <summary>A model that answers, fails as an absent server does, or hangs until it is let go.</summary>
    private sealed class Model : IChatClient
    {
        private int _asked;

        public int Asked => Volatile.Read(ref _asked);

        public bool Fails { get; set; }

        public bool Hangs { get; init; }

        public bool WasBrokenOff { get; private set; }

        public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            var fails = Fails;
            Interlocked.Increment(ref _asked);
            if (fails) throw new HttpRequestException("No connection could be made.");
            if (!Hangs) return new ChatResponse();

            try
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                WasBrokenOff = true;
                throw;
            }

            return new ChatResponse();
        }

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            await Task.Yield();
            yield break;
        }

        public object? GetService(System.Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }

    /// <summary>A log that keeps each line with how loud it was.</summary>
    private sealed class KeptLog : ILogger
    {
        private readonly List<(LogLevel Level, string Text)> _lines = [];

        public IReadOnlyList<(LogLevel Level, string Text)> Lines
        {
            get
            {
                lock (_lines) return [.. _lines];
            }
        }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            lock (_lines) _lines.Add((logLevel, formatter(state, exception)));
        }
    }
}
