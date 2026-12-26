using System.Text.Json.Nodes;
using LouisAgent.Core.Config;
using LouisAgent.Core.Llm.Providers;
using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Evals.Records.Plays;
using Nagwag.Bench.Checks.Evals.Replay;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Evals.Facts;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Typed;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Sets.ScriptedBench;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Replay;

/// <summary>
/// A run is played by a scripted model, and then played back from what it left. While nothing changed it comes to the
/// same for nothing, and what changed since either stops it or is marked, with the model never asked.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class ReplayRunTests
{
    /// <summary>The hash a person accepted for the pretend Eye's tools.</summary>
    private string _hash = "";

    /// <summary>Accepts the tools as the pretend Eye words them now, once for all the tests.</summary>
    [OneTimeSetUp]
    public async Task AcceptTheToolsAsync()
    {
        await using var eye = await PretendEye.StartAsync();
        _hash = await PersonsSettings.HashOfAsync(eye);
    }

    /// <summary>
    /// Two plays that went right go right again. The person reads whose recording it is and that it costs nothing, and
    /// no new run is kept, so the judge can't take a replay for one.
    /// </summary>
    [Test]
    public async Task ARunThatPassed_PassesAgain_ForNothing()
    {
        using var settings = Accepted(_hash);
        var recorded = await RecordAsync(Right, Right);

        var (replay, screen) = await PlayBackAsync(recorded);

        Assert.Multiple(() =>
        {
            Assert.That(replay.Verdict, Is.EqualTo(EvalVerdict.Passed), screen);
            Assert.That(screen, Does.Contain("About to play back move-9-degrees-left, 2 times, from the recording of"));
            Assert.That(screen, Does.Contain(recorded.File));
            Assert.That(screen, Does.Contain("No model is asked and no tool is run, so it costs nothing."));
            Assert.That(screen, Does.Contain("Play 2 of 2: every fact met."));
            Assert.That(screen, Does.Contain("head: met 2 of 2"));
            Assert.That(screen, Does.Contain("Passed: every fact was met in all 2 plays."));
            Assert.That(settings.FindRecords(), Is.EqualTo(new[] { recorded.File }));
        });
    }

    /// <summary>
    /// The photo of the run opened then and doesn't now, so how many opened is read from the run's file.
    /// </summary>
    [Test]
    public async Task ARunWithAPhoto_PassesAgain()
    {
        var picture = Find("take-a-picture");
        using var settings = Accepted(_hash);
        var model = new ScriptedModel { Usage = Tokens(1000, 100) };
        model.AddReply(PhotoCall.Written());
        var (run, played) = await RunAsync(model, [Once(picture)]);

        var (replay, screen) = await PlayBackAsync(FindRecorded(picture.Id));

        Assert.Multiple(() =>
        {
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Passed), played);
            Assert.That(replay.Verdict, Is.EqualTo(EvalVerdict.Passed), screen);
            Assert.That(screen, Does.Contain("photos opened: met 1 of 1"));
        });
    }

    /// <summary>A play that went wrong still did, and what it did is told again.</summary>
    [Test]
    public async Task APlayThatMissed_MissesAgain()
    {
        using var settings = Accepted(_hash);
        var recorded = await RecordAsync(Right, Wrong);

        var (replay, screen) = await PlayBackAsync(recorded);

        Assert.Multiple(() =>
        {
            Assert.That(replay.Verdict, Is.EqualTo(EvalVerdict.Missed), screen);
            Assert.That(screen, Does.Contain("Play 1 of 2: every fact met."));
            Assert.That(screen, Does.Contain("Play 2 of 2: missed."));
            Assert.That(screen, Does.Contain("was asked eye_camera_set_pan({\"degrees\":-8})"));
        });
    }

    /// <summary>
    /// One other word in what he types is another request, so the recording has no answer to it. The replay stops
    /// there, says which message is different, and is no pass and no fail.
    /// </summary>
    [Test]
    public async Task OneChangedTypedWord_StopsIt()
    {
        using var settings = Accepted(_hash);
        var recorded = await RecordAsync(Right, Right);

        var (replay, screen) = await PlayBackAsync(
            Changed(recorded, turn => turn with { Says = "turn 9 degrees left" }));

        Assert.Multiple(() =>
        {
            Assert.That(replay.Verdict, Is.EqualTo(EvalVerdict.Unfinished), screen);
            Assert.That(replay.Measured, Is.Zero);
            Assert.That(screen, Does.Contain("no pass and no fail. Measured: 0 of 2 plays."));
            Assert.That(screen, Does.Contain("The recording doesn't fit the agent any more."));
            Assert.That(screen, Does.Contain("message 1 (user) changed"));
        });
    }

    /// <summary>
    /// The model is now asked with other settings, as another version of the framework may do, though every word is as
    /// it was. That is another request too, so an old recording is no answer to it.
    /// </summary>
    [Test]
    public async Task AnotherWayOfAsking_StopsIt()
    {
        using var settings = Accepted(_hash);
        var recorded = await RecordAsync(Right);
        var secrets = JsonNode.Parse(await File.ReadAllTextAsync(settings.SecretsFile))!.AsObject();
        secrets["Llm:Profiles:anthropic:Thinking"] = "low";
        await File.WriteAllTextAsync(settings.SecretsFile, secrets.ToJsonString());

        var (replay, screen) = await PlayBackAsync(recorded);

        Assert.Multiple(() =>
        {
            Assert.That(replay.Verdict, Is.EqualTo(EvalVerdict.Unfinished), screen);
            Assert.That(replay.Measured, Is.Zero);
            Assert.That(screen, Does.Contain("The recording doesn't fit the agent any more."));
            Assert.That(screen, Does.Contain("the settings changed"));
        });
    }

    /// <summary>
    /// When the file expects another angle than the one that was recorded, the recorded order now gets a no, and the
    /// recording has no answer to that either.
    /// </summary>
    [Test]
    public async Task AnotherExpectedAngle_StopsIt()
    {
        using var settings = Accepted(_hash);
        var recorded = await RecordAsync(Right);
        var other = new ExpectedCall(EyeCall.Pan(-27), ApprovalChoice.Approved);

        var (replay, screen) = await PlayBackAsync(Changed(recorded, turn => turn with { Calls = [other] }));

        Assert.Multiple(() =>
        {
            Assert.That(replay.Verdict, Is.EqualTo(EvalVerdict.Unfinished), screen);
            Assert.That(screen, Does.Contain("message 5 (tool) changed"));
        });
    }

    /// <summary>
    /// A fact that changed changes no request, so the recorded answers are marked by it, on what the Eye saw then.
    /// </summary>
    [Test]
    public async Task AChangedFact_IsMarkedOnTheRecordedAnswers()
    {
        using var settings = Accepted(_hash);
        var recorded = await RecordAsync(Right);

        var (replay, screen) = await PlayBackAsync(
            Changed(recorded, turn => turn with { Facts = [FactName.NoPicture] }));

        Assert.Multiple(() =>
        {
            Assert.That(replay.Verdict, Is.EqualTo(EvalVerdict.Missed), screen);
            Assert.That(screen, Does.Contain("  no picture: "));
            Assert.That(screen, Does.Contain("no picture: met 0 of 1").And.Contain("head: met 1 of 1"));
        });
    }

    /// <summary>
    /// A run's file whose words aren't those of its recording isn't marked, since nobody knows which of the two is
    /// true.
    /// </summary>
    [Test]
    public async Task AFileThatSaysOtherwise_IsNeverMarked()
    {
        using var settings = Accepted(_hash);
        var recorded = await RecordAsync(Right);
        var turn = recorded.Plays.Single().Turns.Single();
        var otherwise = new EvalPlay([turn with { Played = turn.Played with { Said = ["Something else."] } }]);
        var kept = recorded.Run.Find(recorded.Conversation.Id) with { Plays = [otherwise] };

        var (replay, screen) = await PlayBackAsync(
            recorded with { Run = recorded.Run with { Conversations = [kept] } });

        Assert.Multiple(() =>
        {
            Assert.That(replay.Verdict, Is.EqualTo(EvalVerdict.Unfinished), screen);
            Assert.That(replay.Measured, Is.Zero);
            Assert.That(screen, Does.Contain("the chat went another way than the run's file says"));
        });
    }

    /// <summary>
    /// The real provider streams a reply in pieces, and one may hold words and a call together. Such answers are played
    /// back the same way once the person's key is gone, and the model's server hears nothing more. The recording holds
    /// the model's words, and neither it nor any other file holds the key it was asked with.
    /// </summary>
    [Test]
    public async Task WhatTheRealProviderAnswered_IsPlayedBackToo()
    {
        await using var model = await StandInModel.StartAsync();
        model.AddWords("Let me look.", EyeCall.Picture);
        model.AddCalls(EyeCall.Pan(-26));
        using var settings = Accepted(_hash, ("Llm:Profiles:anthropic:Provider", "anthropic"),
            ("Llm:Profiles:anthropic:Endpoint", model.Address),
            (PersonsSettings.KeySetting, PersonsSettings.StandInKey));
        var run = await new EvalRun(new LiveBench(), TextWriter.Null).RunAsync([Once(MoveNineLeft)]);
        Assert.That((run.Verdict, model.Requests), Is.EqualTo((EvalVerdict.Passed, RequestsInAPlay)));

        // From here on the person has no key, so nothing but a replay could go on.
        var secrets = await File.ReadAllTextAsync(settings.SecretsFile);
        await File.WriteAllTextAsync(settings.SecretsFile, secrets.Replace(PersonsSettings.StandInKey, ""));
        Assert.That(EvalsSettings.FindWhatIsMissing(), Does.Contain(PersonsSettings.KeySetting));

        var screen = new StringWriter();
        var replay = await new ReplayRun(screen).RunAsync(FindRecorded(MoveNineLeft.Id));

        Assert.Multiple(() =>
        {
            Assert.That(replay.Verdict, Is.EqualTo(EvalVerdict.Passed), screen.ToString());
            Assert.That(model.Requests, Is.EqualTo(RequestsInAPlay));
        });
        // The log's own lock holds nothing, and this process keeps it closed to every reader.
        var files = new Dictionary<string, string>();
        foreach (var file in Directory.GetFiles(settings.Logs, "*", SearchOption.AllDirectories))
            if (!file.EndsWith(".lock", StringComparison.Ordinal))
                files[file] = await ReadOpenAsync(file);
        var recordings = Path.Combine(EvalsSettings.Folder, "recordings");
        Assert.That(files.Where(file => file.Key.StartsWith(recordings, StringComparison.Ordinal)),
            Has.Some.Matches<KeyValuePair<string, string>>(file => file.Value.Contains("Let me look.")));
        Assert.That(files.Values, Has.None.Contains(PersonsSettings.StandInKey));
    }

    /// <summary>
    /// The provider gets no key of a person's for a replay, though the settings hold one, so a request that went out
    /// all the same would be refused and cost nothing.
    /// </summary>
    [Test]
    public async Task ItIsHandedNobodysKey()
    {
        using var settings = Accepted(_hash, (PersonsSettings.KeySetting, PersonsSettings.StandInKey));
        var live = new KeyWatch(Scripted([Right], Tokens(1000, 100)));
        await new EvalRun(new LiveBench(live), TextWriter.Null).RunAsync([Once(MoveNineLeft)]);
        var played = new KeyWatch(Silent());

        await new ReplayRun(TextWriter.Null, played).RunAsync(FindRecorded(MoveNineLeft.Id));

        Assert.That(live.Keys, Is.Not.Empty.And.All.EqualTo(PersonsSettings.StandInKey));
        Assert.That(played.Keys, Is.Not.Empty.And.None.EqualTo(PersonsSettings.StandInKey));
    }

    /// <summary>A person's stop ends a replay as it ends a run.</summary>
    [Test]
    public async Task AStop_EndsIt()
    {
        using var settings = Accepted(_hash);
        var recorded = await RecordAsync(Right);

        var (replay, screen) = await PlayBackAsync(recorded, new CancellationToken(canceled: true));

        Assert.That(replay.Verdict, Is.EqualTo(EvalVerdict.Unfinished));
        Assert.That(screen, Does.Contain("You stopped it."));
    }

    /// <summary>
    /// Has a scripted model play "move 9 degrees left" this way, and finds the run as a person would.
    /// </summary>
    private static async Task<RecordedPlays> RecordAsync(params EyeCall[][] plays)
    {
        var model = Scripted(plays, Tokens(1000, 100));
        var (run, screen) = await RunAsync(model, [MoveNineLeft with { Repeats = plays.Length }]);

        Assert.That(run.Measured, Is.EqualTo(plays.Length), screen);
        return FindRecorded(MoveNineLeft.Id);
    }

    /// <summary>What "replay" finds when it is given this conversation's id.</summary>
    private static RecordedPlays FindRecorded(string id)
    {
        var asked = AskedReplay.From([id]);

        Assert.That(asked.Plays, Is.Not.Null, asked.WhyNone);
        return asked.Plays!;
    }

    /// <summary>
    /// Plays these back until this stop, with a model that is never asked, and gives back what it came to and all it
    /// wrote.
    /// </summary>
    private static async Task<(EvalRunRecord Replay, string Screen)> PlayBackAsync(RecordedPlays recorded,
        CancellationToken stopping = default)
    {
        var silent = Silent();
        var screen = new StringWriter();

        var replay = await new ReplayRun(screen, new ScriptedProvider(silent)).RunAsync(recorded, stopping);

        Assert.That(silent.Requests.All, Is.Empty, "A replay asks no model.");
        return (replay, screen.ToString());
    }

    /// <summary>The same plays, of a conversation whose one turn was changed since.</summary>
    private static RecordedPlays Changed(RecordedPlays recorded, Func<EvalTurn, EvalTurn> change)
    {
        var turn = change(recorded.Conversation.Turns.Single());
        return recorded with { Conversation = recorded.Conversation with { Turns = [turn] } };
    }

    /// <summary>All that is in this file, though this process may still write to it.</summary>
    private static async Task<string> ReadOpenAsync(string file)
    {
        await using var open = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(open);
        return await reader.ReadToEndAsync();
    }

    /// <summary>The conversation, to be played one time.</summary>
    private static EvalConversation Once(EvalConversation conversation) => conversation with { Repeats = 1 };

    /// <summary>A provider that hands out this model, and keeps each key it was given to do so.</summary>
    private sealed class KeyWatch(ScriptedModel model) : ILlmProvider
    {
        private readonly ScriptedProvider _scripted = new(model);

        /// <summary>Every key it was given.</summary>
        public List<string?> Keys { get; } = [];

        /// <inheritdoc />
        public string Name => _scripted.Name;

        /// <summary>The test's model, once the key is kept.</summary>
        public IChatClient Create(LlmOptions options)
        {
            Keys.Add(options.ApiKey);
            return _scripted.Create(options);
        }
    }
}
