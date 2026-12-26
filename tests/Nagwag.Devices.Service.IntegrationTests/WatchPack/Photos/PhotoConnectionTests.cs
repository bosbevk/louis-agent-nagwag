using System.Collections.Concurrent;
using System.Diagnostics;
using ModelContextProtocol.Protocol;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Devices.Service.IntegrationTests.WatchPack.Photos;

/// <summary>
/// The connection a photo is taken over: closing it holds nobody up, and no more than two lines are open at once.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class PhotoConnectionTests
{
    /// <summary>How long a thing may take that should be over at once.</summary>
    private static readonly TimeSpan AtOnce = TimeSpan.FromSeconds(3);

    /// <summary>The smallest thing that starts and ends as a JPEG does.</summary>
    private static readonly byte[] Picture = [0xFF, 0xD8, 0xFF, 1, 2, 3, 0xFF, 0xD9];

    /// <summary>A photo that is there is given at once, however the Eye takes the end of the talk.</summary>
    [Test]
    public async Task APhoto_IsNotHeldUpByTheClosing()
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        eye.KeepASession();

        var taking = new EyePhotographer(eye.Address, PhotoLimits.Default).TakeAsync(CancellationToken.None);

        Assert.That(async () => await taking.WaitAsync(AtOnce), Throws.Nothing, "the photo wasn't given at once");
        Assert.That((await taking).Jpeg.ToArray(), Is.EqualTo(Picture));
    }

    /// <summary>
    /// A person's own stop is over at once too, while the picture is taken and while the Eye is still being opened.
    /// </summary>
    [TestCase(RequestMethods.ToolsCall, TestName = "AStop_WhileTaking_IsNotHeldUpByTheClosing")]
    [TestCase(NotificationMethods.InitializedNotification, TestName = "AStop_WhileOpening_IsNotHeldUpByTheClosing")]
    public async Task AStop_IsNotHeldUpByTheClosing(string method)
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        eye.KeepASession();
        using var leaving = new CancellationTokenSource();
        eye.Stage(method, async (context, next) =>
        {
            await leaving.CancelAsync();
            await StagedEye.NeverAnswerAsync(context, next);
        });

        var taking = new EyePhotographer(eye.Address, PhotoLimits.Default).TakeAsync(leaving.Token);

        Assert.That(async () => await taking.WaitAsync(AtOnce), Throws.InstanceOf<OperationCanceledException>());
        Assert.That(eye.CountOf(method), Is.EqualTo(1), "it was stopped while this was asked");
    }

    /// <summary>
    /// An Eye may ask the caller things of its own before it answers. However many those are, at most two answers to
    /// them are under way at once, and it is over in the photo's own time.
    /// </summary>
    [Test]
    public async Task WhatAnEyeAsks_IsAnsweredAFewAtATime()
    {
        await using var eye = await StagedEye.StartAsync(Picture);
        eye.AskFirst(200);
        var open = 0;
        var atOnce = new ConcurrentQueue<int>();
        eye.Stage(StagedEye.Answer, async (context, next) =>
        {
            atOnce.Enqueue(Interlocked.Increment(ref open));
            await StagedEye.NeverAnswerAsync(context, next);
        });
        // The picture takes a while to come, so every answer that may go out has gone by then.
        eye.Stage(RequestMethods.ResourcesRead, async (context, next) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(1), context.RequestAborted);
            await next(context);
        });
        var waited = Stopwatch.StartNew();

        await EndOfAsync(eye.Address, PhotoLimits.Default with { Time = TimeSpan.FromSeconds(2) });

        Assert.Multiple(() =>
        {
            Assert.That(waited.Elapsed, Is.LessThan(TimeSpan.FromSeconds(3.5)));
            Assert.That(atOnce, Is.Not.Empty, "no answer went out at all");
            Assert.That(atOnce, Has.All.LessThanOrEqualTo(2));
        });
    }

    /// <summary>Takes a photo and waits for its end, with a photo or without one.</summary>
    private static async Task EndOfAsync(Uri address, PhotoLimits limits)
    {
        try
        {
            await new EyePhotographer(address, limits).TakeAsync(CancellationToken.None)
                .WaitAsync(TimeSpan.FromSeconds(20));
        }
        catch (PhotoFailedException)
        {
            // Whether there is a photo isn't what is asked here.
        }
    }
}
