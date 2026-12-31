using System.Net;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Money;

/// <summary>A turn whose photo was read before the model took no more requests.</summary>
public sealed class RefusedTurnTests
{
    /// <summary>Whoever the photo shows is told of, and with no credit left that is told after them.</summary>
    [TestCase(HttpStatusCode.TooManyRequests, "One")]
    [TestCase(HttpStatusCode.PaymentRequired, "One,NoCredit")]
    public async Task WhoeverThePhotoShows_IsToldOfFirst(HttpStatusCode status, string told)
    {
        await using var rig = new AwakeRig();
        rig.Model = (_, _) => throw Refuse(rig, status, PeopleSeen.One);
        rig.Move();
        await rig.UntilToldAsync(told.Split(',').Length);

        Assert.That(string.Join(",", rig.Told.Select(news => $"{news.Sees}{news.Why}")), Is.EqualTo(told));
    }

    /// <summary>The AI's own word, given before the credit ran out, is told too.</summary>
    [Test]
    public async Task WhatTheAiSaidBeforeTheCreditRanOut_IsTold()
    {
        await using var rig = new AwakeRig();
        rig.Model = async (_, _) =>
        {
            await rig.SayAsync("A man sits at the desk.");
            throw new HttpRequestException("no", null, HttpStatusCode.PaymentRequired);
        };
        rig.Move();
        await rig.UntilAsync(() => rig.Told.Any(news => news.Why == NoLook.NoCredit), "That the credit is used up");

        Assert.That(rig.Told.Select(news => news.Said), Is.EqualTo(new[] { "A man sits at the desk.", null }));
    }

    /// <summary>With nobody in its photo, a turn that ran out of credit says that alone.</summary>
    [Test]
    public async Task WithNobodyInThePhoto_OnlyTheCreditIsTold()
    {
        await using var rig = new AwakeRig();
        rig.Model = (_, _) => throw Refuse(rig, HttpStatusCode.PaymentRequired, PeopleSeen.None);
        rig.Move();
        await rig.UntilAsync(() => rig.Log.Lines.Count == 3, "The fault, the turn and the credit in the log");

        Assert.That(rig.Told.Select(news => news.Why), Is.EqualTo(new NoLook?[] { NoLook.NoCredit }));
    }

    /// <summary>
    /// While the credit is used up nothing says that it is still looking or what it saw last, also in the later tries,
    /// of which the person hears nothing.
    /// </summary>
    [Test]
    public async Task WithNoCredit_NothingSaysItIsStillLooking()
    {
        await using var rig = new AwakeRig();
        rig.Model = (_, _) => throw Refuse(rig, HttpStatusCode.PaymentRequired, PeopleSeen.None);
        rig.Watch.Hear(SensorsNow.Notices);
        rig.Move();
        for (var turn = 1; turn <= 2; turn++)
        {
            await rig.UntilAsync(() => rig.Clock.CountSet(WakeLimits.AfterNoCredit) >= 2 * turn, $"Rest {turn}");
            if (turn == 1) rig.Clock.Advance(WakeLimits.AfterNoCredit);
        }

        rig.Watch.Hear(SensorsNow.Nothing);

        Assert.That((rig.Calls.Count, rig.Signs.Count), Is.EqualTo((2, 0)));
    }

    /// <summary>It rests after every refused turn, whoever its photo shows.</summary>
    [TestCase(PeopleSeen.None)]
    [TestCase(PeopleSeen.One)]
    public async Task ARefusedTurn_IsFollowedByARest(PeopleSeen people)
    {
        await using var rig = new AwakeRig();
        rig.Model = (_, _) => throw Refuse(rig, HttpStatusCode.TooManyRequests, people);
        rig.Watch.Hear(SensorsNow.Notices);
        rig.Move();
        // The first such wait is that of the sensor's line, which is held as long.
        await rig.UntilAsync(() => rig.Calls.Count > 1 || rig.Clock.CountSet(WakeLimits.AfterAFailure) > 1,
            "What follows the first turn");
        var atOnce = rig.Calls.Count;
        rig.Clock.Advance(WakeLimits.AfterAFailure);
        await rig.UntilAsync(() => rig.Calls.Count >= 2, "The next turn");

        Assert.That(atOnce, Is.EqualTo(1));
    }

    /// <summary>Has the turn's photo read, showing these people, and gives the refusal that follows.</summary>
    private static HttpRequestException Refuse(AwakeRig rig, HttpStatusCode status, PeopleSeen people)
    {
        rig.Turn.TakePhoto(CancellationToken.None);
        rig.Turn.NoteSeen(EventPhotosRig.APhoto, new PictureReading([], [], people, false), CancellationToken.None);
        return new HttpRequestException("no", null, status);
    }
}
