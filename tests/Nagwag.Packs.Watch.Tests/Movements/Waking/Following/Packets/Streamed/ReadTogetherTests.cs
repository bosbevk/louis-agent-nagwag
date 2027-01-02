namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Streamed;

/// <summary>
/// A model that may read two packets at once begins with the second while it still thinks about the first.
/// </summary>
public sealed class ReadTogetherTests
{
    /// <summary>The newest go first, and an answer that comes late stays with its own older photo.</summary>
    [Test]
    public async Task ALateAnswer_ChangesNothingAboutANewerPhoto()
    {
        await using var rig = new StreamRig(atOnce: 2);
        var late = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        rig.Follow.ShowInTurn(() => Task.FromResult(FollowRig.Nobody), () => late.Task, Says("walks"), Says("sits"));
        await rig.MoveAsync();
        await rig.TakeAsync(7);
        await rig.UntilAskedAsync(2);
        await rig.TakeAsync(6);
        // Were two packets waiting, the newest would go first, so the next comes only once this one was read.
        await rig.UntilReadAsync(1);
        await rig.TakeAsync(6);
        await rig.UntilReadAsync(2);
        late.SetResult(await Says("waves")());
        await rig.UntilReadAsync(3);

        Assert.That(rig.Packets.Select(packet => (packet.Photo.CaptureSequence, packet.Explanation)),
            Is.EqualTo(new[] { (13L, "walks"), (19L, "sits"), (7L, "waves") }));
        Assert.That(rig.Follow.Rig.Newest.Last!.Value.Photo.Photo.CaptureSequence, Is.EqualTo(19));
    }

    /// <summary>An answer that says they do this.</summary>
    private static Func<Task<string>> Says(string now) =>
        () => Task.FromResult($$"""{"steps":[],"now":"{{now}}","seen":"clear"}""");
}
