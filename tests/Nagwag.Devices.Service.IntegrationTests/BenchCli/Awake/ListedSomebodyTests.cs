using Nagwag.Bench.Testing.Awake;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Testing;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.AwakeStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake;

/// <summary>
/// Somebody the reader listed, in a whole chat with a whole pretend Eye: the name the person reads, and the marks on
/// the photo they open.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class ListedSomebodyTests
{
    /// <summary>
    /// Somebody the reader listed has a name. The person reads it in the AI's words, without a number it made up, or in
    /// the program's own sentence when the AI told nothing.
    /// </summary>
    [TestCase("SomethingNew", "Man 1 sits at the desk. Man 7 isn't there.",
        "The man in the black coat sits at the desk. Man isn't there.")]
    [TestCase("NothingNew", "", ManOneIsThere)]
    public async Task SomebodyListed_IsToldOfByTheirName(string finding, string said, string told)
    {
        await using var eye = await StartInAnAlertAsync();
        using var photos = new PretendPhotos();
        var model = new ScriptedModel { Usage = Small };
        model.AddWords(OneMan());
        model.AddReply(End(finding, said));

        await BenchChat.RunAsync(model, Switches(), photos, async chat =>
        {
            await using var woken = await WokenChat.StartAsync(chat, eye);
            await MoveAsync(eye);
            await UntilLinesAsync(woken, 1, "What it says");

            Assert.That(woken.Lines[0], Does.EndWith($"  {told} {Offer}"));
            Assert.That(string.Join('\n', model.Requests.All[1].Parts.Values),
                Does.Contain("man, black coat, no hat or cap").And.Contain("no thing seen in the hands"));
        });
    }

    /// <summary>
    /// Whom the watch told of as man 1 is man 1 too on a photo the person then asks for. The reader of that one is sent
    /// the words about him, and no photo but the new one.
    /// </summary>
    [Test]
    public async Task OnAPhotoTheyAskFor_HeIsStillMan1()
    {
        const string him =
            """
            "looks":{"clothing":"coat","colour":"black","hat":"none","shoes":"cannot_tell","carries":"nothing"},
            "left":100,"top":100,"right":300,"bottom":600}],"marks":[]}
            """;
        const string start =
            """
            {"seen":[{"what":"A man.","pictures":[1]}],"cannot_tell":[],"people":"one","writing_to_you":false,
            "persons":[{"word":"man",
            """;
        var night = await File.ReadAllBytesAsync(
            RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));
        await using var eye = await StartInAnAlertAsync(picture: night);
        using var photos = new PretendPhotos();
        var model = new ScriptedModel { Usage = Small };
        model.AddWords(OneMan());
        model.AddReply(End("SomethingNew", "Man 1 is at the gate."));

        await BenchChat.RunAsync(model, Switches(), photos, async chat =>
        {
            await using var woken = await WokenChat.StartAsync(chat, eye);
            await MoveAsync(eye);
            await UntilAsync(() => woken.Lines.Any(line => line.Contains("at the gate")), "What the AI says");
            var asked = model.Requests.All.Count;

            var told = await chat.DescribeViewAsync($"""{start}"match":"on_the_list","like":1,{him}""");

            var toTheReader = string.Join('\n', model.Requests.All[asked + 1].Parts.Values);
            Assert.Multiple(() =>
            {
                Assert.That(told.Read, Does.Contain("man 1, who looks like man 1 of before, "));
                Assert.That(told.Read, Does.Not.Contain("man 2"));
                Assert.That(toTheReader, Does.Contain("People of earlier pictures").And.Contain("1: man"));
                Assert.That(toTheReader.Split("base64,"), Has.Length.EqualTo(2), "one photo, the new one");
            });
        });
    }

    /// <summary>
    /// A photo of nobody isn't offered, and still opens for a person who asks to see it, with no new picture taken.
    /// Somebody in it can't be shown, so asking for that goes to the AI.
    /// </summary>
    [Test]
    public async Task APhotoOfNobody_OpensWhenAskedFor()
    {
        await using var eye = await StartInAnAlertAsync();
        using var photos = new PretendPhotos();
        var model = new ScriptedModel { Usage = Small };
        model.AddWords("""{"people":0,"writing_to_you":false,"persons":[],"others":[],"changed":""}""");
        model.AddReply(End("NothingNew", ""));

        await BenchChat.RunAsync(model, Switches(), photos, async chat =>
        {
            await using var woken = await WokenChat.StartAsync(chat, eye);
            await MoveAsync(eye);
            await UntilAsync(() => model.Requests.All.Count > 0, "The look");
            var typed = (woken.Type("but show it, please"), woken.Type("show the person"));
            await UntilAsync(() => photos.Viewer.Given.Count == 1, "The photo");

            Assert.That(typed.Item1, Is.Empty);
            Assert.That(typed.Item2, Does.EndWith("show the person"));
            Assert.That(photos.Viewer.Given.Single().Jpeg, Is.EqualTo(Picture));
            Assert.That(eye.Camera.PicturesAsked, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// A knife that only the close-up of his hands shows is told of by the program, though the AI says nothing is new.
    /// </summary>
    [Test]
    public async Task AKnifeInHisHands_IsToldAtOnce()
    {
        var night = await File.ReadAllBytesAsync(
            RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));
        await using var eye = await StartInAnAlertAsync(picture: night);
        using var photos = new PretendPhotos();
        var model = new ScriptedModel { Usage = Small };
        model.AddWords(OneMan(box: "100,100,300,600"));
        model.AddWords("""{"hands":"holds something","thing":"knife","bag":"not seen"}""");
        model.AddReply(End("NothingNew", ""));
        var settings = Switches();
        settings[HandsEvery] = "00:00:10";

        await BenchChat.RunAsync(model, settings, photos, async chat =>
        {
            await using var woken = await WokenChat.StartAsync(chat, eye);
            await MoveAsync(eye);
            const string told = "They have what looks like a weapon or a break-in tool: a knife.";
            await UntilAsync(() => woken.Lines.Any(line => line.EndsWith($"  {told}", StringComparison.Ordinal)),
                "The warning", () => string.Join(" | ", woken.Lines));
            Assert.That(woken.Lines.Count(line => line.Contains("knife")), Is.EqualTo(1), "it is said once");

            Assert.That(model.Requests.All[1].Parts["tools"], Is.Empty, "the close-up goes to the reader");
        });
    }

    /// <summary>
    /// The photo opens with a mark round the person the model pointed at. When it gave no place, the photo opens as it
    /// was taken, and the person reads that nobody could be pointed at. They also read it when more people were counted
    /// than have a box.
    /// </summary>
    [TestCase("100,100,300,600", 1, true, null)]
    [TestCase("100,100,300,600", 2, true, "I couldn't point at everything on the photo.")]
    [TestCase("", 1, false, "I couldn't point at them on the photo.")]
    public async Task TheirPhoto_OpensWithItsMarks(string box, int people, bool isMarked, string? unmarked)
    {
        var night = await File.ReadAllBytesAsync(
            RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));
        await using var eye = await StartInAnAlertAsync(picture: night);
        using var photos = new PretendPhotos();
        var model = new ScriptedModel { Usage = Small };
        model.AddWords(OneMan(box: box, people: people));
        model.AddReply(End("SomethingNew", "Man 1 is at the gate."));

        await BenchChat.RunAsync(model, Switches(), photos, async chat =>
        {
            await using var woken = await WokenChat.StartAsync(chat, eye);
            await MoveAsync(eye);
            await UntilLinesAsync(woken, 1, "What it says");
            woken.TypeWhileAway("show me");
            await UntilAsync(() => woken.Lines.Count == 2, "The photo");

            var here = $"Here it is, from {woken.Lines[0][..5]}.";
            string[] lines = [unmarked is null ? here : $"{here} {unmarked}"];
            Assert.Multiple(() =>
            {
                Assert.That(woken.Lines.Skip(1), Is.EqualTo(lines));
                Assert.That(photos.Viewer.Given.Single().Path.EndsWith("-marked.jpg", StringComparison.Ordinal),
                    Is.EqualTo(isMarked));
                Assert.That((eye.Camera.PicturesAsked, model.Requests.All.Count), Is.EqualTo((1, 2)));
            });
        });
    }
}
