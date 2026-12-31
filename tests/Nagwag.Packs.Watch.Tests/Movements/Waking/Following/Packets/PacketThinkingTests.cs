using System.Net;
using Microsoft.Extensions.AI;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets;

/// <summary>A model that always thinks turns down a request without it, and its packets are still read.</summary>
public sealed class PacketThinkingTests
{
    /// <summary>
    /// The first packet is asked again with the least thinking there is, and the next one is asked so at once.
    /// </summary>
    [Test]
    public async Task AModelThatRefusesNoThinking_IsAskedWithTheLeast_AndTheNextPacketIsRead()
    {
        await using var rig = new PacketBurstRig(checkpoints: 2);
        var look = AnswerOnceItThinks(rig, FollowRig.Nobody);
        var packet = AnswerOnceItThinks(rig, PacketBurstRig.Sits);
        rig.Follow.ShowInTurn(look, look, packet, packet, packet);
        await rig.MoveAsync();
        await rig.PassAsync(6);
        await rig.UntilAskedAsync(4);
        await rig.PassAsync(6);
        await rig.UntilEndedAsync();

        Assert.Multiple(() =>
        {
            Assert.That(rig.Follow.Reader.Asks.Skip(2).Select(ask => ask.Options!.Reasoning!.Effort), Is.EqualTo(
                new ReasoningEffort?[] { ReasoningEffort.None, ReasoningEffort.Low, ReasoningEffort.Low }));
            Assert.That(rig.Ends.Single(), Does.Contain("packets read: 2, failed: 0"));
        });
    }

    /// <summary>An answer, or a refusal while the newest request asks for no thinking.</summary>
    private static Func<Task<string>> AnswerOnceItThinks(PacketBurstRig rig, string answer) => () =>
        rig.Follow.Reader.Asks[^1].Options!.Reasoning!.Effort is ReasoningEffort.None
            ? Task.FromException<string>(new HttpRequestException("", null, HttpStatusCode.BadRequest))
            : Task.FromResult(answer);
}
