using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Bench.Cli.Warming;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Recovery;
using Nagwag.Spotter.RfDetr.Engines;
using Nagwag.Spotter.RfDetr.Files;
using Nagwag.Spotter.RfDetr.Warming;

namespace Nagwag.Bench.Cli.Tests.Warming;

/// <summary>The person reads once that nobody finds people for the watch, and once that it is mended.</summary>
public sealed class FinderNewsTests
{
    /// <summary>However often a start fails, it is said once, and again only after it worked in between.</summary>
    [Test]
    public void AFailure_IsSaidOnce_AndSoIsItsEnd()
    {
        var said = new List<string>();
        var news = new FinderNews();
        news.TellIn(NullLogger.Instance);
        news.SayIn(said.Add);

        news.Hear(RecoveryNews.Remade, null);
        Assert.That(said, Is.Empty, "a start that worked is no news");

        news.Hear(RecoveryNews.NotMade, new IOException());
        news.Hear(RecoveryNews.NotMade, new TimeoutException());
        news.Hear(RecoveryNews.GivenUp, null);
        news.Hear(RecoveryNews.Remade, null);

        Assert.That(said, Is.EqualTo(new[]
        {
            "The person finder isn't working. I'm still watching without it.", "The person finder is working again."
        }));
    }

    /// <summary>One that hung is replaced within seconds, so only what comes of that is worth a line.</summary>
    [Test]
    public void AHangThatMends_IsNotSaid()
    {
        var said = new List<string>();
        var news = new FinderNews();
        news.TellIn(NullLogger.Instance);
        news.SayIn(said.Add);

        news.Hear(RecoveryNews.Hung, null);
        news.Hear(RecoveryNews.Remade, null);

        Assert.That(said, Is.Empty);
    }

    /// <summary>A first look at an empty picture that failed is for the log alone, by the fault's name.</summary>
    [Test]
    public void AFirstLookThatFailed_IsOnlyLogged()
    {
        var log = new KeptLog();
        var said = new List<string>();
        var news = new FinderNews();
        news.TellIn(log);
        news.SayIn(said.Add);

        news.HearWarmUp(new WarmUpEnd(TimeSpan.FromSeconds(0.61), null, null));
        news.HearWarmUp(new WarmUpEnd(TimeSpan.FromSeconds(5), SpotterFailure.TooSlow, null));
        news.HearWarmUp(new WarmUpEnd(TimeSpan.Zero, SpotterFailure.Failed, new IOException("C:\\a folder")));

        Assert.That(said, Is.Empty);
        Assert.That(log.Lines, Is.EqualTo(new[]
        {
            "The person finder's first look, at an empty picture, went well after 610 ms (why: nothing to tell).",
            "The person finder's first look, at an empty picture, didn't come through after 5000 ms (why: TooSlow).",
            "The person finder's first look, at an empty picture, didn't come through after 0 ms (why: IOException)."
        }));
    }

    /// <summary>A card that stops is said once however often it is tried, and so is its coming back.</summary>
    [Test]
    public void ACardThatStops_IsSaidOnce_AndSoIsItsReturn()
    {
        var (log, said, news) = (new KeptLog(), new List<string>(), new FinderNews());
        news.TellIn(log);

        news.HearCard(CardNews.Used, null);
        news.SayIn(said.Add);
        Assert.That(said, Is.Empty, "a card that works is no news");

        news.HearCard(CardNews.NotUsed, new IOException("C:\\a folder"));
        news.HearCard(CardNews.NotUsed, new IOException("C:\\a folder"));
        news.HearCard(CardNews.Used, null);

        Assert.That(said, Is.EqualTo(new[]
        {
            "The graphics card stopped. RF-DETR now looks on the processor, with 2 pieces instead of 5.",
            "RF-DETR is back on the graphics card, with 5 pieces."
        }));
        Assert.That(log.Lines, Is.EqualTo(new[]
        {
            "The person finder looks on the graphics card, with 5 pieces (why: nothing to tell).",
            "The person finder looks on the processor, with 2 pieces (why: IOException).",
            "The person finder looks on the graphics card, with 5 pieces (why: nothing to tell)."
        }));
    }

    /// <summary>One that couldn't be used from the start is said once the chat is there, in words of its own.</summary>
    [Test]
    public void ACardThatCantBeUsed_IsSaidOnceTheChatIsThere()
    {
        var (said, news) = (new List<string>(), new FinderNews());
        news.TellIn(NullLogger.Instance);

        news.HearCard(CardNews.NotUsed, new PinnedFileException(PinnedFileFault.Missing, "one.dll"));
        news.SayIn(said.Add);

        Assert.That(said, Is.EqualTo(new[]
        {
            "RF-DETR can't use the graphics card. It looks on the processor, with 2 pieces instead of 5."
        }));
    }

    /// <summary>A log that keeps its lines.</summary>
    private sealed class KeptLog : ILogger
    {
        /// <summary>What was written, in order.</summary>
        public List<string> Lines { get; } = [];

        /// <inheritdoc />
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        /// <inheritdoc />
        public bool IsEnabled(LogLevel logLevel) => true;

        /// <inheritdoc />
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Lines.Add(formatter(state, exception));
    }
}
