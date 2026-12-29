using System.Text.Json;
using LouisAgent.Abstractions.Sessions;
using LouisAgent.Core.Agent;
using LouisAgent.Core.Config.Choices;
using LouisAgent.Core.Hosting.SessionLlms;
using LouisAgent.Core.Sessions.Replay;
using Nagwag.Bench.Cli.Spotting.Failures;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Bench.Cli.Tests.Spotting;

/// <summary>
/// The spotter as an agent of the framework, through its real engine: one photo is one turn with one request, with no
/// tool and none of the chat's words, and it costs nothing.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class SpotterAgentTests
{
    /// <summary>A photo goes through a whole turn, and what comes out is what the spotter found on it.</summary>
    [Test]
    public async Task OnePhoto_IsOneRequest()
    {
        using var rig = new SpotterRig();
        rig.Spotter.Boxes = [SpottedBox.FromEdges(SpottedKind.Person, 0.1, 0.2, 0.3, 0.9, 0.8731)];
        rig.Spotter.CallsForALook = true;

        var answer = await rig.Agent!.LookAsync(Photo(17), CancellationToken.None) as Spotted;

        Assert.Multiple(() =>
        {
            Assert.That(rig.Spotter.Asked, Is.EqualTo(new long[] { 17 }));
            Assert.That(answer?.Boxes, Is.EqualTo(rig.Spotter.Boxes));
            Assert.That((answer?.Number, answer?.CallsForALook), Is.EqualTo(((long?)17, (bool?)true)));
            Assert.That(rig.ReadLedger(), Has.Count.EqualTo(1));
            Assert.That(rig.ChatsModel.Requests.All, Is.Empty);
        });
    }

    /// <summary>
    /// What it costs is a known nothing, booked under its own name and never under that of whoever asked for the look.
    /// </summary>
    [Test]
    public async Task ItsCost_IsNothing_UnderItsOwnName()
    {
        using var rig = new SpotterRig();
        using var asTheChat = BenchComposition.SpeakAsTheChat();

        await rig.Agent!.LookAsync(Photo(17), CancellationToken.None);

        using var line = JsonDocument.Parse(rig.ReadLedger().Single());
        var record = line.RootElement;
        Assert.Multiple(() =>
        {
            Assert.That(record.GetProperty("host").GetString(), Is.EqualTo("spotter"));
            Assert.That(record.GetProperty("model").GetString(), Is.EqualTo("rfdetr-nano"));
            Assert.That(record.GetProperty("cost").GetProperty("amount").GetDecimal(), Is.Zero);
            Assert.That(TurnIdentity.Current?.Name, Is.EqualTo("bench"));
        });
    }

    /// <summary>
    /// Each photo has a conversation of its own, or the second would be refused for the first one's words before it.
    /// </summary>
    [Test]
    public async Task EachPhoto_IsANewConversation()
    {
        using var rig = new SpotterRig();

        foreach (var number in new long[] { 1, 2, 3 })
            Assert.That(await rig.Agent!.LookAsync(Photo(number), CancellationToken.None), Is.TypeOf<Spotted>());

        Assert.That(rig.Spotter.Asked, Is.EqualTo(new long[] { 1, 2, 3 }));
    }

    /// <summary>
    /// A look that failed is said to have failed, isn't tried again, and leaves room for the next photo.
    /// </summary>
    [Test]
    public async Task AFailedLook_IsNotAskedAgain()
    {
        using var rig = new SpotterRig();
        await using var bounded = new BoundedSpotter(rig.Agent!, TimeSpan.FromSeconds(30), TimeProvider.System);
        rig.Spotter.Failure = new HttpRequestException();

        var failed = await bounded.LookAsync(Photo(1), CancellationToken.None);
        rig.Spotter.Failure = null;
        var next = await bounded.LookAsync(Photo(2), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That((failed as NotSpotted)?.Why, Is.EqualTo(SpotterFailure.Failed));
            Assert.That(next, Is.TypeOf<Spotted>());
            Assert.That(rig.Spotter.Asked, Is.EqualTo(new long[] { 1, 2 }));
        });
    }

    /// <summary>A look that is called off ends at once, and the next photo has its place.</summary>
    [Test]
    public async Task ALookThatIsCalledOff_LeavesRoomForTheNext()
    {
        using var rig = new SpotterRig();
        rig.Spotter.TakesToLook = Timeout.InfiniteTimeSpan;
        using var stop = new CancellationTokenSource();
        var hanging = rig.Agent!.LookAsync(Photo(1), stop.Token);

        await stop.CancelAsync();
        Assert.CatchAsync<OperationCanceledException>(() => hanging);
        rig.Spotter.TakesToLook = TimeSpan.Zero;

        Assert.That(await rig.Agent!.LookAsync(Photo(2), CancellationToken.None), Is.TypeOf<Spotted>());
    }

    /// <summary>
    /// A recorded run would play back the boxes of another photo with the same number, so inside one nothing is asked.
    /// </summary>
    [Test]
    public async Task InsideATrial_NoPhotoIsAsked(
        [Values(WebReplayMode.Record, WebReplayMode.Replay)] WebReplayMode mode)
    {
        using var rig = new SpotterRig();
        using (SessionReplay.Use(new SessionReplay(mode, "a-trial", Model: true)))
        {
            var refused = Assert.ThrowsAsync<SpotterAskException>(() =>
                rig.Agent!.LookAsync(Photo(17), CancellationToken.None));
            Assert.That(refused!.Why, Is.EqualTo(SpotterAskFailure.InsideATrial));
        }

        Assert.That((rig.Spotter.Asked.Count, rig.ReadLedger().Count), Is.EqualTo((0, 0)));
        Assert.That(await rig.Agent!.LookAsync(Photo(17), CancellationToken.None), Is.TypeOf<Spotted>());
    }

    /// <summary>It opens on a voice with no words, has no tool, and is told nothing of what the chat is.</summary>
    [Test]
    public void TheSpotter_OpensOnItsEmptyVoice_WithNoTools_AndNotTheChats()
    {
        using var rig = new SpotterRig();

        var told = SystemWordsOf(rig.Engine);
        var chats = SystemWordsOf(rig.ChatsEngine);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Engine.SupportsTools, Is.False);
            Assert.That(chats, Does.Contain("louis-agent Eye"));
            Assert.That(told, Does.Not.Contain("Eye"));
            Assert.That(told, Does.Not.Contain("description:"));
        });
    }

    /// <summary>With the spotter off its profile goes no further, so nothing of it can stop the start.</summary>
    [Test]
    public void SwitchedOff_NothingOfItIsMade()
    {
        using var rig = new SpotterRig(setup: null);

        Assert.Throws<SessionLlmException>(() => _ = rig.Engine);
    }

    /// <summary>
    /// Going through the framework costs a look next to nothing, its log and ledger written too: the middle one of 200
    /// under 10 ms, and no more than two over 50 ms.
    /// </summary>
    [Test]
    public async Task TheFrameworkAddsLittleToALook()
    {
        using var rig = new SpotterRig();
        List<TimeSpan> took = [];
        for (var number = 1; number <= 200; number++)
        {
            var began = TimeProvider.System.GetTimestamp();
            await rig.Agent!.LookAsync(Photo(number), CancellationToken.None);
            took.Add(TimeProvider.System.GetElapsedTime(began));
        }

        took.Sort();
        Assert.Multiple(() =>
        {
            Assert.That(rig.ReadLedger(), Has.Count.EqualTo(200));
            Assert.That(took[100], Is.LessThan(TimeSpan.FromMilliseconds(10)));
            Assert.That(took[197], Is.LessThan(TimeSpan.FromMilliseconds(50)));
        });
    }

    /// <summary>All an agent is told before the first word of a conversation.</summary>
    private static string SystemWordsOf(AgentEngine engine) =>
        string.Join('\n', engine.StartConversation().Messages.Select(message => message.Text));

    /// <summary>A whole photo of this number.</summary>
    private static PhotoToSpot Photo(long number) =>
        new(number, new PictureToRead(new byte[] { 1 }, Strip: null), DateTimeOffset.UnixEpoch, SpotterCare.AllPieces);
}
