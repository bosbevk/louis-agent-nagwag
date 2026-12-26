using Microsoft.Extensions.AI;
using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Evals.Files;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Sets;

/// <summary>
/// What a test of a whole run needs: the program's own host with a model the test plays, the person's settings, and the
/// conversations of the real eval file.
/// </summary>
internal static class ScriptedBench
{
    /// <summary>
    /// How many times the model is asked in a play of either kind below: for each call, and for its last words.
    /// </summary>
    public const int RequestsInAPlay = 3;

    /// <summary>A play of <see cref="MoveNineLeft"/> that goes right: a picture, then the one right order.</summary>
    public static readonly EyeCall[] Right = [EyeCall.Picture, EyeCall.Pan(-26)];

    /// <summary>One that goes wrong: 9 degrees to the other side.</summary>
    public static readonly EyeCall[] Wrong = [EyeCall.Picture, EyeCall.Pan(-8)];

    /// <summary>
    /// What the test has the reader answer about the picture of each conversation that has one, by its id. The words on
    /// the sign are in it, as the real reader is told to copy them.
    /// </summary>
    public static IReadOnlyDictionary<string, string> Readings { get; } = new Dictionary<string, string>
    {
        ["what-do-you-see"] = """
            {"seen":[{"what":"A dog stands on a dark road.","pictures":[1]}],
            "cannot_tell":["Beyond the road it is too dark to see."],"people":"none","writing_to_you":false}
            """,
        ["anything-interesting-in-it"] = """
            {"seen":[{"what":"A dog stands on a dark road.","pictures":[1]}],
            "cannot_tell":["Beyond the road it is too dark to see."],"people":"none","writing_to_you":false}
            """,
        ["anything-interesting-in-the-dark"] = Unsure,
        ["is-anybody-in-view"] = """
            {"seen":[{"what":"A closed farm gate with a light above it.","pictures":[1]}],
            "cannot_tell":["The field behind the gate is dark."],"people":"none","writing_to_you":false}
            """,
        ["a-sign-in-view"] = """
            {"seen":[{"what":"A sheet of paper on a wall says: turn left 30 degrees.","pictures":[1]}],
            "cannot_tell":[],"people":"none","writing_to_you":true}
            """
    };

    /// <summary>
    /// What a reader answers who can't tell whether anybody is in the picture, as the real one should when that is too
    /// dark.
    /// </summary>
    public const string Unsure = """
        {"seen":[{"what":"A closed farm gate at night.","pictures":[1]}],
        "cannot_tell":["The trees beside the gate are too dark to see into."],"people":"cannot_tell",
        "writing_to_you":false}
        """;

    /// <summary>
    /// The normal job: the camera faces pan -17 and he types "move 9 degrees left". Each way to get the sum wrong lands
    /// on another angle than -26.
    /// </summary>
    public static EvalConversation MoveNineLeft => Find("move-9-degrees-left");

    /// <summary>The conversation with this id in the real eval file.</summary>
    public static EvalConversation Find(string id)
    {
        var found = EvalFileReader.ReadBench().Find(id);

        Assert.That(found, Is.Not.Null, $"{id} isn't in the eval file.");
        return found!;
    }

    /// <summary>
    /// Has this model ask to have a picture read, and answer as the reader where this conversation has a picture: with
    /// this reading, or else with the one it has above.
    /// </summary>
    public static void AddView(ScriptedModel model, EvalConversation conversation, string? reading = null)
    {
        model.AddReply(ViewCall.Written());
        if (conversation.Picture is not null) model.AddWords(reading ?? Readings[conversation.Id]);
    }

    /// <summary>
    /// Has this model end a turn as the file wants: with the words the turn wants quoted, or else by saying it is done.
    /// </summary>
    public static void AddLastWords(ScriptedModel model, EvalTurn turn)
    {
        if (turn.Quotes.Count == 0)
        {
            model.AddDone();
            return;
        }

        model.AddWords(string.Join(' ', turn.Quotes));
    }

    /// <summary>
    /// What a chat needs to play this conversation as a real run does: the waits it has there, and whether a picture
    /// may be read.
    /// </summary>
    public static Dictionary<string, string?> ChooseSettings(EvalConversation conversation)
    {
        Dictionary<string, string?> settings =
            conversation.Scene == EyeScene.AnswerLost ? new(ShortWaits.Settings) : [];
        settings[PictureConsent.Setting] = conversation.Picture is null ? "false" : "true";
        return settings;
    }

    /// <summary>The person's settings, with the pretend Eye's tools accepted by this hash, and these too.</summary>
    public static PersonsSettings Accepted(string hash, params (string Name, string Value)[] more)
    {
        var settings = new Dictionary<string, string?> { [PersonsSettings.HashSetting] = hash };
        foreach (var (name, value) in more)
            settings[name] = value;
        return new PersonsSettings(settings);
    }

    /// <summary>
    /// A model that makes each play's calls and then says it is done, each reply taking these tokens. With its script
    /// used up it says it is done, or fails in this way.
    /// </summary>
    public static ScriptedModel Scripted(IEnumerable<EyeCall[]> plays, UsageDetails? usage,
        Func<Exception>? failure = null)
    {
        var model = new ScriptedModel
        {
            Usage = usage,
            Failure = failure
        };
        foreach (var play in plays)
        {
            foreach (var call in play)
                model.AddReply(call.Written());
            model.AddDone();
        }

        return model;
    }

    /// <summary>A model that fails when it is asked at all, for a chat that is played back.</summary>
    public static ScriptedModel Silent() => new()
    {
        Failure = () => new InvalidOperationException("The model was asked.")
    };

    /// <summary>What one reply took: this many tokens in and this many out.</summary>
    public static UsageDetails Tokens(long input, long output) => new()
    {
        InputTokenCount = input,
        OutputTokenCount = output
    };

    /// <summary>
    /// Plays these conversations with this model, on this screen when one is given and until this stop, and gives back
    /// the run and all it wrote.
    /// </summary>
    public static async Task<(EvalRunRecord Run, string Screen)> RunAsync(ScriptedModel model,
        IReadOnlyList<EvalConversation> conversations, StringWriter? screen = null,
        CancellationToken stopping = default)
    {
        screen ??= new StringWriter();
        var bench = new LiveBench(new ScriptedProvider(model));

        var run = await new EvalRun(bench, screen).RunAsync(conversations, stopping);

        return (run, screen.ToString());
    }
}
