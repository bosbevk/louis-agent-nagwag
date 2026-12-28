using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Asking;
using Nagwag.Packs.Watch.Photos.Failures;
using static Nagwag.Packs.Watch.Tests.Photos.Asking.StagedCamera;

namespace Nagwag.Packs.Watch.Tests.Photos.Asking;

/// <summary>
/// A photo that came too soon, met a busy camera or was cut off is asked for again: at most two stills and two waits,
/// with the turn free for others meanwhile.
/// </summary>
public sealed class AskingAgainTests
{
    private static readonly TimeSpan Still = TimeSpan.FromSeconds(4);
    private static readonly TimeSpan Rest = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Refused with 7 seconds left, it is asked for once more, 7 seconds later and not sooner. Whoever asks during the
    /// wait has theirs at once.
    /// </summary>
    [Test]
    public async Task TooSoon_IsAskedOnceMore_WhenTheSecondsAreOver()
    {
        var camera = new StagedCamera();
        camera.Refusals.Enqueue(RefusalWith(ToolRefusal.TooSoon, 7));
        var photographer = PhotographerAt(camera);

        var waiting = photographer.TakeAsync(CancellationToken.None);
        await camera.UntilAsync(() => camera.Clock.Runs(TimeSpan.FromSeconds(7)) || waiting.IsCompleted, "The wait");
        var other = await photographer.TakeAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(20));
        camera.Clock.Advance(TimeSpan.FromSeconds(6.9));
        var asksBefore = camera.Asks;
        camera.Clock.Advance(TimeSpan.FromSeconds(0.1));

