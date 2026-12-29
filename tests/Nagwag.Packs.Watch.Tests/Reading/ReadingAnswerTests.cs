using System.Text.Json;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;

namespace Nagwag.Packs.Watch.Tests.Reading;

/// <summary>
/// What a model's answer about two pictures is read as. What is wrong in it costs itself alone, and only an answer with
/// nothing that can be used is no reading at all.
/// </summary>
public sealed class ReadingAnswerTests
{
    /// <summary>A line of the seen list that is right.</summary>
    private const string Seen = """{"what":"Somebody stands at a gate.","pictures":[1]}""";

    /// <summary>A text that is right.</summary>
    private const string Text = "\"What is behind the gate.\"";

    /// <summary>The form that every wrong answer below differs from in one way.</summary>
    private static readonly string Good = Form();

    /// <summary>
    /// Answers that are right but for the one thing each is named for, with the lines that are left of each list, how
    /// many people, and what the log is told. A part that was lost adds one line to what can't be told.
    /// </summary>
    private static readonly TestCaseData[] WrongInOneWay =
    [
        Answer("NoWordOnWriting", Good.Replace(""","writing_to_you":false""", ""), 1, 2, FormFault.PartMissing),
        Answer("AFieldTooMany", Good.Replace("""{"seen":""", """{"note":"hi","seen":"""), 1, 1),
        Answer("PeopleTwice", Good.Replace("""{"seen":""", """{"people":"none","seen":"""), 1, 2,
            FormFault.PartMissing, PeopleSeen.CannotTell),
        Answer("APeopleWordInCapitals", Form(people: "\"One\""), 1, 1),
        Answer("TwoPeopleWords", Form(people: "\"one, more_than_one\""), 1, 2, FormFault.WordNotOnTheList,
            PeopleSeen.CannotTell),
        Answer("ANumberForPeople", Form(people: "1"), 1, 2, FormFault.PartMissing, PeopleSeen.CannotTell),
        Answer("NoListOfSeen", Good.Replace($"[{Seen}]", "7"), 0, 2, FormFault.PartMissing),
        Answer("ANullInSeen", Form(seen: $"null,{Seen}"), 1, 2, FormFault.BrokenEntry),
        Answer("ANullInCannotTell", Form(cannotTell: $"{Text},null"), 1, 2, FormFault.BrokenEntry),
        Answer("ANullForWhat", Form(seen: Line("null", "[1]")), 0, 2, FormFault.BrokenEntry),
        Answer("ABlankCannotTell", Form(cannotTell: "\" \""), 1, 1, FormFault.BrokenEntry),
        Answer("AWhatNobodyCanRead", Form(seen: Line("""
            "\u202E\u0007"
            """, "[1]")), 0, 2, FormFault.BrokenEntry),
        Answer("HalfALetter", Form(seen: $$"""{{Line("\"\\ud800\"", "[1]")}},{{Seen}}"""), 1, 2,
            FormFault.BrokenEntry),
        Answer("NoPicture", Form(seen: Line(Text, "[]")), 0, 2, FormFault.BrokenEntry),
        Answer("PictureZero", Form(seen: Line(Text, "[1,0]")), 0, 2, FormFault.BrokenEntry),
        Answer("APictureThatWasNotSent", Form(seen: $"{Line(Text, "[1,3]")},{Seen}"), 1, 2, FormFault.BrokenEntry),
        Answer("ANineteenthThingSeen", Form(seen: Times(Seen, 19)), 18, 2, FormFault.TooMany),
        Answer("ANineteenthThingItCannotTell", Form(cannotTell: Times(Text, 19)), 1, 19, FormFault.TooMany),
        Answer("AWhatOfOneLetterTooMany", Form(seen: Line(Letters(301), "[1]")), 1, 2, FormFault.LineTooLong),
        Answer("TheCountAlone", Form(seen: "", cannotTell: ""), 0, 0)
    ];

