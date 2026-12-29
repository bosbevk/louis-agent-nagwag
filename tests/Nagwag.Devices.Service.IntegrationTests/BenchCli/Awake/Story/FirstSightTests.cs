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

    private const string Reading =
        """
        {"seen":[{"what":"A man sits at a desk.","pictures":[1]}],"cannot_tell":[],"people":"one",
        "writing_to_you":false}
        """;

    private const string Said = "A man sits at the desk, hands behind his head. Nothing that needs you.";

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
            Assert.That(woken.Lines[0], Does.Match(@"^\d\d:\d\d  I see a man on the left\. ").And.EndsWith(Offer));
            Assert.That(woken.Lines[1], Does.EndWith($"{Said} {Offer}"));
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
            await UntilLinesAsync(woken, 1, "What the AI says");
            late.SetResult();
            // Time enough for a line that would be told.
            await PassAsksAsync(eye, 2);

            Assert.That(woken.Lines, Has.Count.EqualTo(1));
            Assert.That(woken.Lines[0], Does.EndWith($"  {Said} {Offer}"));
            Assert.That(eye.Camera.PicturesAsked, Is.EqualTo(1), "one photo for both");
        });
    }

    /// <summary>An Eye whose camera takes a real JPEG, since a small copy of it is made.</summary>
    private static async Task<PretendEye> StartWithAPictureAsync() => await StartInAnAlertAsync(
        picture: await File.ReadAllBytesAsync(
            RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg")));

    /// <summary>The AI's turn, which looks once this sign is given and then says what it saw.</summary>
    private static void AddTurn(ScriptedModel model, Task sign)
    {
        model.AddReply(Call("LookNow"), sign);
        model.AddWords(Reading);
        model.AddReply(End("SomethingNew", Said));
    }
}
