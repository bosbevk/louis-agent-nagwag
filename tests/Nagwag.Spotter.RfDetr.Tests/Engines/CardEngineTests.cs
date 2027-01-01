using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Pictures.Opening;
using Nagwag.Spotter.RfDetr.Engines;
using Nagwag.Spotter.RfDetr.Files;
using Nagwag.Spotter.RfDetr.Pieces;

namespace Nagwag.Spotter.RfDetr.Tests.Engines;

/// <summary>
/// The graphics card looks for as long as it works. Whatever becomes of it, no photo is lost: the processor looks at
/// that same one, and the card comes back by itself.
/// </summary>
public sealed class CardEngineTests
{
    /// <summary>With a card that works, it alone looks, at the view and five pieces.</summary>
    [Test]
    public async Task ACardThatWorks_Looks()
    {
        await using var rig = new CardRig();
        await rig.StartAsync();

        AssertLookedAt(await rig.LookAsync(), LookPieces.ForTheCard);

        Assert.That((rig.Cards.Single().Runs, rig.Processor.Runs), Is.EqualTo((6, 0)));
        Assert.That(rig.News, Is.EqualTo(new[] { CardNews.Used }));
    }

    /// <summary>A card that fails halfway through a photo, or gives no numbers, costs that photo nothing.</summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task ACardThatFailsAtAPhoto_HasTheProcessorLookAtTheSameOne(bool givesNoNumbers)
    {
        await using var rig = new CardRig();
        rig.OnMake = (_, card) => card.OnRun = run =>
        {
            if (run == 4 && !givesNoNumbers) throw new IOException();
            if (run == 4) card.Outputs.Dets[0] = float.NaN;
        };
        await rig.StartAsync();

        AssertLookedAt(await rig.LookAsync(), LookPieces.ForTheProcessor);

        Assert.That(rig.Processor.Runs, Is.EqualTo(3));
        Assert.That(rig.News, Is.EqualTo(new[] { CardNews.Used, CardNews.NotUsed }));
        Assert.That(rig.LastCause, Is.InstanceOf(givesNoNumbers ? typeof(InvalidDataException) : typeof(IOException)));
    }

    /// <summary>
    /// A run that hangs is waited for 0.6 s and no longer, and nothing more is opened on the card until it ends.
    /// </summary>
    [Test]
    public async Task ACardThatHangs_LosesNoPhoto_AndIsAloneUntilItEnds()
    {
        using var hangs = new ManualResetEventSlim();
        await using var rig = new CardRig();
        rig.OnMake = (making, card) => card.OnRun = _ =>
        {
            if (making == 1) hangs.Wait();
        };
        await rig.StartAsync();

        var look = rig.LookAsync();
        await rig.RunUntilAsync(() => look.IsCompleted);
        AssertLookedAt(await look, LookPieces.ForTheProcessor);
        Assert.That(rig.LastCause, Is.InstanceOf<TimeoutException>());

        rig.Clock.Advance(TimeSpan.FromMinutes(10));
        await Task.Delay(100);
        AssertLookedAt(await rig.LookAsync(), LookPieces.ForTheProcessor);
        Assert.That((rig.Makings.Count, rig.Cards.Single().IsLetGo), Is.EqualTo((1, false)));

        hangs.Set();
        await rig.RunUntilAsync(() => rig.News.Count == 3);
        Assert.That(rig.Cards.First().IsLetGo, Is.True);
        AssertLookedAt(await rig.LookAsync(), LookPieces.ForTheCard);
    }

    /// <summary>A card that fails at every photo, twenty times over, and each photo has its answer.</summary>
    [Test]
    public async Task TwentyFaultsInARow_LoseNoPhoto()
    {
        var soon = TimeSpan.FromSeconds(2);
        await using var rig = new CardRig(CardLimits.Default with { FirstPause = soon, LaterPause = soon });
        rig.OnMake = (_, card) => card.OnRun = _ => throw new IOException();
        await rig.StartAsync();

        for (var fault = 1; fault <= 20; fault++)
        {
            AssertLookedAt(await rig.LookAsync(), LookPieces.ForTheProcessor);
            await rig.RunUntilAsync(() => rig.News.Count == (2 * fault) + 1);
        }

        Assert.That(rig.Cards.SkipLast(1).Select(card => card.IsLetGo), Is.All.True);
    }

    /// <summary>One that worked a while is tried after 10 seconds, and one that hardly did after a minute.</summary>
    [TestCase(60, 10)]
    [TestCase(5, 60)]
    public async Task ACardThatStopped_IsTriedAgain(int workedFor, int triedAfter)
    {
        await using var rig = new CardRig();
        rig.OnMake = (making, card) => card.OnRun = _ =>
        {
            if (making == 1) throw new IOException();
        };
        await rig.StartAsync();
        rig.Clock.Advance(TimeSpan.FromSeconds(workedFor));

        await rig.LookAsync();
        var stopped = rig.Clock.GetUtcNow();
        await rig.RunUntilAsync(() => rig.News.Count == 3);

        Assert.That((rig.Makings.Last() - stopped).TotalSeconds,
            Is.GreaterThanOrEqualTo(triedAfter).And.LessThan(triedAfter + 30));
        AssertLookedAt(await rig.LookAsync(), LookPieces.ForTheCard);
    }

