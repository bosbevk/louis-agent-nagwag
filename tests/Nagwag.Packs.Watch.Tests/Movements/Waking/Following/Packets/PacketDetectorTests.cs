using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets;

/// <summary>What a detector that is slow, stuck, broken or busy does to the burst and to the watch around it.</summary>
public sealed class PacketDetectorTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    /// <summary>
    /// The stills keep their pace while the detector works on one. It has one at a time, and then the newest.
    /// </summary>
    [Test]
    public async Task ASlowDetector_NeverSlowsTheStills_AndLooksAtTheNewestNext()
    {
        await using var rig = new PacketBurstRig();
        var release = new TaskCompletionSource<VisitSubject>(TaskCreationOptions.RunContinuationsAsynchronously);
        rig.Detector = (_, _) => rig.Observed.Count == 2 ? release.Task : Task.FromResult(VisitSubject.Person);
        await rig.MoveAsync();
        await rig.Follow.Rig.UntilAsync(() => rig.Observed.Count == 2, "The look at the burst's first still");
        await rig.PassAsync(5);
        await rig.Follow.Camera.UntilAsync(() => rig.Follow.Camera.Asks == 7, "The sixth still of the burst");
        var whileItWorked = rig.Observed.Count;

        release.SetResult(VisitSubject.Person);
        await rig.Follow.Rig.UntilAsync(() => rig.Observed.Count == 3, "The look after it");

        Assert.Multiple(() =>
        {
            Assert.That(whileItWorked, Is.EqualTo(2));
            Assert.That(rig.Observed[2].CaptureSequence, Is.EqualTo(7), "the newest still");
        });
    }

    /// <summary>
    /// A detector that blocks holds up neither quiet, nor the time limit, nor the end of the chat, and gets no more
    /// work.
    /// </summary>
    [TestCase("quiet")]
    [TestCase("time")]
    [TestCase("chat")]
    public async Task ADetectorThatBlocks_LeavesTheWatchAlive_AndIsAskedNoMore(string ends)
    {
        using var release = new ManualResetEventSlim();
        await using var rig = new PacketBurstRig();
        rig.Detector = (_, _) =>
        {
            release.Wait(Patience + Patience);
            return Task.FromResult(VisitSubject.Person);
        };
        try
        {
            await rig.MoveAsync();
            await rig.Follow.Rig.UntilAsync(() => rig.Observed.Count == 1, "The detector at work");

            if (ends == "chat")
            {
                await rig.Follow.Rig.Watch.DisposeAsync();
                await rig.Follow.Rig.UntilAsync(() => rig.Follow.Rig.Watch.Condition == WatchCondition.Off, "The end");
                return;
            }

            if (ends == "quiet")
            {
                rig.Follow.Rig.Watch.SetQuiet(true);
                rig.Follow.Rig.Watch.SetQuiet(false);
            }
            else
            {
                rig.Follow.Rig.Clock.Advance(rig.Follow.Rig.Limits.TurnTime);
                await rig.UntilBackAsync();
            }

            await rig.MoveAsync();
            await rig.UntilBackAsync();

            Assert.That(rig.Observed, Has.Count.EqualTo(1));
        }
        finally
        {
            release.Set();
        }
    }

    /// <summary>
    /// A still the detector never looked at is no lost person, so the burst goes on while the last sighting stands.
    /// Once that is too old, one last packet ends it.
    /// </summary>
    [TestCase(300, 3)]
    [TestCase(4, 2)]
    public async Task StillsNobodyLookedAt_NeitherEndABurst_NorKeepItGoing(int freshFor, int packets)
    {
        await using var rig = new PacketBurstRig(checkpoints: 3, freshFor);
        rig.Detector = (_, _) =>
            Task.FromResult(rig.Observed.Count == 1 ? VisitSubject.Person : VisitSubject.NotLooked);
        rig.Follow.ShowInTurn(() => Task.FromResult(FollowRig.Nobody), Sits, Sits, Sits);
        await rig.MoveAsync();
        for (var packet = 1; packet <= packets; packet++)
        {
            var read = packet;
            await rig.PassAsync(6);
            // The clock runs no further ahead than the reader has come, or a packet with no room to wait is dropped.
            await rig.Follow.Rig.UntilAsync(() => rig.Packets.Count >= read, $"The reading of packet {read}");
        }

        await rig.UntilBackAsync();

        Assert.That(rig.Packets, Has.Count.EqualTo(packets), string.Join('\n', rig.Ends));
    }

    /// <summary>A detector that fails says nothing about the person, and each time is counted in the log.</summary>
    [Test]
    public async Task ADetectorThatFails_IsCounted_AndEndsNoBurst()
    {
        await using var rig = new PacketBurstRig(checkpoints: 1);
        rig.Detector = (_, _) => rig.Observed.Count == 3
            ? Task.FromException<VisitSubject>(new InvalidOperationException("a street, a face"))
            : Task.FromResult(VisitSubject.Person);
        rig.Follow.ShowInTurn(() => Task.FromResult(FollowRig.Nobody), Sits);
        await rig.MoveAsync();
        for (var slot = 1; slot <= 6; slot++)
        {
            var looked = slot + 1;
            await rig.Follow.Rig.UntilAsync(() => rig.Observed.Count >= looked, $"Look {looked}");
            // The look before it has to have ended, or a still would be skipped for a newer one.
            await Task.Delay(TimeSpan.FromMilliseconds(20));
            await rig.PassAsync(1);
        }

        await rig.UntilEndedAsync();

        Assert.That(rig.Ends.Single(), Does.Contain("packets read: 1").And.Contain("a failure: 1")
            .And.Not.Contain("street"));
    }

    private static Task<string> Sits() => Task.FromResult(PacketBurstRig.Sits);
}
