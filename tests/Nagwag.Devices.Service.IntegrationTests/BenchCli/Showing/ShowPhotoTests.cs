using System.Text;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing;

/// <summary>
/// The person at the bench asks for a picture, and it opens on their own screen. The AI hears when it was taken and
/// where the camera faced, and never gets the picture, its link or where its file is.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class ShowPhotoTests
{
    /// <summary>What stands in the middle of the picture, and in no other text.</summary>
    private const string Middle = "a picture nobody else has, long enough to be found";

    /// <summary>A small picture by its start and its end.</summary>
    private static readonly byte[] Picture = [0xFF, 0xD8, 0xFF, .. Encoding.ASCII.GetBytes(Middle), 0xFF, 0xD9];

    /// <summary>Asked for a picture, the camera takes one, and that one opens once on the person's screen.</summary>
    [Test]
    public async Task TakeAPicture_OpensThePhotoThatWasJustTaken()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        eye.Camera.Show(Picture);
        await eye.Camera.FaceAsync(new AimAngles(-17, 4));
        using var photos = new PretendPhotos();

        await BenchChat.RunAsync(photos, async chat =>
        {
            var shown = await chat.ShowPhotoAsync();

            Assert.Multiple(() =>
            {
                Assert.That(shown.Asked, Is.Empty, "it needs no yes");
                Assert.That(shown.Read, Does.StartWith("The photo was handed to the person's screen."));
                Assert.That(shown.Read, Does.Contain("facing pan -17 and tilt 4 degrees."));
                Assert.That(eye.Camera.Taken, Has.Count.EqualTo(1));
                Assert.That(photos.Viewer.Given, Has.Count.EqualTo(1));
                Assert.That(photos.Viewer.Given.SingleOrDefault()?.Jpeg, Is.EqualTo(Picture));
                Assert.That(photos.Viewer.Given.Select(photo => photo.Path), Is.EqualTo(photos.Kept));
            });
        });
    }

    /// <summary>
    /// Nothing the AI was sent holds the picture, a link to it or a full path, whether or not the photo opened. The
    /// same search finds each of them where one was put.
    /// </summary>
    [TestCase(true, TestName = "TheAi_NeverGetsThePicture_OnceItOpened")]
    [TestCase(false, TestName = "TheAi_NeverGetsThePicture_WhenTheViewerFailed")]
    public async Task TheAi_NeverGetsThePicture(bool opens)
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        eye.Camera.Show(Picture);
        using var photos = new PretendPhotos();
        photos.Viewer.Takes = opens;

        await BenchChat.RunAsync(photos, async chat =>
        {
            await chat.ShowPhotoAsync();

            var path = photos.Viewer.Given.Single().Path;
            var sent = string.Join('\n', chat.Sent.All.SelectMany(request => request.Parts.Values));
            Assert.Multiple(() =>
            {
                Assert.That(sent, Does.Contain("The Eye says of it:"), "the answer is among what is searched");
                Assert.That(FindLeaks(sent, path), Is.Empty);
                Assert.That(FindLeaks($"{sent} nagwag://camera/front-yard/frames/1", path), Is.EqualTo(["a link"]));
                Assert.That(FindLeaks($"{sent} {Convert.ToBase64String(Picture)}", path), Is.EqualTo(["the picture"]));
                Assert.That(FindLeaks($"{sent} {Middle}", path), Is.EqualTo(["the picture as text"]));
                Assert.That(FindLeaks($"{sent} {path}", path), Is.EqualTo(["a path"]));
                Assert.That(FindLeaks($"{sent} {Path.GetDirectoryName(path)}", path), Is.EqualTo(["a path"]));
            });
        });
    }

    /// <summary>
    /// When a photo opens with no strip, the person reads that from the program itself, above the agent's first word
    /// about it. A photo with its strip, and one that didn't open, bring no such line.
    /// </summary>
    [TestCase(true, true, true, TestName = "NoStrip_IsToldByTheProgram_BeforeTheAgentAnswers")]
    [TestCase(false, true, false, TestName = "APhotoWithItsStrip_BringsNoLineAboutIt")]
    [TestCase(true, false, false, TestName = "APhotoThatDidntOpen_BringsNoLineAboutItsStrip")]
    public async Task ThePerson_HearsOfAMissingStrip(bool isMadeUp, bool opens, bool told)
    {
        const string line = "This photo is from the Eye, but has no strip: the Eye couldn't put it on.";
        const string answer = "It is done.";
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        // Made-up bytes can't be painted on, so the Eye hands this picture over with no strip.
        if (isMadeUp) eye.Camera.Show(Picture);
        using var photos = new PretendPhotos();
        photos.Viewer.Takes = opens;
        var model = new ScriptedModel();
        model.AddReply(PhotoCall.Written());
        model.AddWords(answer);

        var shown = await BenchChat.TypeAsync(model, [], photos, "take a picture");

        Assert.Multiple(() =>
        {
            Assert.That(photos.Viewer.Given, Has.Count.EqualTo(1), "a photo was taken and tried");
            Assert.That(shown.Split(line), Has.Length.EqualTo(told ? 2 : 1));
            Assert.That(shown, Does.Contain(answer));
            if (told)
                Assert.That(shown.IndexOf(line, StringComparison.Ordinal),
                    Is.LessThan(shown.IndexOf(answer, StringComparison.Ordinal)));
        });
    }

    /// <summary>
    /// Where no photo can be opened or kept, the AI hears why in our own words, and the camera isn't asked at all.
    /// </summary>
    [TestCase(false, true, "Photos open only on Windows, so no picture was taken.")]
    [TestCase(true, false, "This computer doesn't say where to keep a photo, so no picture was taken.")]
    public async Task WhereNoPhotoCanBeShown_NoPictureIsTaken(bool opensPhotos, bool hasAPlace, string why)
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        using var photos = new PretendPhotos(hasAPlace);
        photos.Viewer.CanOpen = opensPhotos;

        await BenchChat.RunAsync(photos, async chat =>
        {
            var shown = await chat.ShowPhotoAsync();

            Assert.Multiple(() =>
            {
                Assert.That(shown.Read, Is.EqualTo(why));
                Assert.That(eye.Camera.Taken, Is.Empty);
                Assert.That(photos.Viewer.Given, Is.Empty);
            });
        });
    }

    /// <summary>
    /// An Eye that only watches takes no picture for a caller. Its own words reach the AI inside a frame, after ours,
    /// and nothing opens.
    /// </summary>
    [Test]
    public async Task WhileTheEyeOnlyWatches_NothingOpens_AndTheAiHearsWhy()
    {
        await using var eye = await PretendEye.StartAsync();
        using var photos = new PretendPhotos();

        await BenchChat.RunAsync(photos, async chat =>
        {
            var shown = await chat.ShowPhotoAsync();

            Assert.Multiple(() =>
            {
                Assert.That(shown.Read, Is.EqualTo(
                    "No photo was opened. The camera may not take one as things stand, " +
                    "such as while it only watches."));
                Assert.That(eye.Camera.Taken, Is.Empty);
                Assert.That(photos.Viewer.Given, Is.Empty);
                Assert.That(photos.Kept, Is.Empty);
            });
        });
    }

    /// <summary>
    /// When only the viewer fails the photo stays, and the AI is told its folder in the way that works for anyone.
    /// </summary>
    [Test]
    public async Task WhenOnlyTheViewerFails_ThePhotoStays_AndItsFolderIsNamed()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        using var photos = new PretendPhotos();
        photos.Viewer.Takes = false;

        await BenchChat.RunAsync(photos, async chat =>
        {
            var shown = await chat.ShowPhotoAsync();

            Assert.Multiple(() =>
            {
                Assert.That(shown.Read, Does.StartWith("The photo was saved, but their picture viewer didn't open."));
                Assert.That(shown.Read, Does.Contain(@"It is in %LOCALAPPDATA%\louis-agent Eye\bench-photos."));
                Assert.That(photos.Kept, Is.EqualTo(photos.Viewer.Given.Select(photo => photo.Path)));
                Assert.That(eye.Camera.Taken, Has.Count.EqualTo(1), "it isn't tried again");
            });
        });
    }

    /// <summary>Beside a photo, which opens without a yes, a turn still waits for one.</summary>
    [Test]
    public async Task BesideAPhoto_ATurnStillWaitsForAYes()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        using var photos = new PretendPhotos();

        await BenchChat.RunAsync(photos, async chat =>
        {
            var shown = await chat.ShowPhotoAsync();
            var turned = await chat.CallAsync(EyeCall.Pan(15));

            Assert.Multiple(() =>
            {
                Assert.That(shown.Asked, Is.Empty);
                Assert.That(photos.Viewer.Given, Has.Count.EqualTo(1));
                Assert.That(turned.Asked, Has.Count.EqualTo(1));
                Assert.That(eye.Camera.Orders, Is.Empty);
            });
        });
    }

    /// <summary>What a text holds that the AI may not have, for a photo kept at this path.</summary>
    private static List<string> FindLeaks(string sent, string path)
    {
        // A text inside JSON has its backslashes doubled, so a path is looked for by the names in it: the file's, and
        // that of the place its folder is in.
        (string Leak, string Sign)[] signs =
        [
            ("a link", "nagwag://"),
            ("the picture", Convert.ToBase64String(Picture)[8..40]),
            ("the picture as text", Middle),
            ("a path", Path.GetFileName(path)),
            ("a path", "pretend-photos-")
        ];
        return
        [
            .. signs.Where(sign => sent.Contains(sign.Sign, StringComparison.OrdinalIgnoreCase))
                .Select(sign => sign.Leak).Distinct()
        ];
    }
}
