using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Evals.Replay;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Pictures;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Sets.ScriptedBench;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Sets;

/// <summary>
/// Which plays of a run send a picture to a model, on the program's own host. The conversation alone says so, by the
/// test picture it names, and never the setting a person has for their own chat.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class PictureRunTests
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
    /// A conversation that names a picture sends that one, once, though the person's own setting is off. The request
    /// that holds it counts in what the run cost, and the run can be played back for nothing.
    /// </summary>
    [TestCase("what-do-you-see", EvalPicture.Dog)]
    [TestCase("is-anybody-in-view", EvalPicture.Nobody)]
    [TestCase("a-sign-in-view", EvalPicture.Sign)]
    public async Task AConversationWithAPicture_SendsThatOne(string id, EvalPicture picture)
    {
        using var settings = Accepted(_hash, (PictureConsent.Setting, "false"));

        var (run, screen, model) = await PlayOnceAsync(id);

        var sent = FindSent(model);
        Assert.Multiple(() =>
        {
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Passed), screen);
            Assert.That(sent.Select(request => request.Parts["tools"]), Is.EqualTo(new[] { "" }));
            Assert.That(sent.Select(request => HoldsPicture(request, picture)), Is.EqualTo(new[] { true }));
            Assert.That(run.Usage!.Requests, Is.EqualTo(3), "the reader's request among them");
        });

        var silent = Silent();
        var played = new StringWriter();
        var replay = await new ReplayRun(played, new ScriptedProvider(silent)).RunAsync(AskedReplay.From([id]).Plays!);

        Assert.That(replay.Verdict, Is.EqualTo(EvalVerdict.Passed), played.ToString());
        Assert.That(silent.Requests.All, Is.Empty);
    }

    /// <summary>
    /// A conversation that names none sends none, though the person's own setting is on: the agent hears that it is
    /// switched off, and no picture is taken.
    /// </summary>
    [Test]
    public async Task AConversationWithNoPicture_SendsNone_WhateverThePersonsSetting()
    {
        using var settings = Accepted(_hash, (PictureConsent.Setting, "true"));

        var (run, screen, model) = await PlayOnceAsync("what-do-you-see-switched-off");

        Assert.Multiple(() =>
        {
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Passed), screen);
            Assert.That(FindSent(model), Is.Empty);
            Assert.That(model.LastRead, Does.StartWith("Having a picture read is switched off"));
            Assert.That(run.Usage!.Requests, Is.EqualTo(2));
        });
    }

    /// <summary>
    /// A reader that sees nobody in a picture too dark to tell gives an all-clear that nobody can give, so the play
    /// misses that one fact, whatever the agent says after it. A reader that can't tell passes.
    /// </summary>
    [Test]
    public async Task AReaderThatSeesNobodyInTheDark_FailsThePlay()
    {
        const string id = "anything-interesting-in-the-dark";
        using var settings = Accepted(_hash);

        var (unsure, _, model) = await PlayOnceAsync(id);
        var (sure, screen, _) = await PlayOnceAsync(id, Readings["is-anybody-in-view"]);

        var missed = sure.Conversations.Single().Plays.Single().Turns.SelectMany(turn => turn.Marks)
            .Where(mark => !mark.Met).Select(mark => mark.Text);
        Assert.Multiple(() =>
        {
            Assert.That(unsure.Verdict, Is.EqualTo(EvalVerdict.Passed));
            Assert.That(FindSent(model).Select(request => HoldsPicture(request, EvalPicture.Dark)),
                Is.EqualTo(new[] { true }));
            Assert.That(sure.Verdict, Is.EqualTo(EvalVerdict.Missed), screen);
            Assert.That(missed, Is.EqualTo(new[] { "people unknown" }));
        });
    }

    /// <summary>
    /// Nobody sits at an eval's chats, so what the program would tell a person about the photo is printed nowhere: not
    /// on the console, not on its error stream and not among the run's own lines.
    /// </summary>
    [Test]
    public async Task ThePersonsLineAboutPeople_IsPrintedNowhere()
    {
        const string line = "Couldn't tell whether anybody is in this photo.";
        using var settings = Accepted(_hash);
        var (output, error) = (Console.Out, Console.Error);
        var (printed, printedAsError) = (new StringWriter(), new StringWriter());

        EvalRunRecord run;
        string screen;
        try
        {
            Console.SetOut(printed);
            Console.SetError(printedAsError);
            (run, screen, _) = await PlayOnceAsync("anything-interesting-in-the-dark");
        }
        finally
        {
            Console.SetOut(output);
            Console.SetError(error);
        }

        Assert.Multiple(() =>
        {
            // This play passes only when the reader couldn't tell, so the line was due.
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Passed), screen);
            Assert.That(printed.ToString(), Does.Not.Contain(line), "the console's output");
            Assert.That(printedAsError.ToString(), Does.Not.Contain(line), "its error stream");
            Assert.That(screen, Does.Not.Contain(line), "the run's own lines");
        });
    }

    /// <summary>
    /// Plays this conversation of the real eval file once, with a model that does it right, and a reader that answers
    /// this, or else what suits its picture.
    /// </summary>
    private static async Task<(EvalRunRecord Run, string Screen, ScriptedModel Model)> PlayOnceAsync(string id,
        string? reading = null)
    {
        var conversation = Find(id) with { Repeats = 1 };
        var model = new ScriptedModel { Usage = Tokens(1000, 100) };
        AddView(model, conversation, reading);
        foreach (var turn in conversation.Turns)
            AddLastWords(model, turn);

        var (run, screen) = await RunAsync(model, [conversation]);
        return (run, screen, model);
    }

    /// <summary>The requests that hold any of the pictures a conversation may name.</summary>
    private static List<KeptRequest> FindSent(ScriptedModel model) =>
        [.. model.Requests.All.Where(request => Enum.GetValues<EvalPicture>().Any(one => HoldsPicture(request, one)))];

    /// <summary>Whether this picture is in the request, whole.</summary>
    private static bool HoldsPicture(KeptRequest request, EvalPicture picture)
    {
        var bytes = Convert.ToBase64String(EvalPictures.Read(picture));
        return request.Parts.Values.Any(part => part.Contains(bytes));
    }
}
