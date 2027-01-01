using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Reading.Turns;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Tracks;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Streamed.Sooner;

/// <summary>A watch with the stream, and a finder that finds nobody until the test says so.</summary>
internal sealed class SoonerStage : IAsyncDisposable
{
    /// <summary>One in which nothing moved yet.</summary>
    /// <param name="wordsWithin">How many seconds the program waits for the AI's words; left out, none.</param>
    public SoonerStage(int wordsWithin = 0) => Rig = new StreamRig(judge: awake =>
    {
        Finder = new PretendSpotter(awake.Clock);
        var book = new StillBook(Finder, new LocalTracker(new TrackLimits(), awake.Clock));
        return new PhotoJudge(book, SpotLimits.Default, new AwakeLog(awake.Log), awake.Clock);
    }, asksHands: false, wordsWithin: wordsWithin);

    /// <summary>The watch.</summary>
    public StreamRig Rig { get; }

    /// <summary>What finds people.</summary>
    public PretendSpotter Finder { get; private set; } = null!;

    /// <summary>Somebody stands there from now on, and both see them.</summary>
    public void ShowSomebody()
    {
        Finder.Boxes = [JudgeRig.Person];
        Rig.Follow.ShowCount(1);
    }

    /// <summary>Nobody is there from now on.</summary>
    public void ShowNobody()
    {
        Finder.Boxes = [];
        Rig.Follow.ShowCount(0);
    }

    /// <summary>
    /// What the descriptions of the looks are, one after the other. A question that isn't marked to go first is a
    /// packet's, and its answer is always the same.
    /// </summary>
    public void ShowDescriptions(params Func<Task<string>>[] readings)
    {
        var next = -1;
        Rig.Follow.ShowInTurn([.. Enumerable.Repeat(Answer, 50)]);

        Task<string> Answer() => FirstInLine.Look is null
            ? Task.FromResult(PacketBurstRig.Sits)
            : readings[Math.Min(Interlocked.Increment(ref next), readings.Length - 1)]();
    }

    /// <summary>The sensors notice something, and the first look asks the model its two questions.</summary>
    public Task MoveAsync()
    {
        Rig.Follow.Rig.Watch.Hear(SensorsNow.Notices);
        Rig.Follow.Rig.Move();
        return Rig.UntilAskedAsync(2);
    }

    /// <summary>An answer that takes this long.</summary>
    public async Task<string> AfterAsync(TimeSpan time, string reading)
    {
        await Task.Delay(time, Rig.Follow.Rig.Clock);
        return reading;
    }

    /// <summary>Waits until so many looks asked who is there, and for all there is to see.</summary>
    public Task UntilCountedAsync(int looks) => Rig.Follow.Rig.UntilAsync(
        () => Rig.Follow.Reader.Asks is [.., { IsACount: false }] asks && asks.Count(ask => ask.IsACount) == looks,
        $"The questions of look {looks}");

    /// <summary>Waits until the person has read this many lines.</summary>
    public Task UntilToldAsync(int lines) =>
        Rig.Follow.Rig.UntilAsync(() => Rig.Follow.Steps.Count >= lines, $"Line {lines}");

    /// <summary>The photos go on coming until the person has read this many lines.</summary>
    public Task TakeUntilToldAsync(int lines, int photos = 8) =>
        TakeUntilAsync(() => Rig.Follow.Steps.Count >= lines, photos);

    /// <summary>The photos go on coming until this is so, and no more than these.</summary>
    public async Task TakeUntilAsync(Func<bool> holds, int photos)
    {
        for (var photo = 0; photo < photos && !holds(); photo++)
        {
            await Rig.TakeAsync(1);
            // The finder has a thread of its own, and passes over a photo while it looks at another.
            await Task.Delay(TimeSpan.FromMilliseconds(20));
        }
    }

    /// <summary>Lets it go.</summary>
    public ValueTask DisposeAsync() => Rig.DisposeAsync();
}
