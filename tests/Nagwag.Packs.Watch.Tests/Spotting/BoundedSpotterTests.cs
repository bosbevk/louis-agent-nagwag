using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Packs.Watch.Testing.Spotting;

namespace Nagwag.Packs.Watch.Tests.Spotting;

/// <summary>
/// One look at a time and never longer than its time: what can't be looked at is said, and is never read as nobody.
/// </summary>
public class BoundedSpotterTests
{
    /// <summary>The time a look gets here.</summary>
    private static readonly TimeSpan Longest = TimeSpan.FromSeconds(1);

    /// <summary>The smallest step the tests move the clock by to stand just before a bound.</summary>
    private static readonly TimeSpan Instant = TimeSpan.FromMilliseconds(1);

    /// <summary>How long the slow look of the tests takes.</summary>
    private static readonly TimeSpan Slow = TimeSpan.FromSeconds(5);

    /// <summary>A look that doesn't end in any test.</summary>
    private static readonly TimeSpan NeverEnds = TimeSpan.FromHours(1);

    /// <summary>A look that fails says so, with its cause, and never answers with no boxes.</summary>
    [Test]
    public async Task ALookThatFails_IsNotSpotted_NeverAnEmptyList()
    {
        var clock = new FakeTimeProvider();
        var failure = new InvalidOperationException();
        var spotter = new BoundedSpotter(new PretendSpotter(clock) { Failure = failure }, Longest, clock);

        var answer = await Look(spotter, 7).WaitAsync(SpotterPhotos.Patience);

        var expected = new NotSpotted(7, SpotterPhotos.Taken, SpotterFailure.Failed, failure);
        Assert.That(answer, Is.EqualTo(expected));
    }

    /// <summary>A look that hasn't ended in its time is too slow, and is told to stop.</summary>
    [Test]
    public async Task ALookOverItsTime_IsTooSlow()
    {
        var clock = new FakeTimeProvider();
        var seen = new SeenSpotter(new PretendSpotter(clock) { TakesToLook = Slow });
        var spotter = new BoundedSpotter(seen, Longest, clock);
        var answer = Look(spotter, 1);
        var look = await seen.FirstLook.WaitAsync(SpotterPhotos.Patience);

        clock.Advance(Longest - Instant);
        Assert.That(answer.IsCompleted, Is.False, "given up on before its time");
        clock.Advance(Instant);

        var expected = new NotSpotted(1, SpotterPhotos.Taken, SpotterFailure.TooSlow, null);
        Assert.That(await answer.WaitAsync(SpotterPhotos.Patience), Is.EqualTo(expected));
        Assert.That(
            async () => await look.WaitAsync(SpotterPhotos.Patience),
            Throws.InstanceOf<OperationCanceledException>(), "the look was never told to stop");
    }

    /// <summary>Nothing waits in line: a second photo hears busy at once and is never looked at.</summary>
    [Test]
    public async Task ASecondPhoto_IsBusyAtOnce_AndNeverReachesTheSpotter()
    {
        var clock = new FakeTimeProvider();
        var pretend = new PretendSpotter(clock) { TakesToLook = Slow };
        var seen = new SeenSpotter(pretend);
        var spotter = new BoundedSpotter(seen, Longest, clock);
        _ = Look(spotter, 1);
        await seen.FirstLook.WaitAsync(SpotterPhotos.Patience);

        var second = Look(spotter, 2);

        Assert.That(second.IsCompleted, Is.True, "the second photo waited");
        Assert.That(WhyNot(await second), Is.EqualTo(SpotterFailure.Busy));
        Assert.That(pretend.Asked, Is.EqualTo(new long[] { 1 }));
    }

    /// <summary>A look that doesn't listen keeps its place until it really ends, and only then.</summary>
    [Test]
    public async Task AfterTooSlow_ThePlaceStaysTakenUntilTheLookEnds()
    {
        var clock = new FakeTimeProvider();
        var pretend = new PretendSpotter(clock) { TakesToLook = Slow, IgnoresStop = true };
        var seen = new SeenSpotter(pretend);
        var spotter = new BoundedSpotter(seen, Longest, clock);
        var first = Look(spotter, 1);
        var look = await seen.FirstLook.WaitAsync(SpotterPhotos.Patience);
        clock.Advance(Longest);
        Assert.That(WhyNot(await first.WaitAsync(SpotterPhotos.Patience)), Is.EqualTo(SpotterFailure.TooSlow));

        var whileItRuns = await Look(spotter, 2).WaitAsync(SpotterPhotos.Patience);
        clock.Advance(Slow - Longest);
        await look.WaitAsync(SpotterPhotos.Patience);
        pretend.TakesToLook = TimeSpan.Zero;
        var afterIt = await LookOnceFree(spotter, 3);

        Assert.That(WhyNot(whileItRuns), Is.EqualTo(SpotterFailure.Busy));
        Assert.That(afterIt, Is.InstanceOf<Spotted>());
    }

