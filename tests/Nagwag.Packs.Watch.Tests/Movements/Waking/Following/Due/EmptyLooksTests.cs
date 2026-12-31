using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;
using Nagwag.Packs.Watch.Noticing.State;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Due;

/// <summary>
/// A sensor that stays on while every photo shows nobody has the looks by themselves come further and further apart,
/// and whatever moves is looked at at once all the same.
/// </summary>
public sealed class EmptyLooksTests
{
    /// <summary>The longest pause, a length nothing else here waits.</summary>
    private const int Longest = 13;

    /// <summary>Each answer here is a whole look, so no hands are asked about.</summary>
    private static readonly WakeLimits Limits = WakeLimits.Default with
    {
        LongestPause = TimeSpan.FromSeconds(Longest),
        HandsEvery = TimeSpan.Zero
    };

    /// <summary>
    /// After the look for the movement and three more, the next waits two seconds, then five, and from there on the
    /// longest there is.
    /// </summary>
    [Test]
    public async Task ASensorThatStaysOn_WithNobodyThere_IsLookedAfterLessAndLess()
    {
        await using var visit = await BeginAsync(Limits);

        var asks = new List<int>();
        foreach (var (pause, times) in new[] { (2, 1), (5, 1), (Longest, 1), (Longest, 2) })
        {
            await visit.Rig.UntilAsync(() => CountOf(visit, pause) == times, $"Pause {times} of {pause} s");
            asks.Add(visit.Reader.Asks.Count);
            visit.Rig.Clock.Advance(TimeSpan.FromSeconds(pause));
        }

        Assert.That(asks, Is.EqualTo(new[] { 4, 5, 6, 7 }));
    }

    /// <summary>With none set it never pauses.</summary>
    [Test]
    public async Task WithNoPauseSet_ItLooksOnAtOnce()
    {
        await using var visit = await BeginAsync(Limits with { LongestPause = TimeSpan.Zero });

        await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count >= 12, "Look after look");
        visit.Rig.Watch.Hear(SensorsNow.Nothing);

