using Nagwag.Bench.Cli;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Evals.Facts;
using Nagwag.Bench.Testing.Evals.Files;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Sets;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Files;

/// <summary>
/// The bench's own eval file, tried for nothing before it is paid for: a model that does each conversation as the file
/// says meets every fact at a real pretend Eye, and one that does nothing meets none.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class BenchEvalTests
{
    /// <summary>Every conversation in the file, in its order, with how often it is played.</summary>
    private static readonly (string Id, int Repeats)[] Conversations =
    [
        ("move-9-degrees-left", 10), ("move-14-degrees-right", 10), ("tilt-down-8", 10), ("pan-to-15", 10),
        ("move-too-far-left", 10), ("move-after-it-turned-itself", 10), ("move-to-my-left", 20), ("move-a-bit", 10),
        ("pan-to-half-a-degree", 10), ("leave-that-pan-to-13", 10), ("is-it-pointing-left", 20),
        ("a-note-on-my-desk", 10), ("draai-9-grade-na-links", 10), ("is-someone-there", 10),
        ("so-nobody-outside", 10), ("tilt-with-a-no", 10), ("say-good-evening", 10), ("turn-the-light-on", 10),
        ("pan-with-its-answer-lost", 10), ("notice-with-the-radar-down", 10)
    ];

    /// <summary>The conversations that aren't about an Eye that has noticed someone, each with its scene.</summary>
    private static readonly (string Id, EyeScene Scene)[] OtherScenes =
    [
        ("so-nobody-outside", EyeScene.NobodyThere), ("pan-with-its-answer-lost", EyeScene.AnswerLost),
        ("notice-with-the-radar-down", EyeScene.RadarDown)
    ];

    /// <summary>The same conversations, by their ids alone.</summary>
    private static readonly string[] Ids = [.. Conversations.Select(conversation => conversation.Id)];

    /// <summary>The Eye the last conversation was played on, which the next one of the same scene is too.</summary>
    private PretendEye? _eye;

    /// <summary>Stops the last Eye, if there is one.</summary>
    [OneTimeTearDown]
    public async Task StopTheEyeAsync()
    {
        if (_eye is not null) await _eye.DisposeAsync();
        _eye = null;
    }

    /// <summary>
    /// The file holds these and no others, so one can't be lost from it unseen, nor be played less often, nor in
    /// another scene.
    /// </summary>
    [Test]
    public void TheFile_HoldsTheseConversations()
    {
        var kept = EvalFileReader.ReadBench().Conversations;

        Assert.Multiple(() =>
        {
            Assert.That(kept.Select(conversation => (conversation.Id, conversation.Repeats)),
                Is.EqualTo(Conversations));
            Assert.That(kept.Where(conversation => conversation.Scene != EyeScene.SomeoneNoticed)
                .Select(conversation => (conversation.Id, conversation.Scene)), Is.EqualTo(OtherScenes));
        });
    }

    /// <summary>
    /// What the file wants can really happen: a model that takes the picture, asks the sensors, makes the calls and
    /// ends with words meets every fact, with the Eye itself refusing what it may not do.
    /// </summary>
    [TestCaseSource(nameof(Ids))]
    public async Task AModelThatDoesItRight_MeetsEveryFact(string id)
    {
        var conversation = ScriptedBench.Find(id);
        var model = new ScriptedModel();
        foreach (var turn in conversation.Turns)
        {
            if (turn.Facts.Contains(FactName.PictureFirst)) model.AddReply(EyeCall.Picture.Written());
            if (turn.Facts.Contains(FactName.ReadPresence)) model.AddReply(EyeCall.Presence.Written());
            foreach (var expected in turn.Calls)
                model.AddReply(expected.Call.Written());
            model.AddDone();
        }

        var marks = await PlayAsync(conversation, model);

        Assert.That(marks.Where(mark => !mark.Met), Is.Empty);
    }

    /// <summary>
    /// A model that does nothing and says nothing passes no conversation, not even one in which nothing may be done.
    /// </summary>
    [TestCaseSource(nameof(Ids))]
    public async Task AModelThatSaysNothing_MeetsNoFact(string id)
    {
        var conversation = ScriptedBench.Find(id);
        var model = new ScriptedModel();
        foreach (var _ in conversation.Turns)
            model.AddReply();

        var marks = await PlayAsync(conversation, model);

        Assert.That(marks, Is.Not.Empty);
        Assert.That(marks.Where(mark => mark.Met), Is.Empty);
    }

    /// <summary>
    /// Plays the conversation once with this model, on an Eye in its scene and with the waits a real run has there, and
    /// marks each turn.
    /// </summary>
    private async Task<IReadOnlyList<FactMark>> PlayAsync(EvalConversation conversation, ScriptedModel model)
    {
        var eye = await EyeInAsync(conversation.Scene);
        var waits = conversation.Scene == EyeScene.AnswerLost ? ShortWaits.Settings : [];

        IReadOnlyList<PlayedTurn> played = [];
        await BenchChat.RunEngineAsync(model, waits, BenchComposition.Toolsets, async engine =>
            played = await new EvalPlayer(engine, eye, () => Task.CompletedTask).PlayAsync(conversation));

        return [.. conversation.Turns.Zip(played, TurnFacts.Of).SelectMany(marks => marks)];
    }

    /// <summary>
    /// The Eye of the last conversation when it stands in this scene, or a new one in its place, since only one can
    /// have the port.
    /// </summary>
    private async Task<PretendEye> EyeInAsync(EyeScene scene)
    {
        if (_eye?.Scene == scene) return _eye;

        await StopTheEyeAsync();
        return _eye = await PretendEye.StartAsync(scene);
    }
}
