using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Tests.Photos.Asking;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets;

/// <summary>When a burst may follow the ordinary look, which itself always goes ahead.</summary>
public sealed class DesktopPacketTests
{
    /// <summary>
    /// A detector that sees nobody, a real camera and an Eye that is too warm each leave the ordinary look as it is,
    /// and no still of a burst follows it. Only the warm Eye is asked, and says no itself.
    /// </summary>
    [TestCase(false, false, false, 1)]
    [TestCase(true, true, false, 1)]
    [TestCase(true, false, true, 2)]
    public async Task TheOrdinaryLookStays_WhereNoBurstMayFollow(bool seesSomebody, bool isReal, bool isWarm, int asks)
    {
        var limits = WakeLimits.Default with
        {
            ReadVisitActions = true,
            NextLookAfter = TimeSpan.FromSeconds(PacketBurstRig.LaterSeconds)
        };
        var input = new DesktopPacketInput(2, TimeSpan.FromSeconds(5), (_, _) =>
            Task.FromResult(seesSomebody ? VisitSubject.Person : VisitSubject.Uncertain));
        await using var follow = new FollowRig(most: limits, realPhoto: true, packetInput: input,
            opening: isReal ? EventPhotosRig.HealthWith([]) : null);
        follow.Camera.IsSlowed = isWarm;

        follow.Rig.Watch.Hear(SensorsNow.Notices);
        await follow.LookAsync();
        await follow.Rig.UntilLookIsSetAsync(PacketBurstRig.LaterSeconds);
        await follow.Rig.UntilAsync(() => follow.Story.Pace.Burst is null, "The end of the burst");

        Assert.That((follow.Camera.Asks, follow.Camera.Stills.Count, follow.Reader.Asks.Count),
            Is.EqualTo((asks, 1, 1)));
    }

    /// <summary>Quiet asked for right before the ordinary look begins lets no burst follow it.</summary>
    [Test]
    public async Task QuietThatIsAlreadyOn_StartsNoBurst()
    {
        await using var rig = new PacketBurstRig();
        var follow = rig.Follow;
        var quiet = new Quietness();
        using var chat = new CancellationTokenSource();
        var packets = rig.MakePackets(follow.Rig.Limits, hasDetector: true, quiet, chat.Token);
        packets.Hear(SensorsNow.Notices);
        quiet.Set(true);
        var seen = new EyePhoto(follow.Camera.Still, "") { AskedAt = follow.Rig.Clock.GetTimestamp() };

        await packets.FollowAsync(follow.Rig.Clock.GetUtcNow(), sensorEvent: true, () =>
        {
            follow.Story.PhotoLanded!(seen);
            return Task.CompletedTask;
        });
        // Nothing ends when no burst begins; one that did would have asked the camera within this.
        await Task.Delay(TimeSpan.FromMilliseconds(100), CancellationToken.None);
        var asks = follow.Camera.Asks;
        await chat.CancelAsync();
        await packets.Ended;

        Assert.That(asks, Is.Zero);
    }
}
