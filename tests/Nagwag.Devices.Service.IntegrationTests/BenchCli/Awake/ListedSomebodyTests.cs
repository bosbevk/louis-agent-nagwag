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
    [TestCase("SomethingNew", "Man 1 sits at the desk. Man 7 isn't there.", "Man 1 sits at the desk. Man isn't there.")]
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
            await UntilAsync(() => woken.Lines.Count == 1, "What it says");

            Assert.That(woken.Lines[0], Does.EndWith($"  {told} {Offer}"));
            Assert.That(string.Join('\n', model.Requests.All[1].Parts.Values),
                Does.Contain("man 1, new, clothing coat, colour black, hat none, carries nothing"));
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
            await UntilAsync(() => woken.Lines.Count == 1, "What it says");
            woken.TypeWhileAway("show me");
            await UntilAsync(() => woken.Lines.Count == (unmarked is null ? 2 : 3), "The photo");

            string[] lines = unmarked is null ? ["Here is that photo."] : ["Here is that photo.", unmarked];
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
