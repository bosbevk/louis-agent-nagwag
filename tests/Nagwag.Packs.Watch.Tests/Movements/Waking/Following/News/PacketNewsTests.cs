using Nagwag.Devices.Contract.Kept;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Streamed;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.News;

/// <summary>
/// What a packet of half-second photos saw reaches the visit and the chat as a look does: only what is new, a warning
/// at once, and nothing that is older than what was told.
/// </summary>
public sealed class PacketNewsTests
{
    private const string Climbs = "climbs over the gate";

    /// <summary>Somebody who climbs a gate is told of at once, and once however many packets show it.</summary>
    [Test]
    public async Task AWarning_IsToldAtOnce_AndOnce()
    {
        await using var rig = await WatchAsync(Packet(Climbs), Packet(Climbs), Packet(Climbs));
        var before = rig.Follow.Steps.Count;

        await ReadPacketAsync(rig, 1);
        await rig.Follow.Rig.UntilToldAsync(before + 1);
        await ReadPacketAsync(rig, 2);
        await ReadPacketAsync(rig, 3);

        Assert.That(rig.Follow.Steps.Count(step => step!.Contains("climb", StringComparison.Ordinal)), Is.EqualTo(1));
        Assert.That(rig.Follow.Rig.Told.Where(news => news.Steps is not null).Select(news => news.IsOfASet),
            Is.EqualTo(new[] { false, true }));
    }

    /// <summary>What they do by now is known of the visit, so the AI hears of it in the story.</summary>
    [Test]
    public async Task WhatTheyDo_IsInTheStory()
    {
        await using var rig = await WatchAsync(Packet("opens the shed"));

        await ReadPacketAsync(rig, 1);
        await rig.Follow.Rig.UntilAsync(() => rig.Follow.Story.TellStory().Contains("opens the shed"), "The story");
    }

    /// <summary>
    /// A model sees no walk and no standing still in a few photos, and with two people it isn't clear whom it means.
    /// None of that changes the visit.
    /// </summary>
    [TestCase("stands still by the gate", 1)]
    [TestCase("walks to the left", 1)]
    [TestCase(Climbs, 2)]
    [TestCase(Climbs, 0)]
    public async Task WhatIsNotSure_ChangesNothing(string now, int people)
    {
        await using var rig = await WatchAsync(Packet(now, people));
        var (told, story) = (rig.Follow.Steps.Count, rig.Follow.Story.TellStory());

        await ReadPacketAsync(rig, 1);

        Assert.That(rig.Follow.Steps, Has.Count.EqualTo(told));
        Assert.That(rig.Follow.Story.TellStory(), Is.EqualTo(story));
    }

    /// <summary>After quiet nothing is told of what a packet saw before it.</summary>
    [Test]
    public async Task AfterQuiet_NothingIsTold()
    {
        var late = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var rig = await WatchAsync(() => late.Task);
        await rig.TakeAsync(7);
        await rig.UntilAskedAsync(2);
        var told = rig.Follow.Steps.Count;

        rig.Follow.Rig.Watch.SetQuiet(true);
        late.SetResult(await Packet(Climbs)());
        await Task.Delay(TimeSpan.FromMilliseconds(100));
        rig.Follow.Rig.Watch.SetQuiet(false);
        await Task.Delay(TimeSpan.FromMilliseconds(100));

        Assert.That(rig.Follow.Steps.Skip(told), Has.None.Contains("climb"));
    }

    /// <summary>A packet counts though the Eye lost some of its photos.</summary>
    [Test]
    public async Task WithPhotosMissing_ItCounts()
    {
        await using var rig = await WatchAsync(Packet(Climbs));
        var before = rig.Follow.Steps.Count;

        await rig.TakeAsync(2);
        await rig.PassAsync(() => rig.Queue.Miss(2, GapReason.Heat));
        await rig.TakeAsync(5);
        await rig.UntilReadAsync(1);

        await rig.Follow.Rig.UntilToldAsync(before + 1);
        Assert.That(rig.Follow.Steps[^1], Does.Contain("climb"));
    }

    /// <summary>A man was told of, and the packets are then read as these.</summary>
    private static async Task<StreamRig> WatchAsync(params Func<Task<string>>[] packets)
    {
        var rig = new StreamRig();
        rig.Follow.ShowInTurn([() => Task.FromResult(FollowRig.AMan()), .. packets]);
        await rig.MoveAsync();
        return rig;
    }

    /// <summary>Three seconds of photos come and are read, and the watch has time to take that in.</summary>
    private static async Task ReadPacketAsync(StreamRig rig, int packet)
    {
        await rig.TakeAsync(packet == 1 ? 7 : 6);
        await rig.UntilReadAsync(packet);
        await Task.Delay(TimeSpan.FromMilliseconds(100));
    }

    private static Func<Task<string>> Packet(string now, int people = 1) => () =>
        Task.FromResult($$"""{"people":{{people}},"steps":[],"now":"{{now}}","seen":"clear"}""");
}
