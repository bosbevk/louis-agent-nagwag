using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Starting.Sections.Finding;
using Nagwag.Bench.Cli.Warming;
using Nagwag.Packs.Watch;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Maybe;
using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Bench.Cli.Tests.Warming;

/// <summary>The program that finds people is loaded before the chat, and its absence costs the watch nothing.</summary>
public sealed class PersonFinderTests
{
    /// <summary>
    /// With no files there the log and the person read so once, before any photo, and the watch goes on.
    /// </summary>
    [Test]
    public async Task WithoutItsFiles_ItIsSaidAtOnce()
    {
        var log = new KeptLog();
        var said = new ConcurrentQueue<string>();
        await using var finder = new PersonFinder(new SpotterOptions(), new MaybePersonOptions(), NoFolder);

        var works = await finder.StartAsync(log, CancellationToken.None);
        finder.SayIn(said.Enqueue);
        var photo = new PhotoToSpot(1, new PictureToRead(new byte[] { 1 }, null), null);
        var answer = await finder.Fitted.Spotter.LookAsync(photo, CancellationToken.None);

        Assert.That((works, answer is NotSpotted), Is.EqualTo((false, true)));
        Assert.That(log.Lines.Single(), Does.StartWith("The person finder couldn't be started")
            .And.Not.Contain(NoFolder));
        Assert.That(said.Single(), Does.StartWith("The person finder isn't working."));
    }

    /// <summary>Where nothing looks by itself, or no photo may go to a model, none of it is loaded.</summary>
    [Test]
    public void WhereNothingLooks_ItIsNotNeeded()
    {
        Assert.That(PersonFinder.IsNeededBy(PackThatLooks(looks: false)), Is.False);
        Assert.That(PersonFinder.IsNeededBy(PackThatLooks(looks: true)), Is.True);
    }

    /// <summary>What a person set for somebody who only may be there reaches the watch.</summary>
    [Test]
    public async Task WhatWasSetForAMaybe_ReachesTheWatch()
    {
        var set = new MaybePersonOptions { LinesEvery = TimeSpan.FromSeconds(30) };

        await using var finder = new PersonFinder(new SpotterOptions(), set, NoFolder);

        Assert.That(finder.Fitted.Limits.Maybe,
            Is.EqualTo(MaybeLimits.Default with { LinesEvery = TimeSpan.FromSeconds(30) }));
    }

    private static string NoFolder => Path.Combine(Path.GetTempPath(), "no-such-program-folder", "program");

    /// <summary>A pack of an Eye nobody asks, that looks at photos by itself or doesn't.</summary>
    internal static WatchPack PackThatLooks(bool looks) => new(eye: null, PhotoLimits.Default, screen: null!,
        looks ? () => throw new InvalidOperationException("Nothing is read here.") : null, ReadingLimits.Default,
        EyeHealthLimits.Default, () => true, hasNoMotors: false, WakeLimits.Default, wakes: true);

    /// <summary>A log that keeps its lines, which come from another thread.</summary>
    private sealed class KeptLog : ILogger
    {
        /// <summary>What was written, in order.</summary>
        public ConcurrentQueue<string> Lines { get; } = new();

        /// <inheritdoc />
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        /// <inheritdoc />
        public bool IsEnabled(LogLevel logLevel) => true;

        /// <inheritdoc />
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Lines.Enqueue(formatter(state, exception));
    }
}