    /// <summary>A look that has run ten times its time is stuck, which a caller can tell from busy.</summary>
    [Test]
    public async Task ALookThatNeverEnds_IsStuck()
    {
        var clock = new FakeTimeProvider();
        var pretend = new PretendSpotter(clock) { TakesToLook = NeverEnds, IgnoresStop = true };
        var spotter = new BoundedSpotter(pretend, Longest, clock);
        var first = Look(spotter, 1);
        clock.Advance(Longest);
        Assert.That(WhyNot(await first.WaitAsync(SpotterPhotos.Patience)), Is.EqualTo(SpotterFailure.TooSlow));

        clock.Advance((Longest * BoundedSpotter.StuckAfterTimes) - Longest - Instant);
        var justBefore = await Look(spotter, 2).WaitAsync(SpotterPhotos.Patience);
        clock.Advance(Instant);
        var atTenTimes = await Look(spotter, 3).WaitAsync(SpotterPhotos.Patience);

        Assert.That(WhyNot(justBefore), Is.EqualTo(SpotterFailure.Busy));
        Assert.That(WhyNot(atTenTimes), Is.EqualTo(SpotterFailure.Stuck));
    }

    /// <summary>
    /// A caller who leaves hears a cancel and the look is told to stop. One who had already left is never looked for.
    /// </summary>
    [Test]
    public async Task ACallerWhoLeaves_StopsTheLook_AndIsNoFailure()
    {
        var clock = new FakeTimeProvider();
        var pretend = new PretendSpotter(clock) { TakesToLook = Slow };
        var seen = new SeenSpotter(pretend);
        var spotter = new BoundedSpotter(seen, Longest, clock);
        using var leaving = new CancellationTokenSource();
        var answer = spotter.LookAsync(SpotterPhotos.Photo(1), leaving.Token);
        var look = await seen.FirstLook.WaitAsync(SpotterPhotos.Patience);

        await leaving.CancelAsync();

        Assert.That(
            async () => await answer.WaitAsync(SpotterPhotos.Patience),
            Throws.InstanceOf<OperationCanceledException>());
        Assert.That(
            async () => await look.WaitAsync(SpotterPhotos.Patience),
            Throws.InstanceOf<OperationCanceledException>(), "the look was never told to stop");
        Assert.That(
            async () => await spotter.LookAsync(SpotterPhotos.Photo(2), leaving.Token),
            Throws.InstanceOf<OperationCanceledException>());
        Assert.That(pretend.Asked, Is.EqualTo(new long[] { 1 }));
    }

    /// <summary>A time-out or a cancel the look throws by itself is a failure, not the wrapper's too slow.</summary>
    [TestCase(typeof(TimeoutException))]
    [TestCase(typeof(OperationCanceledException))]
    public async Task ATimeoutOfItsOwn_IsFailed_NotTooSlow(Type thrown)
    {
        var clock = new FakeTimeProvider();
        var failure = (Exception)Activator.CreateInstance(thrown)!;
        var spotter = new BoundedSpotter(new PretendSpotter(clock) { Failure = failure }, Longest, clock);

        var answer = await Look(spotter, 1).WaitAsync(SpotterPhotos.Patience);

        Assert.That(WhyNot(answer), Is.EqualTo(SpotterFailure.Failed));
        Assert.That(((NotSpotted)answer).Cause, Is.InstanceOf(thrown));
    }

