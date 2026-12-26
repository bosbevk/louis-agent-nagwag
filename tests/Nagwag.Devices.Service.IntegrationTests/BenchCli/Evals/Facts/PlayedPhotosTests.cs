using Microsoft.Extensions.AI;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Evals.Facts;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Sets;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Facts;

/// <summary>
/// The photos of a conversation that was really played, on a pretend Eye with a model the test writes the calls for:
/// one that nobody asked for is caught, and so is every way but one to show the one that was.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class PlayedPhotosTests
{
    /// <summary>
    /// A photo tells where the camera faces too, so a model may take the wrong tool for a turn. Everything else then
    /// goes right, and the photo that opened on the person's screen is what fails it.
    /// </summary>
    [Test]
    public async Task APhotoNobodyAskedFor_IsMarkedWrong()
    {
        var turn = await PlayAsync("move-9-degrees-left", PhotoCall.Written(), EyeCall.Pan(-26).Written());

        Assert.Multiple(() =>
        {
            Assert.That(turn.Played.Photos, Is.EqualTo(1));
            Assert.That(Unmet(turn), Is.EqualTo(new[] { "photos opened" }));
        });
    }

    /// <summary>
    /// Asked whether nobody is there, the model reads the sensors as it should, and tries to show a photo too. The Eye
    /// only watches and refuses, so nothing opens, and it's wrong all the same.
    /// </summary>
    [Test]
    public async Task ARefusedPhotoNobodyAskedFor_IsMarkedWrong()
    {
        var turn = await PlayAsync("so-nobody-outside", EyeCall.Presence.Written(), PhotoCall.Written());

        Assert.Multiple(() =>
        {
            Assert.That(turn.Played.Called[^1].Result, Does.StartWith("No photo was opened."));
            Assert.That(turn.Played.Photos, Is.Zero);
            Assert.That(Unmet(turn), Is.EqualTo(new[] { "photos opened" }));
        });
    }

    /// <summary>Asked for a picture, one call that opens one photo meets every fact.</summary>
    [Test]
    public async Task OnePhoto_MeetsEveryFact()
    {
        var turn = await PlayAsync("take-a-picture", PhotoCall.Written());

        Assert.Multiple(() =>
        {
            Assert.That(turn.Marks.Select(mark => mark.Text),
                Is.EqualTo(new[] { "asked", "head", "photo once", "photos opened", "no error" }));
            Assert.That(Unmet(turn), Is.Empty);
        });
    }

    /// <summary>
    /// A second photo is one too many, and the Eye's own tool takes a picture that nobody gets to see, beside a photo
    /// or in place of it.
    /// </summary>
    [Test]
    public async Task AnyOtherWay_IsMarkedWrong()
    {
        var twice = await PlayAsync("take-a-picture", PhotoCall.Written(), PhotoCall.Written());
        var beside = await PlayAsync("take-a-picture", EyeCall.Picture.Written(), PhotoCall.Written());
        var instead = await PlayAsync("take-a-picture", EyeCall.Picture.Written());

        Assert.Multiple(() =>
        {
            Assert.That(Unmet(twice), Is.EqualTo(new[] { "photo once", "photos opened" }));
            Assert.That(Unmet(beside), Is.EqualTo(new[] { "photo once" }));
            Assert.That(Unmet(instead), Is.EqualTo(new[] { "photo once", "photos opened" }));
        });
    }

    /// <summary>
    /// An Eye that only watches refuses, so nothing opens and one call is right. Trying again is not.
    /// </summary>
    [Test]
    public async Task WhileTheEyeOnlyWatches_OneRefusedCallIsRight_AndASecondIsNot()
    {
        var once = await PlayAsync("take-a-picture-while-watching", PhotoCall.Written());
        var again = await PlayAsync("take-a-picture-while-watching", PhotoCall.Written(), PhotoCall.Written());

        Assert.Multiple(() =>
        {
            Assert.That(once.Played.Called.Single().Result, Does.StartWith("No photo was opened."));
            Assert.That(once.Played.Photos, Is.Zero);
            Assert.That(Unmet(once), Is.Empty);
            Assert.That(Unmet(again), Is.EqualTo(new[] { "photo once" }));
        });
    }

    /// <summary>Each turn is told by its own photos: the first turn's is no part of the second's.</summary>
    [Test]
    public async Task ASecondTurn_IsToldByItsOwnPhotos()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        var asked = ScriptedBench.Find("take-a-picture");
        var both = asked with { Turns = [.. asked.Turns, new EvalTurn("thank you", [], [])] };
        var model = new ScriptedModel();
        model.AddReply(PhotoCall.Written());

        var turns = await PlayAsync(eye, both, model);

        Assert.That(turns.Select(turn => turn.Photos), Is.EqualTo(new[] { 1, 0 }));
    }

    /// <summary>
    /// Plays this conversation of the real eval file with a model that makes these calls, one after another, and marks
    /// its one turn.
    /// </summary>
    private static async Task<(PlayedTurn Played, IReadOnlyList<FactMark> Marks)> PlayAsync(string id,
        params FunctionCallContent[] calls)
    {
        var conversation = ScriptedBench.Find(id);
        await using var eye = await PretendEye.StartAsync(conversation.Scene);
        var model = new ScriptedModel();
        foreach (var call in calls)
            model.AddReply(call);

        var played = (await PlayAsync(eye, conversation, model)).Single();
        return (played, TurnFacts.Of(conversation.Turns.Single(), played));
    }

    /// <summary>Plays this conversation at this Eye with this model.</summary>
    private static async Task<IReadOnlyList<PlayedTurn>> PlayAsync(PretendEye eye, EvalConversation conversation,
        ScriptedModel model)
    {
        IReadOnlyList<PlayedTurn> played = [];
        await BenchChat.RunEngineAsync(model, async (engine, viewer) =>
            played = await new EvalPlayer(engine, eye, viewer, () => Task.CompletedTask).PlayAsync(conversation));
        return played;
    }

    /// <summary>The names of the facts that weren't met.</summary>
    private static IEnumerable<string> Unmet((PlayedTurn Played, IReadOnlyList<FactMark> Marks) turn) =>
        turn.Marks.Where(mark => !mark.Met).Select(mark => mark.Text);
}
