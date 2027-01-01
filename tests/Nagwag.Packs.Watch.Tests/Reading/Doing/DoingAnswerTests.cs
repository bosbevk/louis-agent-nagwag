using Microsoft.Extensions.AI;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Doing.Choices;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.People.Details;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;

namespace Nagwag.Packs.Watch.Tests.Reading.Doing;

/// <summary>What counts as a model's answer: each field by itself, so an odd word never costs the whole.</summary>
public sealed class DoingAnswerTests
{
    private static readonly DoingStep PutsDown = new(DoingWho.Only, DoingKind.PutsDown, 5, 6, "the bat");

    private const string Good = """{"who":"only","kind":"puts_down","from":5,"to":6,"what":"the bat"}""";

    /// <summary>A man fetches a bat, swings it and puts it down.</summary>
    [Test]
    public async Task EveryStep_IsRead_InOrder()
    {
        var reading = await ReadAsync(Form(
            """{"who":"left","kind":"picks_up","from":1,"to":2,"what":"a bat"}""",
            """{"who":"left","kind":"swings","from":3,"to":4,"what":"the bat."}""",
            Good));

        Assert.That(reading.Steps, Is.EqualTo(new[]
        {
            new DoingStep(DoingWho.Left, DoingKind.PicksUp, 1, 2, "a bat"),
            new DoingStep(DoingWho.Left, DoingKind.Swings, 3, 4, "the bat"),
            PutsDown
        }));
        Assert.That((reading.Now, reading.Seen), Is.EqualTo(("stands by the table", DoingSeen.Clear)));
        Assert.That(reading.Faults, Is.Empty);
    }

    /// <summary>How each person looks is read beside the steps, and what can't be told stays so.</summary>
    [Test]
    public async Task HairFaceAndAge_AreReadOfEachPerson()
    {
        var reading = await ReadAsync("""
            {"steps":[],"now":"waits","seen":"clear","people":2,"persons":[
             {"spot":"left","hair":"long_grey_hair","face":"glasses","age":"old"},
             {"spot":"right","hair":"curly","face":"cannot_tell","age":"adult"}]}
            """);

        Assert.That(reading.Persons, Is.EqualTo(new[]
        {
            new DoingLooks(StorySpot.Left, new PersonDetails(HairKind.LongGreyHair, FaceKind.Glasses, AgeKind.Old)),
            new DoingLooks(StorySpot.Right,
                new PersonDetails(HairKind.CannotTell, FaceKind.CannotTell, AgeKind.Adult))
        }));
    }

    /// <summary>A word the form doesn't offer, or a photo that isn't there, costs that one step.</summary>
    [TestCase("""{"who":"only","kind":"dances","from":1,"to":2}""", FormFault.WordNotOnTheList)]
    [TestCase("""{"who":"the man","kind":"turns","from":1,"to":2}""", FormFault.WordNotOnTheList)]
    [TestCase("""{"kind":"turns","from":1,"to":2}""", FormFault.PartMissing)]
    [TestCase("""{"who":"only","kind":"turns","from":1,"to":9}""", FormFault.BrokenEntry)]
    [TestCase("""{"who":"only","kind":"turns","from":4,"to":3}""", FormFault.BrokenEntry)]
    [TestCase("""{"who":"only","kind":"turns","from":2}""", FormFault.BrokenEntry)]
    [TestCase("\"turns\"", FormFault.BrokenEntry)]
    public async Task AnOddStep_CostsItselfOnly(string odd, FormFault fault)
    {
        var reading = await ReadAsync(Form(odd, Good));

        Assert.That(reading.Steps, Is.EqualTo(new[] { PutsDown }));
        Assert.That(reading.Now, Is.EqualTo("stands by the table"));
        Assert.That(reading.Faults, Is.EqualTo(new[] { fault }));
    }

    /// <summary>No more are read than were asked for.</summary>
    [Test]
    public async Task AFourthStep_IsNotRead()
    {
        var reading = await ReadAsync(Form(Good, Good, Good, Good));

        Assert.That(reading.Steps, Has.Count.EqualTo(3));
        Assert.That(reading.Faults, Is.EqualTo(new[] { FormFault.TooMany }));
    }

    /// <summary>Nothing changed is an answer.</summary>
    [Test]
    public async Task NothingChanged_IsAGoodAnswer()
    {
        var reading = await ReadAsync("""{"steps":[],"now":"reads","seen":"clear"}""");

        Assert.That((reading.Steps.Count, reading.Now, reading.Seen), Is.EqualTo((0, "reads", DoingSeen.Clear)));
        Assert.That(reading.Faults, Is.Empty);
    }

    /// <summary>Not being able to tell is never read as nothing happening, nor is an answer that doesn't say.</summary>
    [TestCase("""{"steps":[],"now":"cannot_tell","seen":"cannot_tell"}""")]
    [TestCase("""{"steps":[],"now":""}""")]
    [TestCase("""{"steps":[],"now":"","seen":"perhaps"}""")]
    public async Task WhatCannotBeTold_IsSaidSo(string answer)
    {
        var reading = await ReadAsync(answer);

        Assert.That((reading.Now, reading.Seen), Is.EqualTo(("", DoingSeen.CannotTell)));
    }

    /// <summary>An answer that broke off keeps its whole steps.</summary>
    [Test]
    public async Task AnAnswerThatRanOutOfRoom_KeepsWhatCame()
    {
        var cut = $$"""{"steps":[{{Good}},{"who":"only","kind":"tur""";

        var reading = await Questions.ReadAsync(PretendModel.Saying(cut, ChatFinishReason.Length));

        Assert.That(reading.Steps, Is.EqualTo(new[] { PutsDown }));
        Assert.That(reading.Faults, Does.Contain(FormFault.CutOff));
    }

    /// <summary>Words with no form, or a form with nothing of ours in it, are no answer.</summary>
    [TestCase("He walks about.", FormFault.NoForm)]
    [TestCase("""{"people":1}""", FormFault.NothingInIt)]
    public void WithNoFormToRead_ItIsAFailure(string answer, FormFault fault) =>
        Assert.That(
            () => ReadAsync(answer),
            Throws.TypeOf<ReadingFailedException>()
                .With.Property(nameof(ReadingFailedException.Why)).EqualTo(ReadingFailure.NotTheForm)
                .And.Property(nameof(ReadingFailedException.Fault)).EqualTo(fault));

    /// <summary>The model has the time it was given and not a tick more.</summary>
    [Test]
    public async Task AModelThatNeverAnswers_IsStoppedAfterTheGivenTime()
    {
        var clock = new FakeTimeProvider();
        var model = PretendModel.Silent();
        var reading = Questions.ReadAsync(model, clock);

        clock.Advance(Questions.Room.LongestAnswer - TimeSpan.FromTicks(1));
        var before = model.Asks.Single().Stop.IsCancellationRequested;
        clock.Advance(TimeSpan.FromTicks(1));
        var after = model.Asks.Single().Stop.IsCancellationRequested;

        // Asserted first, since a read that isn't stopped would only be waited for.
        Assert.That((before, after), Is.EqualTo((false, true)));
        Assert.That(
            async () => await reading,
            Throws.TypeOf<ReadingFailedException>()
                .With.Property(nameof(ReadingFailedException.Why)).EqualTo(ReadingFailure.TimedOut));
    }

    /// <summary>A form with these steps.</summary>
    private static string Form(params string[] steps) =>
        $$"""{"steps":[{{string.Join(",", steps)}}],"now":"stands by the table","seen":"clear"}""";

    private static Task<DoingReading> ReadAsync(string answer) => Questions.ReadAsync(PretendModel.Saying(answer));
}
