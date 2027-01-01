using System.Diagnostics;
using Nagwag.Bench.Testing.Awake;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Testing;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.AwakeStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.Story;

/// <summary>
/// Who is there at first sight, beside the AI's own words about the same photo, in a whole chat with a whole pretend
/// Eye. Either may be done first, so each test holds back the one that comes second.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class FirstSightTests
{
    private const string AMan = """{"count":1,"who":"man","where":"left","sure":true}""";

    private static readonly string Reading = OneMan();

    private const string Said = "Man 1 sits at the desk, hands behind his head. Nothing that needs you.";

    /// <summary>
    /// The same as the person reads it: by what he wears, with no number, and without that nothing needs them.
    /// </summary>
    private const string SaidToThem = "The man in the black coat sits at the desk, hands behind his head.";

    /// <summary>First sight comes first: the person reads who is there, then the AI's words, of one photo.</summary>
    [Test]
    public async Task WhoIsThere_IsReadAtFirstSight_BeforeTheAisOwnWords()
    {
        await using var eye = await StartWithAPictureAsync();
        using var photos = new PretendPhotos();
        var isRead = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var model = new ScriptedModel { FirstSight = AMan, Usage = Small };
        AddTurn(model, isRead.Task);

        await BenchChat.RunAsync(model, Switches(), photos, async chat =>
        {
            await using var woken = await WokenChat.StartAsync(chat, eye);
            eye.Presence.Sense(Reading(someone: false));
            await PassAsksAsync(eye, 2);
            // Timed from the moment the sensors notice.
            eye.Presence.Sense(Reading(someone: true));
            var since = Stopwatch.StartNew();
            await UntilAsync(() => woken.VisitLine is not null, "The sensors' line");
            var sensors = since.Elapsed;
            await UntilLinesAsync(woken, 1, "Who is there");
            var who = since.Elapsed;
            isRead.SetResult();
            await UntilLinesAsync(woken, 2, "What the AI says");

            TestContext.Out.WriteLine(
                $"Movement to the sensors' line {sensors.TotalMilliseconds:0} ms, to who is there " +
                $"{who.TotalMilliseconds:0} ms, to the AI's words {since.Elapsed.TotalMilliseconds:0} ms.");
            Assert.That(woken.Lines[0], Does.Match(@"^\d\d:\d\d:\d\d  I see a man on the left\. ").And.EndsWith(Offer));
            Assert.That(woken.Lines[1], Does.EndWith(SaidToThem), "the first line has asked already");
            Assert.That(eye.Camera.PicturesAsked, Is.EqualTo(1), "one photo for both");
            Assert.That(model.FirstSightRequests.All, Has.Count.EqualTo(1));
        });
    }

    /// <summary>
    /// The AI comes first: the person reads its words, and no first sight after them, though that is answered in the
    /// end by a model that takes no notice of the stop.
    /// </summary>
    [Test]
    public async Task AFirstSightThatComesAfterTheAisWords_IsNeverTold()
    {
        await using var eye = await StartWithAPictureAsync();
        using var photos = new PretendPhotos();
        var isAsked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var late = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var model = new ScriptedModel
        {
            FirstSight = AMan,
            BeforeFirstSight = _ =>
            {
                isAsked.TrySetResult();
                return late.Task;
            },
            Usage = Small
        };
        AddTurn(model, isAsked.Task);

        await BenchChat.RunAsync(model, Switches(), photos, async chat =>
        {
            await using var woken = await WokenChat.StartAsync(chat, eye);
            await MoveAsync(eye);
            await UntilAsync(() => woken.Lines.Any(line => line.Contains(SaidToThem)), "What the AI says");
            var before = woken.Lines.Count;
            late.SetResult();
            // Time enough for a line that would be told.
            await PassAsksAsync(eye, 2);

            Assert.That(woken.Lines, Has.Count.EqualTo(before).And.None.Contains("I see a man"));
            Assert.That(eye.Camera.PicturesAsked, Is.EqualTo(1), "one photo for both");
        });
    }

    /// <summary>An Eye whose camera takes a real JPEG, since a small copy of it is made.</summary>
    private static async Task<PretendEye> StartWithAPictureAsync() => await StartInAnAlertAsync(
        picture: await File.ReadAllBytesAsync(
            RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg")));

    /// <summary>The program's look, read once this sign is given, and then what the AI says of it.</summary>
    private static void AddTurn(ScriptedModel model, Task sign)
    {
        model.AddWords(Reading, sign);
        model.AddReply(End("SomethingNew", Said));
    }
}
