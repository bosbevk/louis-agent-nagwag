using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Looks;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Closer;

/// <summary>
/// When there is no closer look: what the AI is told, whether a look was used, and that nothing goes to any model.
/// The looks are one count with the questions, and quiet ends them.
/// </summary>
public sealed class CloserRefusalTests
{
    private const string LookFirst =
        "There is no picture yet to look closer at. Call LookNow first, without a question.";

    private const string NeedsQuestion =
        "Nobody looked, and no look was used. Say in a question what you want to know about the place.";

    private const string NoPlaces = "Nobody looked, and no look was used. No place in LookNow's picture was marked, " +
                                    "so ask LookNow your question instead.";

    private const string NotAPlace = "Nobody looked, and no look was used. No place has that label. Choose one of " +
                                     "these: man 1, man 2, A.";

    private const string Named = "Places you can look closer at with LookCloser, by their labels: man 1, man 2, A.";

    private const string UsedUp = "You have no look left for this time.";

    private const string Question = "What is in his right hand?";

    /// <summary>The first look names the places that can be looked at, and none when nothing is marked.</summary>
    [Test]
    public async Task TheFirstLook_NamesThePlaces()
    {
        using var marked = MarkedTurn.Begin(looks: 4, new KeptCutter().Cut);
        using var unmarked = new LookRig(looks: 4);
        unmarked.Say(LookRig.Reading);

        var told = await marked.LookAsync();
        var plain = await unmarked.LookAsync();

        Assert.Multiple(() =>
        {
            Assert.That(told, Does.Contain($"\n{Named}\nYou can ask about this same picture again."));
            Assert.That(plain, Does.Not.Contain("LookCloser"));
        });
    }

    /// <summary>A closer look before the first look is told to look first, and uses nothing up.</summary>
    [Test]
    public async Task BeforeTheFirstLook_ItIsToldToLook()
    {
        using var rig = MarkedTurn.Begin(looks: 3, new KeptCutter().Cut);

        var told = await rig.CloserAsync("man 1");

        Assert.That((told, rig.Model.Asks.Count, rig.Camera.Asks), Is.EqualTo((LookFirst, 0, 0)));
        await rig.LookAsync();
        await ThenARightCallGoesThrough(rig);
    }