    /// <summary>A try that fails is told once, and the next one is a minute later.</summary>
    [Test]
    public async Task ACardThatCantStart_IsToldOnce_AndTriedOn()
    {
        await using var rig = new CardRig();
        rig.OnMake = (making, _) =>
        {
            if (making < 3) throw new IOException();
        };

        await rig.StartAsync();
        await rig.RunUntilAsync(() => rig.News.Count == 2);

        Assert.That(rig.News, Is.EqualTo(new[] { CardNews.NotUsed, CardNews.Used }));
        Assert.That(rig.Makings.ElementAt(2) - rig.Makings.ElementAt(1),
            Is.GreaterThanOrEqualTo(TimeSpan.FromMinutes(1)));
    }

    /// <summary>Files that aren't ours stay so, and are never tried again.</summary>
    [Test]
    public async Task FilesThatArentOurs_AreNotTriedAgain()
    {
        await using var rig = new CardRig();
        rig.OnMake = (_, _) => throw new PinnedFileException(PinnedFileFault.OtherFile, "one.dll");

        await rig.StartAsync();
        for (var minute = 0; minute < 5; minute++)
        {
            await Task.Delay(20);
            rig.Clock.Advance(TimeSpan.FromMinutes(1));
        }

        Assert.That((rig.Makings.Count, rig.News.Single()), Is.EqualTo((1, CardNews.NotUsed)));
        AssertLookedAt(await rig.LookAsync(), LookPieces.ForTheProcessor);
    }

    /// <summary>A start that hangs is waited for only so long, and the card is used once it is there.</summary>
    [Test]
    public async Task AStartThatHangs_IsLeft_AndUsedWhenItComes()
    {
        using var hangs = new ManualResetEventSlim();
        await using var rig = new CardRig();
        rig.OnMake = (_, _) => hangs.Wait();

        var start = rig.StartAsync();
        await rig.RunUntilAsync(() => start.IsCompleted);
        await start;
        Assert.That(rig.News, Is.EqualTo(new[] { CardNews.NotUsed }));

        hangs.Set();
        await rig.RunUntilAsync(() => rig.News.Count == 2);
        Assert.That(rig.Makings, Has.Count.EqualTo(1));
    }

    /// <summary>A start that was called off leaves nothing open on the card, however late it comes.</summary>
    [Test]
    public async Task AStartThatIsCalledOff_LeavesNothingOpen()
    {
        using var hangs = new ManualResetEventSlim();
        using var stop = new CancellationTokenSource();
        var rig = new CardRig { OnMake = (_, _) => hangs.Wait() };

        var start = rig.StartAsync(stop.Token);
        await stop.CancelAsync();
        Assert.That(async () => await start, Throws.InstanceOf<OperationCanceledException>());
        await rig.DisposeAsync();
        hangs.Set();

        await rig.RunUntilAsync(() => rig.Cards.Any(card => card.IsLetGo));
        Assert.That(rig.News, Is.Empty);
    }

    /// <summary>A look that is called off, and a photo that can't be opened, are no faults of the card's.</summary>
    [Test]
    public async Task ALookCalledOff_AndASpoiltPhoto_KeepTheCard()
    {
        using var stop = new CancellationTokenSource();
        await using var rig = new CardRig();
        rig.OnMake = (_, card) => card.OnRun = run =>
        {
            if (run == 2) stop.Cancel();
        };
        await rig.StartAsync();

        Assert.That(async () => await rig.LookAsync(stop: stop.Token), Throws.InstanceOf<OperationCanceledException>());
        var spoilt = new PictureToRead(new byte[] { 1, 2, 3 }, Strip: null);
        Assert.That(async () => await rig.LookAsync(spoilt), Throws.InstanceOf<PictureRefusedException>());

        AssertLookedAt(await rig.LookAsync(), LookPieces.ForTheCard);
        Assert.That((rig.Processor.Runs, rig.News.Single()), Is.EqualTo((0, CardNews.Used)));
    }

    /// <summary>Letting the spotter go lets both go, and nothing is tried any more.</summary>
    [Test]
    public async Task LettingGo_LetsBothGo()
    {
        var rig = new CardRig();
        await rig.StartAsync();

        await rig.DisposeAsync();

        Assert.That((rig.Cards.Single().IsLetGo, rig.Processor.IsLetGo), Is.EqualTo((true, true)));
    }

    /// <summary>The answer has its one person, and says it looked at these places.</summary>
    private static void AssertLookedAt(Spotted answer, LookPieces pieces)
    {
        Assert.That(answer.Looked.Select(one => one.Area), Is.EqualTo(pieces.All));
        Assert.That(answer.Boxes, Is.Not.Empty);
    }
}
