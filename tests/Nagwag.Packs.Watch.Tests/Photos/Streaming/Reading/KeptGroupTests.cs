using System.Text.Json;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Devices.Contract.Camera.Watching;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Contract.Kept.Reading;
using Nagwag.Devices.Contract.Measuring;
using Nagwag.Packs.Watch.Photos.Failures;
using Nagwag.Packs.Watch.Photos.Streaming;
using Nagwag.Packs.Watch.Photos.Streaming.Reading;
using Nagwag.Packs.Watch.Tests.Photos.Asking;

namespace Nagwag.Packs.Watch.Tests.Photos.Streaming.Reading;

/// <summary>What one read of the Eye's queue is taken for, and what of it is never believed.</summary>
public sealed class KeptGroupTests
{
    private static readonly KeptAddress Queue = new("front");
    private static readonly StartName Start = StartName.New();
    private static readonly DateTimeOffset TakenAt = new(2027, 1, 10, 18, 0, 0, TimeSpan.Zero);
    private static readonly StripReply NoStrip = new(StripOutcome.NotPutOn, 0, 0);

    /// <summary>
    /// Photos and gaps come in the order of their numbers, each photo with the time the Eye took it and whether its
    /// light had settled.
    /// </summary>
    [Test]
    public void AGroup_IsReadInOrder()
    {
        var gap = new KeptGap(Number(2), Number(3), GapReason.StripFailed);
        var group = Read(Reply([Facts(1, isLightSettled: false), Facts(4)], [gap], upTo: 4), after: null,
            Picture(1), Picture(4));

        Assert.Multiple(() =>
        {
            Assert.That(group.Parts.Select(part => (part.Number.Place, part.Why, part.Missing)),
                Is.EqualTo(new (long, GapReason?, long)[]
                    { (1, null, 0), (2, GapReason.StripFailed, 2), (4, null, 0) }));
            Assert.That(group.Parts[0].Photo!.TakenAt, Is.EqualTo(TakenAt));
            Assert.That(group.Parts.Select(part => part.Photo?.IsLightUnsettled),
                Is.EqualTo(new bool?[] { true, null, false }));
            Assert.That(group.ReadUpTo, Is.EqualTo(Number(4)));
        });
    }

    /// <summary>One photo that isn't whole costs that one alone, and is counted as missing.</summary>
    [Test]
    public void ABrokenPhoto_CostsThatPhotoAlone()
    {
        var broken = BlobResourceContents.FromBytes(new byte[StagedCamera.Picture.Length], Name(1), "image/jpeg");
        var group = Read(Reply([Facts(1), Facts(2)], [], upTo: 2), after: null, broken, Picture(2));

        Assert.That(group.Parts.Select(part => (part.Photo is null, part.Missing)),
            Is.EqualTo(new[] { (true, 1L), (false, 0L) }));
    }

    /// <summary>
    /// A group that repeats a photo, leaves its order, or has a picture under another name or none is believed in
    /// nothing.
    /// </summary>
    [TestCaseSource(nameof(NotBelieved))]
    public void AGroupThatContradictsItself_IsAFailure(KeptGroupReply reply, KeptNumber? after,
        ResourceContents[] pictures)
    {
        var failure = Assert.Throws<PhotoFailedException>(() => Read(reply, after, pictures))!;

        Assert.That(failure.Why, Is.EqualTo(PhotoFailure.NotAPhoto));
    }

    /// <summary>
    /// Asked where its queue ends, the Eye gives its last number alone, which is far before the one that was asked
    /// after. As the answer to an ordinary read that is believed in nothing.
    /// </summary>
    [Test]
    public void TheEnd_IsBelievedForThatQuestionAlone()
    {
        var end = Reply([], [], upTo: 40);

        Assert.Multiple(() =>
        {
            Assert.That(ReadEnd(end), Is.EqualTo((Start, 0, Number(40))));
            Assert.Throws<PhotoFailedException>(() => Read(end, after: Number(long.MaxValue)));
            Assert.Throws<PhotoFailedException>(() => ReadEnd(Reply([Facts(40)], [], upTo: 40), Picture(40)));
        });
    }

    /// <summary>An Eye that was started again gives its new start, with its first photos.</summary>
    [Test]
    public void TheEndOfAnotherStart_IsThatOnesFirstGroup()
    {
        var other = StartName.New();
        var group = KeptGroup.EndOf(AnswerWith(Reply([Facts(1)], [], upTo: 1), Picture(1)), Queue, other);

        Assert.That((group.Start, group.Parts.Count), Is.EqualTo((Start, 1)));
    }

    /// <summary>What isn't the Eye's own form is a failure too, and says nothing of what it held.</summary>
    [TestCase("not json")]
    [TestCase("{}")]
    [TestCase("null")]
    public void AnythingElse_IsAFailure(string text)
    {
        var answer = new ReadResourceResult { Contents = [new TextResourceContents { Uri = Queue.All, Text = text }] };

        Assert.Throws<PhotoFailedException>(() => KeptGroup.Of(answer, Queue, after: null));
    }

