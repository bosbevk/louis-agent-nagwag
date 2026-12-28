using System.Diagnostics;
using ModelContextProtocol.Protocol;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Devices.Service.IntegrationTests.WatchPack.Photos.Turns;

/// <summary>
/// The Eye takes one photo at a time, so a person's own and one that opens by itself are asked for one after the other,
/// over a real connection. One by itself is asked for once, and only when a last look allows it.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class PhotoTurnTests
{
    private static readonly byte[] Picture = [0xFF, 0xD8, 0xFF, 1, 2, 3, 0xFF, 0xD9];
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan Short = TimeSpan.FromSeconds(2);

    /// <summary>How long the Eye has to let its camera go.</summary>
    private static readonly TimeSpan LetGo = TimeSpan.FromSeconds(1);

    /// <summary>
    /// A person's own photo waits for one by itself that hangs, and comes once that one gave up and the Eye had time to
    /// let its camera go. The Eye never has two asks at once.
    /// </summary>
    [Test]
    public async Task APersonsOwn_WaitsForOneByItself_AndThenComes()
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        var (open, most, asks) = (0, 0, 0);
        eye.Stage(RequestMethods.ToolsCall, async (context, next) =>
        {
            most = Math.Max(most, Interlocked.Increment(ref open));
            try
            {
                if (Interlocked.Increment(ref asks) == 1) await StagedEye.NeverAnswerAsync(context, next);
                else await next(context);
            }
            finally
            {
                Interlocked.Decrement(ref open);
            }
        });
        var photographer = new EyePhotographer(eye.Address, PhotoLimits.Default);

        var since = Stopwatch.StartNew();
        var byItself = photographer.TakeByItselfAsync(Short, LetGo, Allow, CancellationToken.None);
        await UntilAsync(() => Volatile.Read(ref asks) == 1);
        var own = photographer.TakeAsync(CancellationToken.None);

        Assert.That((await own.WaitAsync(Patience)).Jpeg.ToArray(), Is.EqualTo(Picture));
        // A little less than both together, since a timer may fire some milliseconds early.
        Assert.That(since.Elapsed, Is.GreaterThan(Short + LetGo - TimeSpan.FromMilliseconds(100)));
        Assert.That(Assert.CatchAsync<PhotoFailedException>(() => byItself)!.Why, Is.EqualTo(PhotoFailure.TimedOut));
        Assert.That(most, Is.EqualTo(1));
    }

    /// <summary>
    /// One by itself that waits behind a person's own gives up when its time is over, with nothing asked for it, and
    /// theirs goes on.
    /// </summary>
    [Test]
    public async Task OneByItself_GivesUpBehindAPersonsOwn()
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        eye.Stage(RequestMethods.ToolsCall, StagedEye.NeverAnswerAsync);
        var photographer = new EyePhotographer(eye.Address, PhotoLimits.Default);
        using var stop = new CancellationTokenSource();
        var own = photographer.TakeAsync(stop.Token);
        await UntilAsync(() => eye.CountOf(RequestMethods.ToolsCall) == 1);
        var looks = 0;

        var failed = Assert.CatchAsync<PhotoFailedException>(() => photographer.TakeByItselfAsync(Short, LetGo, _ =>
        {
            looks++;
            return Task.FromResult(true);
        }, CancellationToken.None));

        Assert.That(failed!.Why, Is.EqualTo(PhotoFailure.TimedOut));
        Assert.That(looks, Is.Zero);
        Assert.That(own.IsCompleted, Is.False);
        await stop.CancelAsync();
        Assert.CatchAsync<OperationCanceledException>(() => own);
    }

    /// <summary>
    /// A person's own photo that the Eye cut off is asked for once more. One by itself isn't, whatever the Eye said.
    /// </summary>
    [Test]
    public async Task OneByItself_IsNeverAskedForTwice([Values] bool isCutOff)
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        if (isCutOff) eye.CutOffEveryPicture();
        else eye.Refusal = "Too warm to take one now.";
        var photographer = new EyePhotographer(eye.Address, PhotoLimits.Default);

        var failed = Assert.CatchAsync<PhotoFailedException>(() =>
            photographer.TakeByItselfAsync(Patience, LetGo, Allow, CancellationToken.None));
        var asked = eye.CountOf(RequestMethods.ToolsCall);
        Assert.CatchAsync<PhotoFailedException>(() => photographer.TakeAsync(CancellationToken.None));

        Assert.That(failed!.Why, Is.EqualTo(isCutOff ? PhotoFailure.CutOff : PhotoFailure.Refused));
        Assert.That(asked, Is.EqualTo(1));
        Assert.That(eye.CountOf(RequestMethods.ToolsCall) - asked, Is.EqualTo(isCutOff ? 2 : 1));
    }

    /// <summary>When the last look says no, the Eye hears nothing at all, and the next photo has its turn.</summary>
    [Test]
    public async Task WhenTheLookSaysNo_TheEyeHearsNothing()
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        var photographer = new EyePhotographer(eye.Address, PhotoLimits.Default);

        var none = await photographer.TakeByItselfAsync(Patience, LetGo, _ => Task.FromResult(false),
            CancellationToken.None);
        var heard = eye.Heard;
        var own = await photographer.TakeAsync(CancellationToken.None).WaitAsync(Patience);

        Assert.That(none, Is.Null);
        Assert.That(heard, Is.Zero);
        Assert.That(own.Jpeg.ToArray(), Is.EqualTo(Picture));
    }

    /// <summary>Whoever stops one that still waits for its turn gets that at once.</summary>
    [Test]
    public async Task AStop_EndsTheWaitForATurn()
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        eye.Stage(RequestMethods.ToolsCall, StagedEye.NeverAnswerAsync);
        var photographer = new EyePhotographer(eye.Address, PhotoLimits.Default);
        using var stop = new CancellationTokenSource();
        var first = photographer.TakeAsync(stop.Token);
        await UntilAsync(() => eye.CountOf(RequestMethods.ToolsCall) == 1);
        using var stopSecond = new CancellationTokenSource();
        var second = photographer.TakeByItselfAsync(Patience, LetGo, Allow, stopSecond.Token);

        var began = Stopwatch.GetTimestamp();
        await stopSecond.CancelAsync();
        Assert.CatchAsync<OperationCanceledException>(() => second);

        Assert.That(Stopwatch.GetElapsedTime(began), Is.LessThan(Short));
        await stop.CancelAsync();
        Assert.CatchAsync<OperationCanceledException>(() => first);
    }

    /// <summary>A look that lets every photo through.</summary>
    private static Task<bool> Allow(CancellationToken ending) => Task.FromResult(true);

    /// <summary>Waits until this holds, and fails when it never does.</summary>
    private static async Task UntilAsync(Func<bool> holds)
    {
        using var over = new CancellationTokenSource(Patience);
        while (!holds()) await Task.Delay(TimeSpan.FromMilliseconds(10), over.Token);
    }
}