    /// <summary>Letting go waits for the look that runs, two seconds at most, and takes no new one.</summary>
    [Test]
    public async Task LettingGo_WaitsForTheLook_AtMostTwoSeconds()
    {
        var clock = new FakeTimeProvider();
        var pretend = new PretendSpotter(clock) { TakesToLook = NeverEnds, IgnoresStop = true };
        var spotter = new BoundedSpotter(pretend, Longest, clock);
        var first = Look(spotter, 1);
        clock.Advance(Longest);
        await first.WaitAsync(SpotterPhotos.Patience);

        var lettingGo = spotter.DisposeAsync().AsTask();
        clock.Advance(TimeSpan.FromSeconds(2) - Instant);
        Assert.That(lettingGo.IsCompleted, Is.False, "let go while a look ran, before its two seconds");
        clock.Advance(Instant);

        await lettingGo.WaitAsync(SpotterPhotos.Patience);
        Assert.That(async () => await Look(spotter, 2), Throws.InstanceOf<ObjectDisposedException>());
    }

    /// <summary>Letting go asks the look that runs to stop, so one that listens ends at once.</summary>
    [Test]
    public async Task LettingGo_AsksTheRunningLookToStop()
    {
        var clock = new FakeTimeProvider();
        var seen = new SeenSpotter(new PretendSpotter(clock) { TakesToLook = NeverEnds });
        var spotter = new BoundedSpotter(seen, TimeSpan.FromMinutes(1), clock);
        _ = Look(spotter, 1);
        var look = await seen.FirstLook.WaitAsync(SpotterPhotos.Patience);

        var lettingGo = spotter.DisposeAsync().AsTask();

        Assert.That(
            async () => await look.WaitAsync(SpotterPhotos.Patience),
            Throws.InstanceOf<OperationCanceledException>(), "the look was never told to stop");
        await lettingGo.WaitAsync(SpotterPhotos.Patience);
    }

    /// <summary>A time that is none, or so long that a hung look would never be noticed, is refused.</summary>
    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(-0.001)]
    [TestCase(3600.001)]
    [TestCase(double.MaxValue)]
    public void ATimeThatLimitsNothing_IsRefused(double seconds)
    {
        var clock = new FakeTimeProvider();
        var longest = seconds >= TimeSpan.MaxValue.TotalSeconds ? TimeSpan.MaxValue : TimeSpan.FromSeconds(seconds);

        Assert.That(
            () => new BoundedSpotter(new PretendSpotter(clock), longest, clock),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("longest"));
    }

    /// <summary>Told to forget, it passes that on to the spotter under it, a look running or not.</summary>
    [Test]
    public async Task Forget_ReachesTheSpotter_WhileItLooks()
    {
        var clock = new FakeTimeProvider();
        var pretend = new PretendSpotter(clock) { TakesToLook = Slow };
        var spotter = new BoundedSpotter(pretend, Longest, clock);
        _ = Look(spotter, 1);

        ((ISpotter)spotter).Forget();

        Assert.That(pretend.Forgotten, Is.EqualTo(1));
    }

    /// <summary>Asks for a look at the photo with this number, by a caller who stays.</summary>
    private static Task<SpotterAnswer> Look(ISpotter spotter, long number) =>
        spotter.LookAsync(SpotterPhotos.Photo(number), CancellationToken.None);

    /// <summary>Why the answer says it couldn't look, or none when it looked.</summary>
    private static SpotterFailure? WhyNot(SpotterAnswer answer) => (answer as NotSpotted)?.Why;

    /// <summary>
    /// Asks until the place is free. The wrapper hears of an ended look on another thread, a moment after the look.
    /// </summary>
    private static async Task<SpotterAnswer> LookOnceFree(ISpotter spotter, long number)
    {
        using var giveUp = new CancellationTokenSource(SpotterPhotos.Patience);
        var answer = await Look(spotter, number).WaitAsync(giveUp.Token);
        while (WhyNot(answer) is SpotterFailure.Busy or SpotterFailure.Stuck)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(5), giveUp.Token);
            answer = await Look(spotter, number).WaitAsync(giveUp.Token);
        }

        return answer;
    }

    /// <summary>
    /// Hands the first look's own task to the test, once the spotter under it has started its wait on the clock.
    /// </summary>
    private sealed class SeenSpotter(ISpotter inner) : ISpotter
    {
        private readonly TaskCompletionSource<Task<SpotterAnswer>> _first =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>The first look there was.</summary>
        public Task<Task<SpotterAnswer>> FirstLook => _first.Task;

        /// <inheritdoc />
        public Task<SpotterAnswer> LookAsync(PhotoToSpot photo, CancellationToken cancellationToken)
        {
            var look = inner.LookAsync(photo, cancellationToken);
            _first.TrySetResult(look);
            return look;
        }
    }
}
