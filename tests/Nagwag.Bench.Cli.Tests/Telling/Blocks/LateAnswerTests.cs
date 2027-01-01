using Nagwag.Bench.Cli.Awake;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Movements.Waking.Words.Helpers;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Telling.Kinds;
using static Nagwag.Bench.Cli.Tests.Telling.ToldLinesRig;

namespace Nagwag.Bench.Cli.Tests.Telling.Blocks;

/// <summary>An answer about a photo from before a newer movement never reads as if it were about that one.</summary>
public sealed class LateAnswerTests
{
    /// <summary>It has the time of its own photo, and a block of its own below the newer heading.</summary>
    [Test]
    public async Task AnAnswerFromBeforeANewMovement_StandsUnderItsOwnTime()
    {
        await using var rig = new ToldLinesRig(awaitsPhotos: true);
        var host = new AwakeHost(null!, rig.Told.Say, rig.Told.SayBeside, rig.Told.SayPassing, rig.Clock,
            new WatchNotes(rig.Clock));
        host.TellFinding(new HelperFinding(HelperName.LookingAgent, "1 person", HelperSight.Somebody, Began));
        rig.Pass(18);
        rig.Tell(EyeNews.MotionNoticed);
        const string heading = "18:00:18 The motion sensor noticed something.";
        for (var tries = 0; rig.Screen.Texts.Count == 0 && tries < 200; tries++)
        {
            rig.Pass(0.1);
            await Task.Delay(10);
        }

        var late = new AwakeNews(Began, "They hold a crowbar.", Why: null, PhotoAt: Began) { IsOlder = true };
        host.Tell(late, new NewsOrigin(NoticingSensors.Radar, Photo: null));

        await rig.UntilSaidAsync(heading, "18:00:00  A moment earlier: They hold a crowbar.");
        Assert.That(rig.Screen.Draw(80), Does.Contain("\n\n● 18:00:00  A moment earlier:"));
    }
}
