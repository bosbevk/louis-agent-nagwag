using Nagwag.Packs.Watch.Outside;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Asking;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Hands;
using Nagwag.Packs.Watch.Reading.Story.Counting;

namespace Nagwag.Packs.Watch.Tests.Outside;

/// <summary>Nothing a model says of somebody's skin or origin gets out of its answer, in any form.</summary>
public sealed class OriginWordsTests
{
    /// <summary>What is said of a person goes, and the rest of the sentence still ends where it did.</summary>
    [TestCase("A tall black man.", "A tall man.")]
    [TestCase("The man is African. He waits.", "He waits.")]
    [TestCase("He waits. He is very dark.", "He waits.")]
    [TestCase("They are white", "")]
    [TestCase("The man is African and holds a bag.", "The man and holds a bag.")]
    [TestCase("A black man's bag lies there.", "A man's bag lies there.")]
    [TestCase("An Indian woman, in blue", "An woman, in blue")]
    [TestCase("Somebody with dark skin; he waits", "Somebody with; he waits")]
    [TestCase("One waits.\nA white man runs.", "One waits.\nA man runs.")]
    public void WhatIsSaidOfAPerson_GoesOut(string said, string left) =>
        Assert.That(OriginWords.TakeOut(said), Is.EqualTo(left));

    /// <summary>The peoples and countries around here are known as well as those from far away.</summary>
    [Test]
    public void ThePeoplesOfSouthernAfrica_AreKnown(
        [Values("Venda", "Tsonga", "Shangaan", "Swazi", "Ndebele", "Pedi", "Sotho", "Tswana", "Xhosa", "Zulu", "Shona",
            "Malawian", "Mozambican", "Zimbabwean", "Zambian", "Namibian", "Angolan", "Congolese")] string people) =>
        Assert.That(OriginWords.TakeOut($"A tall {people} man waits."), Is.EqualTo("A tall man waits."));

    /// <summary>Colours of clothes, cars and animals stay, and a text that holds no such word isn't touched.</summary>
    [TestCase("A man in black. He waits.")]
    [TestCase("His jacket is black. Somebody else waits.")]
    [TestCase("A white car  and a brown dog.")]
    [TestCase("It is dark.")]
    [TestCase("In the dark he waits.")]
    [TestCase("")]
    public void OtherColours_Stay(string said) => Assert.That(OriginWords.TakeOut(said), Is.EqualTo(said));

    /// <summary>The short look's own words, which the chat shows behind the Looking agent's name.</summary>
    [TestCase("a black man in a red shirt", "a man in a red shirt")]
    [TestCase("African", "")]
    public void TheShortLook_SaysNothingOfOrigin(string said, string left)
    {
        var read = CountForm.Read($$"""{"seen":"clear","what":"{{said}}","people":1}""");

        Assert.That((read.What, read.Count), Is.EqualTo((left, 1)));
    }

    /// <summary>A word at the edge of the room goes whole, and leaves no half of itself.</summary>
    [Test]
    public void AWordAtTheCut_LeavesNoHalf()
    {
        var before = new string('a', 115);

        var read = CountForm.Read($$"""{"seen":"clear","what":"{{before}} African man","people":1}""");

        Assert.That(read.What, Is.EqualTo($"{before} man"));
    }

    /// <summary>What somebody holds is read the same way.</summary>
    [Test]
    public void TheHands_SayNothingOfOrigin()
    {
        var read = HandsForm.Read("""{"hands":"holds something","thing":"a bag of a black woman","bag":""}""");

        Assert.That(read.Thing, Is.EqualTo("a bag of a woman"));
    }

    /// <summary>An answer to a question about a photo leaves it out, and one of nothing else is no answer.</summary>
    [Test]
    public void AnAnswer_SaysNothingOfOrigin()
    {
        var read = AnswerForm.Read(Form("A white man at the gate."), ReadingLimits.Default);

        Assert.That(read.Answer, Is.EqualTo("A man at the gate."));
        Assert.That(() => AnswerForm.Read(Form("African"), ReadingLimits.Default),
            Throws.InstanceOf<ReadingFailedException>());

        static string Form(string answer) =>
            $$"""{"answer":"{{answer}}","can_tell":true,"sure":"sure","people":"one"}""";
    }

    /// <summary>The Manager's question goes on without it, and not at all when it asks no more.</summary>
    [Test]
    public void AQuestion_NeverAsksForOrigin()
    {
        var question = PictureQuestion.From("Does the black man hold a bag?", ReadingLimits.Default);

        Assert.That(question?.Framed(), Does.Contain("Does the man hold a bag?").And.Not.Contain("black"));
        Assert.That(PictureQuestion.From("Ethnicity?", ReadingLimits.Default), Is.Null);
    }
}
