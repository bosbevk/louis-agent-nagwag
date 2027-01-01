using Nagwag.Packs.Watch.Movements.Waking.Words.Adding;
using Nagwag.Packs.Watch.Tests.Movements.Story.Room;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Due.Plainer;

/// <summary>That hands, a face or what somebody carries can't be seen is never news.</summary>
public sealed class HandsUnseenTests
{
    /// <summary>The words real Haiku wrote, three times in half a minute.</summary>
    [TestCase("They seem to be passing by, and I can't see their hands.", "They seem to be passing by.")]
    [TestCase("Somebody seems to have walked through the gate in the middle, not stopping at it. " +
              "Their hands still can't be seen, so I can't tell if they carry anything.",
        "Somebody seems to have walked through the gate in the middle, not stopping at it.")]
    [TestCase("Somebody is still here, now walking along the fence on the left, and their hands still can't be seen.",
        "Somebody is still here, now walking along the fence on the left.")]
    public void WhatHaikuWrote_IsCutToWhoIsThere(string words, string told) =>
        Assert.That(Keep(words), Is.EqualTo(told));

    /// <summary>However it is put, and with nothing else left there is no line.</summary>
    [TestCase("I still can't see their hands.", "")]
    [TestCase("Their hands still can't be seen.", "")]
    [TestCase("Their hands and face aren't visible.", "")]
    [TestCase("I can't make out their face, and I can't tell what they carry.", "")]
    [TestCase("I can't tell whether they are holding anything in their hands.", "")]
    [TestCase("What they carry isn't clear.", "")]
    [TestCase("His hands can't be seen, but he is at the gate.", "He is at the gate.")]
    [TestCase("Person 1's hands are not visible, and person 1 is at the gate.", "Person 1 is at the gate.")]
    public void ThatTheyCannotBeSeen_Goes(string words, string told) => Assert.That(Keep(words), Is.EqualTo(told));

    /// <summary>What somebody does with them, or hides them behind, is news and stays.</summary>
    [TestCase("Their face can't be seen behind a mask.")]
    [TestCase("Their face is covered.")]
    [TestCase("They hide their hands behind their back.")]
    [TestCase("He holds something small; I can't make out what.")]
    [TestCase("He holds something, but I can't tell what he holds.")]
    [TestCase("I can see their hands at the lock.")]
    public void WhatIsNews_Stays(string words) => Assert.That(Keep(words), Is.EqualTo(words));

    private static string Keep(string words)
    {
        var visit = new PlayedVisit();
        visit.See(Who("person shirt blue none shoes ?", "walking", "walk past the fence", holds: null));
        var (scene, names) = visit.TakeScene();
        var borneOut = new BorneOutWords();
        borneOut.NoteWoken(scene, action: null, names);
        return borneOut.Keep(words, visit.Last);
    }
}