        Assert.That((await waiting).Jpeg.ToArray(), Is.EqualTo(Picture));
        Assert.That(other.Jpeg.ToArray(), Is.EqualTo(Picture));
        Assert.That((asksBefore, camera.Asks), Is.EqualTo((2, 3)));
    }

    /// <summary>
    /// What each answer brings, the last one of these: a wait in seconds, zero for at once, or none when it stands.
    /// </summary>
    [TestCase("soon 10", 10)]
    [TestCase("soon 11", null)]
    [TestCase("soon 60", null)]
    [TestCase("soon", null)]
    [TestCase("busy", 1)]
    [TestCase("no code", null)]
    [TestCase("state", null)]
    [TestCase("cut off", 0)]
    [TestCase("cut off, cut off", null)]
    [TestCase("soon 5, soon 5", null)]
    [TestCase("soon 8, cut off, soon 10", 10)]
    [TestCase("soon 8, cut off, soon 10, cut off", null)]
    [TestCase("busy, busy, soon 3", 3)]
    [TestCase("busy, soon 3, busy", null)]
    [TestCase("busy, soon 3, cut off, soon 10", null)]
    public void EachAnswer_BringsItsWait(string answers, int? seconds)
    {
        var again = new AskingAgain(new StagedCamera().Clock);

        TimeSpan? wait = null;
        foreach (var answer in answers.Split(", ")) wait = again.WaitAfter(AnswerNamed(answer));

        Assert.That(wait?.TotalSeconds, Is.EqualTo(seconds));
    }

    /// <summary>
    /// A photo a person asks for and one that takes itself come at one moment on a slowed camera. Both come, the second
    /// still 10 seconds after the first one's end, and neither hears that the camera is busy.
    /// </summary>
    [Test]
    public async Task TwoAtOneMoment_OnASlowedCamera_BothCome()
    {
        var camera = new StagedCamera { StillTakes = Still, IsSlowed = true };
        var photographer = PhotographerAt(camera);

        var byItself = photographer.TakeByItselfAsync(EventPhotoLimits.Default.UntilAsked,
            EventPhotoLimits.Default.Try, new FreeGuard(), CancellationToken.None);
        var persons = photographer.TakeAsync(CancellationToken.None);
        await camera.PassAsync(Still);
        await camera.PassAsync(Rest);
        await camera.PassAsync(Still);

        Assert.That((await byItself)?.Jpeg.ToArray(), Is.EqualTo(Picture));
        Assert.That((await persons).Jpeg.ToArray(), Is.EqualTo(Picture));
        Assert.That(camera.Stills[1] - camera.Stills[0], Is.EqualTo(Still + Rest));
        Assert.That(camera.BusyAnswers, Is.Zero);
    }

    /// <summary>
    /// The state changes 2 seconds into a still. The photo comes with the second one, at once on a cool camera and
    /// after its rest on a slowed one.
    /// </summary>
    [Test]
    public async Task AStillCutOff_ComesWithTheNext([Values] bool isSlowed)
    {
        var brokenOffAfter = TimeSpan.FromSeconds(2);
        var camera = new StagedCamera { StillTakes = Still, IsSlowed = isSlowed, BreaksOffAfter = brokenOffAfter };

        var taking = PhotographerAt(camera).TakeAsync(CancellationToken.None);
        await camera.PassAsync(brokenOffAfter);
        if (isSlowed) await camera.PassAsync(Rest);
        await camera.PassAsync(Still);

        Assert.That((await taking).Jpeg.ToArray(), Is.EqualTo(Picture));
        Assert.That(camera.Stills, Has.Count.EqualTo(2));
    }

    /// <summary>
    /// Another program is at the camera with a still of 4 seconds. The photo's own still begins within a second of the
    /// camera being free.
    /// </summary>
    [Test]
    public async Task ABusyCamera_IsAskedEverySecond_UntilItIsFree()
    {
        var camera = new StagedCamera { StillTakes = Still };
        var others = PhotographerAt(camera).TakeAsync(CancellationToken.None);
        await camera.UntilAsync(() => camera.Clock.Runs(Still), "The other's still");
        camera.Clock.Advance(TimeSpan.FromSeconds(0.5));

        var taking = PhotographerAt(camera).TakeAsync(CancellationToken.None);
        for (var second = 1; second <= 4; second++) await camera.PassAsync(TimeSpan.FromSeconds(1));
        await camera.PassAsync(Still);

        await others;
        Assert.That((await taking).Jpeg.ToArray(), Is.EqualTo(Picture));
        Assert.That(camera.Stills[1] - camera.Stills[0], Is.EqualTo(TimeSpan.FromSeconds(4.5)));
    }

    /// <summary>A camera that never comes free is asked for 11 seconds, and then it is said to be busy, once.</summary>
    [Test]
    public async Task ACameraNeverFree_IsGivenUpAfterElevenSeconds()
    {
        var camera = new StagedCamera();
        for (var ask = 0; ask < 30; ask++) camera.Refusals.Enqueue(RefusalWith(ToolRefusal.CameraBusy));

        var taking = PhotographerAt(camera).TakeAsync(CancellationToken.None);
        for (var second = 1; second <= 11; second++) await camera.PassAsync(TimeSpan.FromSeconds(1));

        var failed = Assert.CatchAsync<PhotoFailedException>(() => taking.WaitAsync(TimeSpan.FromSeconds(20)));
        Assert.That((failed!.Why, camera.Asks), Is.EqualTo((PhotoFailure.CameraBusy, 12)));
    }

    /// <summary>A photographer at this camera, with the program's own limits.</summary>
    private static EyePhotographer PhotographerAt(StagedCamera camera) =>
        new(camera.OpenAsync, PhotoLimits.Default, camera.Clock);

    /// <summary>The refusal a case names, with its seconds behind it.</summary>
    private static ModelContextProtocol.Protocol.CallToolResult AnswerNamed(string name) => name.Split(' ') switch
    {
        ["soon", var seconds] => RefusalWith(ToolRefusal.TooSoon, int.Parse(seconds)),
        ["soon"] => RefusalWith(ToolRefusal.TooSoon),
        ["busy"] => RefusalWith(ToolRefusal.CameraBusy),
        ["state"] => RefusalWith(ToolRefusal.StateRefused),
        ["cut", _] => RefusalWith(ToolRefusal.StateChanged),
        _ => RefusalWith(code: null)
    };
}