        Assert.That((CountOf(visit, 2), CountOf(visit, 5)), Is.EqualTo((0, 0)));
    }

    /// <summary>A person who set a longer time between two looks keeps it, whatever the photos show.</summary>
    [Test]
    public async Task ALongerTimeBetweenLooks_Stands()
    {
        const int between = 17;
        await using var visit = await BeginAsync(Limits with { NextLookAfter = TimeSpan.FromSeconds(between) });

        for (var look = 1; look <= 7; look++)
        {
            var set = look;
            await visit.Rig.UntilAsync(() => CountOf(visit, between) >= set, $"Wait {set}");
            visit.Rig.Clock.Advance(TimeSpan.FromSeconds(between));
        }

        await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count == 8, "Look 8");
        Assert.That((CountOf(visit, 2), CountOf(visit, 5), CountOf(visit, Longest)), Is.EqualTo((0, 0, 0)));
    }

    /// <summary>
    /// Whatever moves during a pause is looked at at once, with the clock standing still, and three more looks follow
    /// it before the next pause, which is the shortest again.
    /// </summary>
    [Test]
    public async Task WhateverMoves_WaitsForNoPause_AndStartsAfresh()
    {
        await using var visit = await BeginAsync(Limits);
        await visit.Rig.UntilLookIsSetAsync(2);
        visit.Rig.Clock.Advance(TimeSpan.FromSeconds(2));
        await visit.Rig.UntilLookIsSetAsync(5);

        visit.Rig.Move();
        await visit.Rig.UntilAsync(() => CountOf(visit, 2) == 2, "The shortest pause again");

        Assert.That((visit.Reader.Asks.Count, CountOf(visit, Longest)), Is.EqualTo((9, 0)));
    }

    /// <summary>
    /// A look that shows anybody, that is in doubt or that shows something new ends the row, so the next pause is the
    /// shortest again.
    /// </summary>
    [TestCase("a man")]
    [TestCase("a box")]
    [TestCase("too dark")]
    [TestCase("writing")]
    public async Task ALookThatShowsAnything_StartsAfresh(string shows)
    {
        await using var visit = await BeginAsync(Limits);
        await visit.Rig.UntilLookIsSetAsync(2);
        visit.ShowInTurn([() => Task.FromResult(Reading(shows)), .. Enumerable.Repeat(NobodyLater, 20)]);
        visit.Rig.Clock.Advance(TimeSpan.FromSeconds(2));

        await visit.Rig.UntilAsync(() => CountOf(visit, 2) + CountOf(visit, 5) == 2, "The next pause");

        Assert.That(CountOf(visit, 5), Is.Zero);
        Assert.That(visit.Reader.Asks.Count, Is.GreaterThanOrEqualTo(8), "three empty looks after that one");

        /// <summary>Nobody, a moment on, since what a look shows is only news at its own time.</summary>
        Task<string> NobodyLater()
        {
            visit.Rig.Clock.Advance(TimeSpan.FromMilliseconds(1));
            return Nobody();
        }
    }

    /// <summary>
    /// While an animal stays, a car drives on, another part of the photo can't be seen each time, an answer breaks off
    /// and may have lost somebody, or the reader's words may mean a person, no look pauses.
    /// </summary>
    [TestCase("a cat", "a cat")]
    [TestCase("a car", "the car further on")]
    [TestCase("a corner nobody can see", "a door nobody can see")]
    [TestCase("a list that broke off", "a list that broke off")]
    [TestCase("a doubt about somebody", "a doubt about somebody")]
    [TestCase("a person's shape", "a person's shape")]
    [TestCase("a thing like a man", "a thing like a man")]
    public async Task WhatMayMatter_LeavesNoPause(string shows, string then)
    {
        await using var visit = await BeginAsync(Limits);
        await visit.Rig.UntilLookIsSetAsync(2);
        ShowByTurns(visit, shows, then);

        await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count >= 16, "Twelve more looks");

        Assert.That((CountOf(visit, 2), CountOf(visit, 5)), Is.EqualTo((1, 0)));
    }

    /// <summary>
    /// A car that stands where it stood, or the same part that can't be seen however the reader puts it, is no news
    /// after its first look, so the pauses come back.
    /// </summary>
    [TestCase("a car", "a car")]
    [TestCase("a corner nobody can see", "that corner in other words")]
    public async Task WhatStaysAsItWas_LetsThePausesComeBack(string shows, string then)
    {
        await using var visit = await BeginAsync(Limits);
        await visit.Rig.UntilLookIsSetAsync(2);
        ShowByTurns(visit, shows, then);

        await visit.Rig.UntilAsync(() => CountOf(visit, 2) == 2, "The next pause");

        Assert.That(visit.Reader.Asks.Count, Is.EqualTo(8), "the first look at it, and three at the same");
    }

    /// <summary>
    /// A look that fails, the end of quiet, and whoever comes after the sensors died down each start afresh, not with
    /// the pauses of before.
    /// </summary>
    [TestCase("failure")]
    [TestCase("quiet")]
    [TestCase("sensors")]
    public async Task WhatBreaksTheRow_StartsAfresh(string by)
    {
        await using var visit = await BeginAsync(Limits);
        await visit.Rig.UntilLookIsSetAsync(2);

        switch (by)
        {
            case "failure":
                visit.ShowInTurn(
                    [() => Task.FromException<string>(new HttpRequestException()), .. Enumerable.Repeat(Nobody, 20)]);
                var rests = visit.Rig.Clock.CountSet(WakeLimits.AfterAFailure);
                visit.Rig.Clock.Advance(TimeSpan.FromSeconds(2));
                await visit.Rig.UntilAsync(() => visit.Rig.Clock.CountSet(WakeLimits.AfterAFailure) > rests, "Rest");
                visit.Rig.Clock.Advance(WakeLimits.AfterAFailure);
                break;
            case "quiet":
                visit.Rig.Watch.SetQuiet(true);
                visit.Rig.Watch.SetQuiet(false);
                break;
            default:
                visit.Rig.Watch.Hear(SensorsNow.Nothing);
                visit.Rig.Clock.Advance(TimeSpan.FromSeconds(2));
                await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count == 5, "The look that was due");
                visit.Rig.Watch.Hear(SensorsNow.Notices);
                visit.Rig.Move();
                break;
        }

        await visit.Rig.UntilAsync(() => CountOf(visit, 2) + CountOf(visit, 5) == 2, "The next pause");

        Assert.That(CountOf(visit, 5), Is.Zero);
    }

    /// <summary>Somebody who comes during a pause has their burst at once, with the clock standing still.</summary>
    [Test]
    public async Task APause_NeverDelaysABurst()
    {
        var isThere = false;
        var input = new DesktopPacketInput(8, TimeSpan.FromSeconds(300), (_, _) =>
            Task.FromResult(Volatile.Read(ref isThere) ? VisitSubject.Person : VisitSubject.Uncertain));
        await using var visit = await BeginAsync(Limits with { ReadVisitActions = true }, input);
        await visit.Rig.UntilLookIsSetAsync(2);
        var halfSecond = TimeSpan.FromMilliseconds(500);
        var before = visit.Rig.Clock.CountSet(halfSecond);

        // Only one burst runs at a time, and the first ends as soon as its still shows nobody.
        await visit.Rig.UntilAsync(() => visit.Story.Pace.Burst is null, "The end of the first burst");
        Volatile.Write(ref isThere, true);
        visit.Rig.Move();
        await visit.Rig.UntilAsync(() => visit.Rig.Clock.CountSet(halfSecond) > before, "The burst's stills");

        Assert.That(before, Is.Zero, "no burst before anybody was there");
    }

    /// <summary>A visit in which one movement was noticed, the sensors stay on and each photo shows nobody.</summary>
    private static async Task<FollowRig> BeginAsync(WakeLimits limits, DesktopPacketInput? packets = null)
    {
        var visit = new FollowRig(most: limits, givesPlaces: true, packetInput: packets);
        visit.Show(FollowRig.Nobody);
        visit.Rig.Watch.Hear(SensorsNow.Notices);
        visit.Rig.Move();
        await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count >= 1, "The first look");
        return visit;
    }

    /// <summary>
    /// Ends the pause, and has the looks after it show these two by turns, each a moment on. Whatever the first of them
    /// showed is the one on the list from then on.
    /// </summary>
    private static void ShowByTurns(FollowRig visit, string shows, string then)
    {
        visit.ShowInTurn([.. Enumerable.Range(0, 20).Select(at => (Func<Task<string>>)(() => Show(at)))]);
        visit.Rig.Clock.Advance(TimeSpan.FromSeconds(2));

        /// <summary>What the look shows that comes this many after the pause.</summary>
        Task<string> Show(int at)
        {
            visit.Rig.Clock.Advance(TimeSpan.FromMilliseconds(1));
            var reading = Reading(at % 2 == 0 ? shows : then);
            return Task.FromResult(at == 0
                ? reading
                : reading.Replace("\"another_one\",\"like\":null", "\"on_the_list\",\"like\":1",
                    StringComparison.Ordinal));
        }
    }

    /// <summary>How often a wait this many seconds long was set.</summary>
    private static int CountOf(FollowRig visit, int seconds) =>
        visit.Rig.Clock.CountSet(TimeSpan.FromSeconds(seconds));

    private static Task<string> Nobody() => Task.FromResult(FollowRig.Nobody);

    /// <summary>What the reader answers about a photo that shows this.</summary>
    private static string Reading(string shows) => shows switch
    {
        "a man" => FollowRig.AMan(),
        "a cat" => WithNobody(Other("cat")),
        "a car" => WithNobody(Other("vehicle")),
        "a box" => WithNobody(Other("thing")),
        "too dark" => FollowRig.TooDark,
        // In the same third of the photo, so only its box says that it moved.
        "the car further on" => WithNobody(Other("vehicle", "[150,300,330,500]")),
        "a corner nobody can see" => WithNobody(cannotSee: "the left corner"),
        "that corner in other words" => WithNobody(cannotSee: "still the corner left"),
        "a door nobody can see" => WithNobody(cannotSee: "behind the door"),
        "a doubt about somebody" => WithNobody(cannotSee: "Somebody may be behind the curtain"),
        "a person's shape" => WithNobody(Other("thing", name: "person shape")),
        "a thing like a man" => WithNobody(Other("thing", does: "stands like a man")),
        "writing" => WithNobody(writing: "true"),
        _ => """{"people":0,"writing_to_you":false,"persons":[],"others":["""
    };

    /// <summary>A photo with nobody in it, and with this.</summary>
    private static string WithNobody(string others = "", string cannotSee = "", string writing = "false") =>
        $$"""
          {"people":0,"writing_to_you":{{writing}},"persons":[],"others":[{{others}}],"changed":"",
           "cannot_see":"{{cannotSee}}"}
          """;

    /// <summary>An animal, a vehicle or a thing, as the reader gives one.</summary>
    private static string Other(string kind, string box = "[0,300,200,500]", string name = "red one",
        string does = "stands") =>
        $$"""
          {"kind":"{{kind}}","name":"{{name}}","match":"another_one","like":null,"spot":"left","box":{{box}},
           "colour":"red","size":"large","does":"{{does}}"}
          """;
}