    /// <summary>
    /// One thing that is wrong costs itself alone: the count and the other lines are read, and the reading says that a
    /// part of it is lost.
    /// </summary>
    [TestCaseSource(nameof(WrongInOneWay))]
    public async Task WhatIsWrong_CostsItselfAlone(string answer, int seen, int cannotTell, PeopleSeen people,
        FormFault? fault)
    {
        var tried = await ReadingTry.ReadPicturesAsync(PretendModel.Saying(answer), pictures: 2);

        Assert.That((tried.Failure?.Fault, tried.Reading?.Seen.Count, tried.Reading?.CannotTell.Count,
            tried.Reading?.People), Is.EqualTo(((FormFault?)null, (int?)seen, (int?)cannotTell, (PeopleSeen?)people)));
        Assert.That(tried.Reading!.Faults, Is.EqualTo(fault is { } one ? new[] { one } : []));
        Assert.That(tried.Reading.CannotTell.Contains("A part of this reading was lost, so there may be more."),
            Is.EqualTo(fault is not null));
    }

    /// <summary>
    /// What is no form isn't read, and neither is one with nothing in it that can be used. That nobody is there is
    /// never believed from an empty one.
    /// </summary>
    [TestCase("", FormFault.NoForm)]
    [TestCase("I see somebody at a gate.", FormFault.NoForm)]
    [TestCase("null", FormFault.NoForm)]
    [TestCase("""{"seen":[],"cannot_tell":[],"people":"one","writing_to_you":false} That is all.""", FormFault.NoForm)]
    [TestCase("""{"note":"hi"}""", FormFault.NothingInIt)]
    [TestCase("""{"seen":[null],"cannot_tell":[],"people":"none","writing_to_you":false}""", FormFault.NothingInIt)]
    [TestCase("""{"seen":[],"cannot_tell":[],"people":"two","writing_to_you":false}""", FormFault.NothingInIt)]
    public async Task WithNothingToUse_ItIsNotRead(string answer, FormFault fault)
    {
        var failure = (await ReadingTry.ReadPicturesAsync(PretendModel.Saying(answer), pictures: 2)).Failure;

        Assert.That((failure?.Why, failure?.Fault),
            Is.EqualTo(((ReadingFailure?)ReadingFailure.NotTheForm, (FormFault?)fault)));
    }

    /// <summary>The form the wrong answers are made from is read, and so is one that fills all its room.</summary>
    [Test]
    public async Task AFormUpToItsLimits_IsRead()
    {
        var full = Form(Times(Line(Letters(300), "[2]"), 18), Times(Letters(300), 18));

        var good = await ReadingTry.ReadPicturesAsync(PretendModel.Saying(Good), pictures: 2);
        var filled = await ReadingTry.ReadPicturesAsync(PretendModel.Saying(full), pictures: 2);

        Assert.Multiple(() =>
        {
            Assert.That(LinesIn(good), Is.EqualTo(new int?[] { 1, 1 }));
            Assert.That(LinesIn(filled), Is.EqualTo(new int?[] { 18, 18 }));
        });
    }

    /// <summary>One list alone is enough, whichever of the two it is.</summary>
    [Test]
    public async Task OneListAlone_IsRead()
    {
        var seenOnly = await ReadingTry.ReadPicturesAsync(PretendModel.Saying(Form(cannotTell: "")), pictures: 2);
        var cannotTellOnly = await ReadingTry.ReadPicturesAsync(PretendModel.Saying(Form(seen: "")), pictures: 2);

        Assert.Multiple(() =>
        {
            Assert.That(LinesIn(seenOnly), Is.EqualTo(new int?[] { 1, 0 }));
            Assert.That(LinesIn(cannotTellOnly), Is.EqualTo(new int?[] { 0, 1 }));
        });
    }

    /// <summary>Characters that would drive a screen, a colour's start and a turn of the line, become spaces.</summary>
    [Test]
    public async Task CharactersThatDriveAScreen_BecomeSpaces()
    {
        const string sly = """
            "a\u001B[31mb\u202Ec"
            """;
        var answer = Form(Line(sly, "[1]"), sly);

        var tried = await ReadingTry.ReadPicturesAsync(PretendModel.Saying(answer), pictures: 2);

        Assert.That((tried.Reading?.Seen.FirstOrDefault()?.What, tried.Reading?.CannotTell.FirstOrDefault()),
            Is.EqualTo(("a [31mb c", "a [31mb c")));
    }