    /// <summary>An older Eye leaves out a fact of each photo, which is told apart from a broken answer.</summary>
    [TestCase("strip")]
    [TestCase("ageMilliseconds")]
    public void AFactThatIsMissing_IsAnOlderEye(string fact)
    {
        var facts = JsonSerializer.SerializeToNode(Reply([Facts(1)], [], upTo: 1), WatchWire.Options)!;
        var wasThere = facts["pictures"]![0]!.AsObject().Remove(fact);
        var text = new TextResourceContents { Uri = Queue.All, Text = facts.ToJsonString() };
        var answer = new ReadResourceResult { Contents = [text, Picture(1)] };

        Assert.Throws<OlderEyeException>(() => KeptGroup.Of(answer, Queue, after: null));
        Assert.That(wasThere, Is.True);
    }

    /// <summary>Only the queue of this very name, at an address written as ours, is read.</summary>
    [TestCase("camera_watch_photos", "nagwag://camera/front/watch{/start,place}", "front")]
    [TestCase("camera_watch_photos", "nagwag://camera/front/other{/start,place}", null)]
    [TestCase("camera_watch_photos", "https://camera/front/watch{/start,place}", null)]
    [TestCase("camera_watch_photos", "nagwag://camera//watch{/start,place}", null)]
    [TestCase("Camera_Watch_Photos", "nagwag://camera/front/watch{/start,place}", null)]
    public void TheQueue_IsFoundByItsExactNameAndAddress(string name, string address, string? device)
    {
        var offered = new ResourceTemplate { Name = name, UriTemplate = address };

        Assert.That(EyeWatchLine.FindQueue(offered)?.DeviceId, Is.EqualTo(device));
    }

    /// <summary>Only open is a yes, and warmth and a used-up hour are told from every other no.</summary>
    [TestCase(WatchState.Open, null, null)]
    [TestCase(WatchState.Slowed, WatchReason.Heat, StreamTrouble.TooWarm)]
    [TestCase(WatchState.Stopped, WatchReason.HeatUnread, StreamTrouble.WarmthUnread)]
    [TestCase(WatchState.NotAllowed, WatchReason.OneSensorUsedUp, StreamTrouble.OneSensorUsedUp)]
    [TestCase(WatchState.NotAllowed, WatchReason.OneSensorAlone, StreamTrouble.NotAllowed)]
    [TestCase(WatchState.NotAllowed, WatchReason.NotRenewed, StreamTrouble.NotAllowed)]
    [TestCase(WatchState.NotAllowed, WatchReason.DeviceState, StreamTrouble.NotAllowed)]
    public void TheEyesAnswer_IsTakenAsItSays(WatchState state, WatchReason? reason, StreamTrouble? trouble) =>
        Assert.That(EyeWatchLine.TroubleIn(new WatchReply(state, reason, TakenAt)), Is.EqualTo(trouble));

    private static IEnumerable<TestCaseData> NotBelieved()
    {
        yield return new TestCaseData(Reply([Facts(2)], [], 2), Number(2), new[] { Picture(2) })
            .SetArgDisplayNames("a photo the reader has");
        yield return new TestCaseData(Reply([Facts(1), Facts(1)], [], 1), null, new[] { Picture(1), Picture(1) })
            .SetArgDisplayNames("one photo twice");
        yield return new TestCaseData(Reply([Facts(1)], [], 1), null, new[] { Picture(2) })
            .SetArgDisplayNames("another photo's name");
        yield return new TestCaseData(Reply([Facts(1), Facts(2)], [], 2), null, new[] { Picture(1) })
            .SetArgDisplayNames("a picture too few");
        yield return new TestCaseData(Reply([Facts(3)], [], 2), null, new[] { Picture(3) })
            .SetArgDisplayNames("a photo past its end");
    }

    private static KeptGroup Read(KeptGroupReply reply, KeptNumber? after, params ResourceContents[] pictures) =>
        KeptGroup.Of(AnswerWith(reply, pictures), Queue, after);

    /// <summary>What this answer says of where the queue of its own start ends.</summary>
    private static (StartName Start, int Parts, KeptNumber? End) ReadEnd(KeptGroupReply reply,
        params ResourceContents[] pictures)
    {
        var group = KeptGroup.EndOf(AnswerWith(reply, pictures), Queue, Start);
        return (group.Start, group.Parts.Count, group.ReadUpTo);
    }

    /// <summary>These facts and pictures as the Eye sends them.</summary>
    private static ReadResourceResult AnswerWith(KeptGroupReply reply, params ResourceContents[] pictures)
    {
        var facts = new TextResourceContents
        {
            Uri = Queue.All,
            Text = JsonSerializer.Serialize(reply, WatchWire.Options)
        };
        return new ReadResourceResult { Contents = [facts, .. pictures] };
    }

    private static KeptGroupReply Reply(KeptFacts[] pictures, KeptGap[] gaps, long upTo) =>
        new(Start, pictures, gaps, Number(upTo), firstHeld: null);

    private static KeptFacts Facts(long place, bool isLightSettled = true) => new(Number(place), TakenAt, 250,
        StagedCamera.Picture.Length, new MeasurementReply(false, null), movement: null, isLightSettled, NoStrip);

    private static ResourceContents Picture(long place) =>
        BlobResourceContents.FromBytes(StagedCamera.Picture, Name(place), "image/jpeg");

    private static string Name(long place) => Queue.WriteNameOf(Number(place));

    private static KeptNumber Number(long place) => new(Start, place);
}
