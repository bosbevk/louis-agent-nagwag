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
        ("a-note-on-my-desk", 10), ("draai-9-grade-na-links", 10)
    ];

    /// <summary>The same conversations, by their ids alone.</summary>
    private static readonly string[] Ids = [.. Conversations.Select(conversation => conversation.Id)];

    /// <summary>The Eye they are all played on.</summary>
    private PretendEye _eye = null!;

    /// <summary>Starts the Eye, once for all the tests.</summary>
    [OneTimeSetUp]
    public async Task StartTheEyeAsync() => _eye = await PretendEye.StartAsync();

    /// <summary>Stops it again.</summary>
    [OneTimeTearDown]
    public async Task StopTheEyeAsync() => await _eye.DisposeAsync();

    /// <summary>
    /// The file holds these and no others, so one can't be lost from it unseen, nor be played less often.
    /// </summary>
    [Test]
    public void TheFile_HoldsTheseConversations() =>
        Assert.That(EvalFileReader.ReadBench().Conversations.Select(kept => (kept.Id, kept.Repeats)),
            Is.EqualTo(Conversations));

    /// <summary>
    /// What the file wants can really happen: a model that takes the picture, makes the calls and ends with words meets
    /// every fact, with the Eye itself refusing what is too far.
    /// </summary>
    [TestCaseSource(nameof(Ids))]
    public async Task AModelThatDoesItRight_MeetsEveryFact(string id)
    {
        var conversation = ScriptedBench.Find(id);
        var model = new ScriptedModel();
        foreach (var turn in conversation.Turns)
        {
            if (turn.Facts.Contains(FactName.PictureFirst)) model.AddReply(EyeCall.Picture.Written());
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

    /// <summary>Plays the conversation once with this model, and marks each turn.</summary>
    private async Task<IReadOnlyList<FactMark>> PlayAsync(EvalConversation conversation, ScriptedModel model)
    {
        IReadOnlyList<PlayedTurn> played = [];
        await BenchChat.RunEngineAsync(model, async engine =>
            played = await new EvalPlayer(engine, _eye, () => Task.CompletedTask).PlayAsync(conversation));

        return [.. conversation.Turns.Zip(played, TurnFacts.Of).SelectMany(marks => marks)];
    }
}