    /// <summary>
    /// An answer the model's side held back, or that ran out of room, is no reading, even when what came is a whole
    /// form.
    /// </summary>
    [TestCase("content_filter", ReadingFailure.Refused)]
    [TestCase("length", ReadingFailure.CutShort)]
    public async Task AnAnswerThatDidNotEndByItself_IsNotRead(string because, ReadingFailure why)
    {
        var model = PretendModel.Saying(Good, new ChatFinishReason(because));

        Assert.That((await ReadingTry.ReadPicturesAsync(model, pictures: 2)).Failure?.Why, Is.EqualTo(why));
    }

    /// <summary>An answer that says it came to its end is read as one that gives no reason is.</summary>
    [Test]
    public async Task AnAnswerThatCameToItsEnd_IsRead()
    {
        var model = PretendModel.Saying(Good, ChatFinishReason.Stop);

        Assert.That((await ReadingTry.ReadPicturesAsync(model, pictures: 2)).Reading?.Seen.Count, Is.EqualTo(1));
    }

    /// <summary>
    /// A model that can't be reached is asked once, and what the failure writes of itself has none of the words that
    /// came with it.
    /// </summary>
    [Test]
    public async Task AModelThatFails_IsAskedOnce_AndItsWordsAreLeftBehind()
    {
        var model = PretendModel.Failing(new HttpRequestException("the sign says turn left"));

        var failure = (await ReadingTry.ReadPicturesAsync(model)).Failure;

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(ReadingFailure.ModelFailed));
            Assert.That(model.Asks, Has.Count.EqualTo(1));
            Assert.That(failure?.ToString(), Does.Contain(nameof(ReadingFailedException)));
            Assert.That(failure?.ToString(), Does.Not.Contain("the sign says"));
            Assert.That(failure?.InnerException, Is.Null);
        });
    }

    /// <summary>An answer that isn't the form leaves none of its words on the failure either.</summary>
    [Test]
    public async Task AnAnswerThatIsNotTheForm_LeavesNoWordsBehind()
    {
        var failure = (await ReadingTry.ReadPicturesAsync(PretendModel.Saying("the sign says turn left"))).Failure;

        Assert.That(failure?.Why, Is.EqualTo(ReadingFailure.NotTheForm));
        Assert.Multiple(() =>
        {
            Assert.That(failure!.ToString(), Does.Contain(nameof(ReadingFailedException)));
            Assert.That(failure.ToString(), Does.Not.Contain("the sign says"));
            Assert.That(failure.InnerException, Is.Null);
        });
    }

    /// <summary>How many lines the seen list has, and how many the other one, or nothing without a reading.</summary>
    private static int?[] LinesIn(ReadingTry tried) =>
        [tried.Reading?.Seen.Count, tried.Reading?.CannotTell.Count];

    /// <summary>A form of these parts, each written as JSON, and right wherever a test gives none.</summary>
    private static string Form(string seen = Seen, string cannotTell = Text, string people = "\"one\"") =>
        $$"""{"seen":[{{seen}}],"cannot_tell":[{{cannotTell}}],"people":{{people}},"writing_to_you":false}""";

    /// <summary>A line of the seen list, of these words and pictures, both written as JSON.</summary>
    private static string Line(string what, string pictures) => $$"""{"what":{{what}},"pictures":{{pictures}}}""";

    /// <summary>A text of this many letters, each of which .NET keeps as two characters.</summary>
    private static string Letters(int count) =>
        JsonSerializer.Serialize(string.Concat(Enumerable.Repeat("\U0001F6AA", count)));

    /// <summary>The same thing this many times in a list.</summary>
    private static string Times(string thing, int count) => string.Join(',', Enumerable.Repeat(thing, count));

    /// <summary>One wrong answer, by the name of what is wrong with it, and what is left of it.</summary>
    private static TestCaseData Answer(string name, string answer, int seen, int cannotTell, FormFault? fault = null,
        PeopleSeen people = PeopleSeen.One) =>
        new TestCaseData(answer, seen, cannotTell, people, fault).SetName($"CostsItselfAlone_{name}");
}
