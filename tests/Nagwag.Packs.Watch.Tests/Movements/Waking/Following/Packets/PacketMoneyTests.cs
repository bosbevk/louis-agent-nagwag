using System.Net;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets;

/// <summary>What stops a burst from asking a model for more.</summary>
public sealed class PacketMoneyTests
{
    /// <summary>
    /// A provider with no credit, or a spending limit of the program it runs in, ends the stills and the reading at
    /// once.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task NoMoneyAtTheReader_EndsTheBurst(bool noCredit)
    {
        await using var rig = new PacketBurstRig(checkpoints: 8);
        Exception failure = noCredit
            ? new HttpRequestException("", null, HttpStatusCode.PaymentRequired)
            : new ReadingFailedException(ReadingFailure.BudgetReached);
        rig.Follow.ShowInTurn(() => Task.FromResult(FollowRig.Nobody), () => Task.FromException<string>(failure),
            Sits, Sits);
        await rig.MoveAsync();
        await rig.PassAsync(6);
        await rig.UntilEndedAsync();
        var asks = rig.Follow.Camera.Asks;
        rig.Follow.Rig.Clock.Advance(TimeSpan.FromSeconds(3));

        Assert.Multiple(() =>
        {
            Assert.That(rig.Follow.Reader.Asks, Has.Count.EqualTo(2));
            Assert.That((asks, rig.Follow.Camera.Asks), Is.EqualTo((8, 8)));
            Assert.That(rig.Ends.Single(), Does.StartWith("ended: there was no credit for another read, or")
                .And.Contain("read: 0, failed: 1"));
        });
    }

    /// <summary>
    /// A provider that takes a packet's request with no thinking and with the least there is neither isn't sent that
    /// shape again, by the ordinary looks either.
    /// </summary>
    [Test]
    public async Task ARefusedShape_IsNotSentAgain_ByTheBurstOrTheLooks()
    {
        await using var rig = new PacketBurstRig(checkpoints: 8);
        var refusal = new HttpRequestException("", null, HttpStatusCode.BadRequest);
        // Refused with the least thinking too, so it isn't the thinking that the provider minds.
        rig.Follow.ShowInTurn(() => Task.FromResult(FollowRig.AMan()), () => Task.FromException<string>(refusal),
            () => Task.FromException<string>(refusal), SameMan, SameMan);
        await rig.MoveAsync();
        await rig.PassAsync(6);
        // The refusal ends the stills by itself.
        await rig.UntilBackAsync();

        // The visit has photos enough before the next look for it to ask what somebody does.
        rig.Follow.Camera.Strip = StripReply.WithoutStrip(StripOutcome.NotPutOn);
        var now = rig.Follow.Rig.Clock.GetUtcNow();
        for (var i = 1; i <= 3; i++)
        {
            var earlier = new EyePhoto(rig.Follow.Camera.Still, "Earlier capture") { TakenAt = now.AddSeconds(i) };
            rig.Follow.Story.Photos.Add(earlier, now.AddSeconds(i));
        }

        rig.Follow.Rig.Clock.Advance(TimeSpan.FromSeconds(5));
        await rig.MoveAsync();

        Assert.That(rig.Follow.Reader.Asks, Has.Count.EqualTo(4), "two ordinary looks and the packet's two tries");
    }

    /// <summary>A later ordinary look's answer, whose photo the visit keeps for the question.</summary>
    private static Task<string> SameMan() => Task.FromResult(FollowRig.AMan(like: 1));

    /// <summary>A packet's answer.</summary>
    private static Task<string> Sits() => Task.FromResult(PacketBurstRig.Sits);
}
