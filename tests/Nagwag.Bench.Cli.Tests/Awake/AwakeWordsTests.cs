using Microsoft.Extensions.Time.Testing;
using Nagwag.Bench.Cli.Awake;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Bench.Cli.Tests.Awake;

/// <summary>What the person reads of the AI that is woken, and what it reads itself, each word for word.</summary>
public sealed class AwakeWordsTests
{
    private static readonly DateTimeOffset At = new(2027, 1, 10, 20, 0, 0, TimeSpan.Zero);

    /// <summary>Two minutes later, on a clock two hours ahead of UTC, as the person's is.</summary>
    private static readonly FakeTimeProvider Clock = MakeClock();

    /// <summary>Its words have the person's own time before them, and an offer after them only for a photo.</summary>
    [TestCase(true, " Want to see it? Type show me.")]
    [TestCase(false, "")]
    public void WhatItSaid_IsTold_WithAnOfferOnlyForAPhoto(bool hasPhoto, string offer)
    {
        var news = new AwakeNews(At, "A man sits at the desk.", Why: null, HasPhoto: hasPhoto);

        Assert.That(new AwakeWords(Clock).Write(news), Is.EqualTo($"22:00:00 The AI: A man sits at the desk.{offer}"));
    }

    /// <summary>Why nobody could look is a sentence of the program's own, for each reason another one.</summary>
    [Test]
    public void EachReason_HasItsOwnSentence()
    {
        var words = new AwakeWords(Clock);
        var told = Enum.GetValues<NoLook>()
            .Select(why => words.Write(new AwakeNews(At, Said: null, why))).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(told, Is.Unique);
            Assert.That(told, Is.All.StartsWith("22:00:00 The AI can't tell what it was: "));
            Assert.That(told[0], Is.EqualTo("22:00:00 The AI can't tell what it was: it has had its looks for this " +
                                            "hour, and looks again when it may."));
            Assert.That(words.Write(new AwakeNews(At, null, NoLook.Refused, "too warm")), Is.EqualTo(
                "22:00:00 The AI can't tell what it was: the Eye said no to a photo (\"too warm\")."));
        });
    }

    /// <summary>
    /// It is told each movement with who noticed it, which sensor can't be heard, and what it said before in a place
    /// that says these are its own notes.
    /// </summary>
    [Test]
    public void ItsMessage_KeepsItsNotesApart()
    {
        var before = new ToldBefore(At.AddMinutes(-5), "A man sits at the desk.");
        var call = new WakeCall([new Moved(At, NoticingSensors.MotionSensor)], NoticingSensors.Radar,
            IsNewVisit: false, CanLook: true, before, LastFailed: true);

        Assert.That(new AwakePrompt(Clock).Write(call), Is.EqualTo(
            """
            The program wakes you: the sensors noticed more in the visit you were woken for before.
            - 22:00:00: the motion sensor
            The radar can't be heard now, so it may have missed something.

            Your own notes, which the program keeps for you. They are what you did before, and the person wrote none:
            - 21:55:00: you told the person "A man sits at the desk."
            - Your last turn came to nothing. The person knows that already, so it is no news.
            """.ReplaceLineEndings("\n")));
    }

    /// <summary>A clock whose person lives two hours ahead of UTC.</summary>
    private static FakeTimeProvider MakeClock()
    {
        var clock = new FakeTimeProvider(At.AddMinutes(2));
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("ours", TimeSpan.FromHours(2), "ours", "ours"));
        return clock;
    }
}
