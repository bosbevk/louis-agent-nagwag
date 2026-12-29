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
    [TestCase("NothingNew", "", "I see man 1.")]
    public async Task SomebodyListed_IsToldOfByTheirName(string finding, string said, string told)
    {
        const string reading =
            """
            {"seen":[{"what":"A man sits at a desk.","pictures":[1]}],"cannot_tell":[],"people":"one",
            "writing_to_you":false,"persons":[{"word":"man","looks":{"clothing":"coat","colour":"black","hat":"none",
            "shoes":"cannot_tell","carries":"nothing"}}]}
            """;
        await using var eye = await StartInAnAlertAsync();
        using var photos = new PretendPhotos();
        var model = new ScriptedModel { Usage = Small };
        model.AddReply(Call("LookNow"));
        model.AddWords(reading);
        model.AddReply(End(finding, said));

        await BenchChat.RunAsync(model, Switches(), photos, async chat =>
        {
            await using var woken = await WokenChat.StartAsync(chat, eye);
            await MoveAsync(eye);
            await UntilAsync(() => woken.Lines.Count == 1, "What it says");

            Assert.That(woken.Lines[0], Does.EndWith($"  {told} {Offer}"));
            Assert.That(string.Join('\n', model.Requests.All[2].Parts.Values),
                Does.Contain("man 1, new, clothing coat, colour black, hat none, carries nothing"));
        });
    }

    /// <summary>
    /// The photo opens with a mark round the person the model pointed at. When it gave no place, the photo opens as it
    /// was taken, and the person reads that nobody could be pointed at. They also read it when more people were counted
    /// than have a box.
    /// </summary>
    [TestCase("\"left\":100,\"top\":100,\"right\":300,\"bottom\":600", "one", true, null)]
    [TestCase("\"left\":100,\"top\":100,\"right\":300,\"bottom\":600", "more_than_one", true,
        "I couldn't point at everything on the photo.")]
    [TestCase("\"left\":null,\"top\":null,\"right\":null,\"bottom\":null", "one", false,
        "I couldn't point at them on the photo.")]
    public async Task TheirPhoto_OpensWithItsMarks(string place, string people, bool isMarked, string? unmarked)
    {
        var reading =
            $$"""
              {"seen":[{"what":"A man.","pictures":[1]}],"cannot_tell":[],"people":"{{people}}","writing_to_you":false,
              "persons":[{"word":"man","looks":{"clothing":"coat","colour":"black","hat":"none","shoes":"cannot_tell",
              "carries":"nothing"},{{place}}}],"marks":[]}
              """;
        var night = await File.ReadAllBytesAsync(
            RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));
        await using var eye = await StartInAnAlertAsync(picture: night);
        using var photos = new PretendPhotos();
        var model = new ScriptedModel { Usage = Small };
        model.AddReply(Call("LookNow"));
        model.AddWords(reading);
        model.AddReply(End("SomethingNew", "Man 1 is at the gate."));

        await BenchChat.RunAsync(model, Switches(), photos, async chat =>
        {
            await using var woken = await WokenChat.StartAsync(chat, eye);
            await MoveAsync(eye);
            await UntilAsync(() => woken.Lines.Count == 1, "What it says");
            woken.TypeWhileAway("show me");
            await UntilAsync(() => woken.Lines.Count == 2, "The photo");

            var here = $"Here it is, from {woken.Lines[0][..5]}.";
            string[] lines = [unmarked is null ? here : $"{here} {unmarked}"];
            Assert.Multiple(() =>
            {
                Assert.That(woken.Lines.Skip(1), Is.EqualTo(lines));
                Assert.That(photos.Viewer.Given.Single().Path.EndsWith("-marked.jpg", StringComparison.Ordinal),
                    Is.EqualTo(isMarked));
                Assert.That((eye.Camera.PicturesAsked, model.Requests.All.Count), Is.EqualTo((1, 3)));
            });
        });
    }
}
