using System.Collections.Concurrent;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Recovery;
using Nagwag.Packs.Watch.Testing.Spotting;

namespace Nagwag.Packs.Watch.Tests.Spotting.Recovery;

/// <summary>
/// A spotter that hangs is left behind and another takes its place, so many times and no more, and none of it goes
/// unsaid.
/// </summary>
/// <remarks>
/// Each test has an instance of its own. A making that one leaves behind may only start once the next one runs, and
/// would take what that one lined up.
/// </remarks>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public class RecoveringSpotterTests
{
    /// <summary>The time a look gets here.</summary>
    private static readonly TimeSpan Longest = TimeSpan.FromSeconds(1);

    private readonly FakeTimeProvider _clock = new();
    private readonly ConcurrentQueue<(RecoveryNews What, Exception? Why)> _news = new();
    private readonly ConcurrentQueue<Func<CancellationToken, Task<ISpotter>>> _makes = new();
    private int _made;
    private bool _hearerThrows;

    /// <summary>With another one in its place it is a spotter like any other.</summary>
    [TestCaseSource(typeof(SpotterContract), nameof(SpotterContract.Cases))]
    public async Task ItKeepsTheContract(Func<ISpotter, PictureToRead, Task> check)
    {
        var spotter = Recovering(new HangingSpotter { Hangs = false });

        await check(spotter, SpotterPhotos.Photo(1).Picture);
    }

    /// <summary>With none to start with it makes one beside all else, and until then each look says so.</summary>
    [Test]
    public async Task WithNoneToStartWith_ItMakesOne()
    {
        var held = new TaskCompletionSource<ISpotter>();
        _makes.Enqueue(_ => held.Task);
        var spotter = Recovering(first: null);

        spotter.Prepare();
        spotter.Prepare();
        var before = await LookAsync(spotter);
        held.SetResult(new HangingSpotter { Hangs = false });
        var after = await LookOnceMadeAsync(spotter);

        Assert.That((WhyNot(before), WhyNot(after)), Is.EqualTo((SpotterFailure.Remaking, (SpotterFailure?)null)));
        Assert.That(_made, Is.EqualTo(1));
    }

    /// <summary>What becomes of the first one is told as soon as it is known, with no photo to look at.</summary>
    [TestCase(true, RecoveryNews.Remade)]
    [TestCase(false, RecoveryNews.NotMade)]
    public async Task WhatBecomesOfTheFirst_IsToldAtOnce(bool works, RecoveryNews expected)
    {
        if (works) _makes.Enqueue(_ => Working());
        await using var spotter = Recovering(first: null);

        spotter.Prepare();
        using var giveUp = new CancellationTokenSource(SpotterPhotos.Patience);
        while (_news.IsEmpty) await Task.Delay(TimeSpan.FromMilliseconds(5), giveUp.Token);

        Assert.That(_news.Single().What, Is.EqualTo(expected));
    }

    /// <summary>Somebody who waits hears how each making ended, and the next one begins without a pause.</summary>
    [Test]
    public async Task SomebodyWhoWaits_HearsHowItEnded_AndTriesAgainAtOnce()
    {
        _makes.Enqueue(_ => Task.FromException<ISpotter>(new IOException()));
        _makes.Enqueue(_ => Working());
        await using var spotter = Recovering(first: null);

        var first = await spotter.PrepareAsync(CancellationToken.None);
        var second = await spotter.PrepareAsync(CancellationToken.None);
        var third = await spotter.PrepareAsync(CancellationToken.None);

        Assert.That((first, second, third, _made), Is.EqualTo((false, true, true, 2)));
    }

    /// <summary>The look that hears of the hang says stuck, and soon a new spotter looks. Both are told.</summary>
    [Test]
    public async Task AHungSpotter_IsReplaced_AndSaid()
    {
        _makes.Enqueue(_ => Working());
        var spotter = Recovering(new HangingSpotter());

        var atTheHang = await HangAsync(spotter);
        var after = await LookOnceMadeAsync(spotter);

        Assert.That(WhyNot(atTheHang), Is.EqualTo(SpotterFailure.Stuck));
        Assert.That(after, Is.InstanceOf<Spotted>());
        Assert.That(_news.Select(news => news.What), Is.EqualTo(new[] { RecoveryNews.Hung, RecoveryNews.Remade }));
    }

    /// <summary>While another is made each look is told so at once, and waits for nothing.</summary>
    [Test]
    public async Task WhileAnotherIsMade_ALookSaysSoAtOnce()
    {
        var held = new TaskCompletionSource<ISpotter>();
        _makes.Enqueue(_ => held.Task);
        var spotter = Recovering(new HangingSpotter());
        await HangAsync(spotter);

        var look = LookAsync(spotter);

        Assert.That(look.IsCompleted, Is.True, "the look waited");
        Assert.That(WhyNot(await look), Is.EqualTo(SpotterFailure.Remaking));
    }

    /// <summary>The hung one keeps what it uses for as long as it hangs, and is let go once when it ends.</summary>
    [Test]
    public async Task TheHungOne_IsLetGoOnce_WhenItEnds()
    {
        _makes.Enqueue(_ => Working());
        var hung = new HangingSpotter();
        var spotter = Recovering(hung);
        await HangAsync(spotter);
        await LookOnceMadeAsync(spotter);
        Assert.That(hung.TimesLetGo, Is.Zero, "let go while a look was on it");

        hung.End();
        await hung.LetGo.WaitAsync(SpotterPhotos.Patience);
        await spotter.DisposeAsync();

        Assert.That(hung.TimesLetGo, Is.EqualTo(1));
    }

    /// <summary>One that can't be made is told with why, and tried again only after a pause.</summary>
    [Test]
    public async Task OneThatCantBeMade_IsSaid_AndTriedAgainAfterAPause()
    {
        var failure = new InvalidOperationException();
        _makes.Enqueue(_ => Task.FromException<ISpotter>(failure));
        _makes.Enqueue(_ => Working());
        var spotter = Recovering(new HangingSpotter());
        await HangAsync(spotter);
        await UntilToldAsync(spotter, RecoveryNews.NotMade);

        _clock.Advance(RecoveringSpotter.PauseAfterFailure - TimeSpan.FromMilliseconds(1));
        var beforeThePause = (NotSpotted)await LookAsync(spotter);
        var madeBefore = _made;
        _clock.Advance(TimeSpan.FromMilliseconds(1));
        var after = await LookOnceMadeAsync(spotter);

        Assert.That((beforeThePause.Why, beforeThePause.Cause), Is.EqualTo((SpotterFailure.Remaking, failure)));
        Assert.That(madeBefore, Is.EqualTo(1));
        Assert.That(after, Is.InstanceOf<Spotted>());
        Assert.That(_news, Does.Contain((RecoveryNews.NotMade, failure)));
    }

    /// <summary>A making that hangs is given up on too. What it still brings is let go, and never looks.</summary>
    [Test]
    public async Task AMakingThatHangs_IsGivenUpOn_AndItsLateSpotterLetGo()
    {
        var held = new TaskCompletionSource<ISpotter>();
        _makes.Enqueue(_ => held.Task);
        _makes.Enqueue(_ => Working());
        var late = new HangingSpotter();
        var spotter = Recovering(new HangingSpotter());
        await HangAsync(spotter);

        _clock.Advance(RecoveringSpotter.LongestMaking);
        await LookAsync(spotter);
        var told = _news.Last();
        held.SetResult(late);
        await late.LetGo.WaitAsync(SpotterPhotos.Patience);
        _clock.Advance(RecoveringSpotter.PauseAfterFailure);
        var after = await LookOnceMadeAsync(spotter);

        Assert.That((told.What, told.Why is TimeoutException), Is.EqualTo((RecoveryNews.NotMade, true)));
        Assert.That(after, Is.InstanceOf<Spotted>());
        Assert.That(late.TimesLetGo, Is.EqualTo(1));
    }

    /// <summary>
    /// With one more hanging than may be left behind, no other is made. It is told once, and each look says it.
    /// </summary>
    [Test]
    public async Task WhenTooManyHang_ItGivesUp_AndEachLookSaysSo()
    {
        var (spotter, _) = await GiveUpAsync();

        _clock.Advance(TimeSpan.FromHours(1));
        var looks = new[] { WhyNot(await LookAsync(spotter)), WhyNot(await LookAsync(spotter)) };

        Assert.That(looks, Is.All.EqualTo(SpotterFailure.GivenUp));
        Assert.That(_made, Is.EqualTo(RecoveringSpotter.MostHanging));
        Assert.That(_news.Count(news => news.What == RecoveryNews.GivenUp), Is.EqualTo(1));
        Assert.That(_news.Last().What, Is.EqualTo(RecoveryNews.GivenUp));
    }

    /// <summary>When one that hung comes back there is room again, and a new spotter looks.</summary>
    [Test]
    public async Task AfterGivingUp_OneThatComesBack_MakesRoomForAnother()
    {
        var (spotter, first) = await GiveUpAsync();
        _makes.Enqueue(_ => Working());

        first.End();
        await first.LetGo.WaitAsync(SpotterPhotos.Patience);
        var after = await LookOnceMadeAsync(spotter);

        Assert.That(after, Is.InstanceOf<Spotted>());
        Assert.That(_news.Last().What, Is.EqualTo(RecoveryNews.Remade));
    }

    /// <summary>Letting go lets the spotter in use go, and one that is still being made once it is there.</summary>
    [Test]
    public async Task LettingGo_LetsGoTheOneInUse_AndOneStillBeingMade()
    {
        var inUse = new HangingSpotter { Hangs = false };
        await Recovering(inUse).DisposeAsync();

        var held = new TaskCompletionSource<ISpotter>();
        _makes.Enqueue(_ => held.Task);
        var spotter = Recovering(new HangingSpotter());
        await HangAsync(spotter);
        await spotter.DisposeAsync().AsTask().WaitAsync(SpotterPhotos.Patience);
        var late = new HangingSpotter();
        held.SetResult(late);
        await late.LetGo.WaitAsync(SpotterPhotos.Patience);

        Assert.That((inUse.TimesLetGo, late.TimesLetGo), Is.EqualTo((1, 1)));
        Assert.That(async () => await LookAsync(spotter), Throws.InstanceOf<ObjectDisposedException>());
    }

    /// <summary>Told to forget, it passes that on to the spotter in use.</summary>
    [Test]
    public async Task Forget_ReachesTheOneInUse()
    {
        var inUse = new HangingSpotter { Hangs = false };
        var spotter = Recovering(inUse);

        ((ISpotter)spotter).Forget();

        Assert.That(inUse.Forgotten, Is.EqualTo(1));
    }

    /// <summary>
    /// Whoever hears the news may throw, a log on a full disk say. Each piece is still told, two at once too, and each
    /// look still answers.
    /// </summary>
    [Test]
    public async Task AHearerThatThrows_LosesNoNews_AndNoLook()
    {
        _hearerThrows = true;

        var (spotter, _) = await GiveUpAsync();
        var after = await LookAsync(spotter);

        Assert.That(WhyNot(after), Is.EqualTo(SpotterFailure.GivenUp));
        Assert.That(_news.Select(news => news.What), Is.EqualTo(new[]
        {
            RecoveryNews.Hung, RecoveryNews.Remade, RecoveryNews.Hung, RecoveryNews.Remade, RecoveryNews.Hung,
            RecoveryNews.GivenUp
        }));
    }

    /// <summary>One look at a photo, by a caller who stays.</summary>
    private static Task<SpotterAnswer> LookAsync(ISpotter spotter) =>
        spotter.LookAsync(SpotterPhotos.Photo(1), CancellationToken.None);

    /// <summary>Why the answer says it couldn't look, or none when it looked.</summary>
    private static SpotterFailure? WhyNot(SpotterAnswer answer) => (answer as NotSpotted)?.Why;

    /// <summary>A new spotter that answers at once.</summary>
    private static Task<ISpotter> Working() => Task.FromResult<ISpotter>(new HangingSpotter { Hangs = false });

    /// <summary>The spotter under test, which makes what the test lined up, in order.</summary>
    private RecoveringSpotter Recovering(ISpotter? first) => new(first, MakeNext, Longest, Hear, _clock);

    /// <summary>Notes a piece of news, and then throws where a test asks for that.</summary>
    private void Hear(RecoveryNews what, Exception? why)
    {
        _news.Enqueue((what, why));
        if (_hearerThrows)
            throw new IOException();
    }

    /// <summary>Makes the next one a test lined up.</summary>
    private Task<ISpotter> MakeNext(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _made);
        return _makes.TryDequeue(out var make)
            ? make(cancellationToken)
            : Task.FromException<ISpotter>(new InvalidOperationException("The test lined up no other."));
    }

    /// <summary>Hangs the first and each one made after it, until no other is made. It gives the first too.</summary>
    private async Task<(RecoveringSpotter Spotter, HangingSpotter First)> GiveUpAsync()
    {
        for (var each = 0; each < RecoveringSpotter.MostHanging; each++)
            _makes.Enqueue(_ => Task.FromResult<ISpotter>(new HangingSpotter()));
        var first = new HangingSpotter();
        var spotter = Recovering(first);
        await HangAsync(spotter).ConfigureAwait(false);
        for (var each = 0; each < RecoveringSpotter.MostHanging; each++)
        {
            await UntilToldAsync(spotter, RecoveryNews.Remade, times: each + 1).ConfigureAwait(false);
            await HangAsync(spotter).ConfigureAwait(false);
        }

        return (spotter, first);
    }

    /// <summary>
    /// Asks for a look that hangs, unless one runs already, and moves the clock until it counts as stuck. It gives the
    /// answer that says so.
    /// </summary>
    private async Task<SpotterAnswer> HangAsync(RecoveringSpotter spotter)
    {
        var look = LookAsync(spotter);
        _clock.Advance(Longest * BoundedSpotter.StuckAfterTimes);
        await look.WaitAsync(SpotterPhotos.Patience).ConfigureAwait(false);
        return await LookAsync(spotter).WaitAsync(SpotterPhotos.Patience).ConfigureAwait(false);
    }

    /// <summary>Asks until another spotter is there, which is made on another thread.</summary>
    private static async Task<SpotterAnswer> LookOnceMadeAsync(RecoveringSpotter spotter)
    {
        using var giveUp = new CancellationTokenSource(SpotterPhotos.Patience);
        var answer = await LookAsync(spotter).WaitAsync(giveUp.Token).ConfigureAwait(false);
        while (WhyNot(answer) is SpotterFailure.Remaking or SpotterFailure.GivenUp)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(5), giveUp.Token).ConfigureAwait(false);
            answer = await LookAsync(spotter).WaitAsync(giveUp.Token).ConfigureAwait(false);
        }

        return answer;
    }

    /// <summary>Asks until this was told so many times. A look that hangs is left as it is.</summary>
    private async Task UntilToldAsync(RecoveringSpotter spotter, RecoveryNews what, int times = 1)
    {
        using var giveUp = new CancellationTokenSource(SpotterPhotos.Patience);
        while (_news.Count(news => news.What == what) < times)
        {
            _ = LookAsync(spotter);
            await Task.Delay(TimeSpan.FromMilliseconds(5), giveUp.Token).ConfigureAwait(false);
        }
    }
}