    /// <summary>A closer look while the photo is still being read waits for that, and uses nothing up.</summary>
    [Test]
    public async Task WhileThePhotoIsRead_ItIsToldToWait()
    {
        using var rig = new LookRig(looks: 3, MarkedTurn.Places, new KeptCutter().Cut);
        rig.Camera.Still = ReadingTry.Sized(2304, 1296).ToArray();
        var reading = new TaskCompletionSource<ChatResponse>();
        rig.Give(() => reading.Task);
        var first = rig.LookAsync();
        await rig.Camera.UntilAsync(() => rig.Model.Asks.Count == 1, "The reading");

        var told = await rig.CloserAsync("man 1");

        Assert.That(told, Does.StartWith("Your picture isn't read yet."));
        Assert.That(rig.Model.Asks, Has.Count.EqualTo(1));
        reading.SetResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, MarkedTurn.Reading)));
        await first;
        await ThenARightCallGoesThrough(rig);
    }

    /// <summary>A call with no question, or with a label nothing has, is told why and uses nothing up.</summary>
    [TestCase("man 1", "   ", NeedsQuestion, TestName = "WithNoQuestion_NobodyLooks")]
    [TestCase("man 7", Question, NotAPlace, TestName = "AtALabelNothingHas_NobodyLooks")]
    [TestCase("", Question, NotAPlace, TestName = "AtNoLabel_NobodyLooks")]
    public async Task ACallThatCantLook_CostsNothing(string place, string question, string why)
    {
        var cutter = new KeptCutter();
        using var rig = await MarkedTurn.LookedAsync(looks: 3, cutter);

        var told = await rig.CloserAsync(place, question);

        Assert.That((told, rig.Model.Asks.Count, cutter.Orders.Count), Is.EqualTo((why, 1, 0)));
        await ThenARightCallGoesThrough(rig);
    }

    /// <summary>With nothing marked there is nothing to choose, and the AI may still ask its question.</summary>
    [Test]
    public async Task WithNothingMarked_ItIsToldToAsk()
    {
        var cutter = new KeptCutter();
        using var rig = new LookRig(looks: 3, cut: cutter.Cut);
        rig.Say(LookRig.Reading);
        await rig.LookAsync();

        var told = await rig.CloserAsync("man 1");

        Assert.That((told, rig.Model.Asks.Count, cutter.Orders.Count), Is.EqualTo((NoPlaces, 1, 0)));
        rig.Say(LookRig.Answer);
        Assert.That(await rig.LookAsync(Question), Does.EndWith("Looks left: 1."));
    }

    /// <summary>A turn that saw nothing, or is over, has no picture to look closer at.</summary>
    [Test]
    public async Task WithNoPictureToGoBy_NobodyLooks([Values] bool isOver)
    {
        var cutter = new KeptCutter();
        using var rig = new LookRig(looks: 3, MarkedTurn.Places, cutter.Cut);
        using var stop = new CancellationTokenSource();
        rig.Say(isOver ? LookRig.Reading : "no form");
        await rig.LookAsync(stop: stop.Token);
        if (isOver) await stop.CancelAsync();

        var told = await rig.CloserAsync("man 1", stop: stop.Token);

        Assert.That(told, Does.StartWith("No new picture was taken."));
        Assert.That((rig.Model.Asks.Count, cutter.Orders.Count), Is.EqualTo((1, 0)));
    }

    /// <summary>
    /// A question and a closer look use the same looks, one each, and the next call sends nothing to anybody.
    /// </summary>
    [Test]
    public async Task QuestionsAndCloserLooks_AreOneCount()
    {
        var cutter = new KeptCutter();
        using var rig = await MarkedTurn.LookedAsync(looks: 3, cutter);
        rig.Say(LookRig.Answer);
        await rig.LookAsync(Question);
        rig.Say(LookRig.Answer);
        var last = await rig.CloserAsync("man 1");

        var past = await rig.CloserAsync("man 2");
        var asked = await rig.LookAsync(Question);

        Assert.Multiple(() =>
        {
            Assert.That(last, Does.Contain("That was your last look"));
            Assert.That(past, Does.StartWith(UsedUp));
            Assert.That(asked, Does.StartWith(UsedUp));
            Assert.That((rig.Model.Asks.Count, cutter.Orders.Count, rig.Camera.Asks), Is.EqualTo((3, 1, 1)));
        });
    }

    /// <summary>A cut that fails uses its look, so a picture that can't be cut can't be tried for ever.</summary>
    [Test]
    public async Task AFailedCut_UsesItsLook()
    {
        var cutter = new KeptCutter { BeforeItCuts = () => throw new InvalidOperationException() };
        using var rig = await MarkedTurn.LookedAsync(looks: 2, cutter);

        var failed = await rig.CloserAsync("man 1");
        var next = await rig.CloserAsync("man 1");

        Assert.That(failed, Does.Contain("That was your last look"));
        Assert.That(next, Does.StartWith(UsedUp));
        Assert.That((rig.Model.Asks.Count, cutter.Orders.Count), Is.EqualTo((1, 1)));
    }

    /// <summary>A second call while the first one's cut is still made never passes on the last look.</summary>
    [Test]
    public async Task ASecondCallBesideTheFirst_NeverPassesOnTheLastLook()
    {
        using var held = new ManualResetEventSlim();
        var cutter = new KeptCutter { BeforeItCuts = () => held.Wait(TimeSpan.FromSeconds(30)) };
        using var rig = await MarkedTurn.LookedAsync(looks: 2, cutter);
        rig.Say(LookRig.Answer);
        var first = rig.CloserAsync("man 1");
        await rig.Camera.UntilAsync(() => cutter.Orders.Count == 1, "The first cut");

        var second = rig.CloserAsync("man 2");
        var told = await Task.WhenAny(second, Task.Delay(TimeSpan.FromMilliseconds(500)));
        held.Set();

        Assert.That(told, Is.SameAs(second), "the second waits for nothing");
        Assert.That(await second, Does.StartWith(UsedUp));
        Assert.That(await first, Does.Contain("a crowbar"));
        Assert.That((rig.Model.Asks.Count, cutter.Orders.Count), Is.EqualTo((2, 1)));
    }

    /// <summary>
    /// Once the person asked for quiet, no cut goes to a model: none is made when they asked before the call, and one
    /// being made then is sent nowhere.
    /// </summary>
    [Test]
    public async Task AfterQuiet_NoCutIsSent([Values] bool duringTheCut)
    {
        var cutter = new KeptCutter();
        using var rig = await MarkedTurn.LookedAsync(looks: 4, cutter);
        if (duringTheCut) cutter.BeforeItCuts = () => rig.IsQuiet = true;
        else rig.IsQuiet = true;
        rig.Say(LookRig.Answer);

        var told = await rig.CloserAsync("man 1");

        Assert.That(told, Does.StartWith(UsedUp));
        Assert.That((rig.Model.Asks.Count, cutter.Orders.Count), Is.EqualTo((1, duringTheCut ? 1 : 0)));
    }

    /// <summary>The refusal used no look: after it, a right call is the second of three.</summary>
    private static async Task ThenARightCallGoesThrough(LookRig rig)
    {
        rig.Say(LookRig.Answer);
        Assert.That(await rig.CloserAsync("man 1"),
            Does.Contain("a crowbar").And.EndWith("Looks left: 1."));
    }
}
