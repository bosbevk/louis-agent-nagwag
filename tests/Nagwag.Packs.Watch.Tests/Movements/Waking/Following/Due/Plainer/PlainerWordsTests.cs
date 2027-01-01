using Nagwag.Packs.Watch.Movements.Waking.Words.Adding;
using Nagwag.Packs.Watch.Tests.Movements.Story.Room;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Due.Plainer;

/// <summary>
/// What an AI may say of a look is who is there, where, what they do and what is new. All that says nothing goes, and
/// what stays is said plainly and isn't longer than a person reads.
/// </summary>
public sealed class PlainerWordsTests
{
    private const string AWoman = "woman dress blue none boots ?";
    private const string AMan = "man jacket orange none shoes ?";

    /// <summary>That nothing needs the person is no news, in whatever words.</summary>
    [TestCase("Woman 1 seems to be leaving, on the left. Nothing seems to need you right now.",
        "Woman 1 seems to be leaving, on the left.")]
    [TestCase("Woman 1 is now on the left. Nothing seems to need you.", "Woman 1 is now on the left.")]
    [TestCase("Woman 1 is now on the left, and nothing here needs your attention at the moment.",
        "Woman 1 is now on the left.")]
    [TestCase("Nothing needs you to get up and look now.", "")]
    [TestCase("There's no need to get up. Woman 1 is on the left.", "Woman 1 is on the left.")]
    [TestCase("You don't need to do anything.", "")]
    [TestCase("It doesn't need you right now.", "")]
    [TestCase("There is nothing to worry about.", "")]
    [TestCase("Everything seems calm, and woman 1 is on the left.", "Woman 1 is on the left.")]
    [TestCase("Nothing needs you, but woman 1 is at the gate.", "Woman 1 is at the gate.")]
    public void ThatNothingNeedsYou_IsNoNews(string words, string told) =>
        Assert.That(Keep(words, Here(AWoman)), Is.EqualTo(told));

    /// <summary>What only looks like it is news and stays.</summary>
    [TestCase("Nothing needs you except woman 1 at the gate.")]
    [TestCase("Nothing stands at the gate now but a box.")]
    [TestCase("Woman 1 needs your help.")]
    [TestCase("Woman 1 is quiet and sits on the ground.")]
    public void WhatNeedsYou_Stays(string words) => Assert.That(Keep(words, Here(AWoman)), Is.EqualTo(words));

    /// <summary>That man 2 is a man says nothing, and what he does beside it does.</summary>
    [TestCase("Man 2 seems to be a man, standing on the right and looking towards the camera.",
        "Man 2 is standing on the right and looking towards the camera.")]
    [TestCase("Man 2 seems to be a man.", "")]
    [TestCase("Woman 1 is gone, and man 2 appears to be a person.", "Woman 1 is gone.")]
    [TestCase("Man 2 is a man who holds a box.", "Man 2 holds a box.")]
    [TestCase("Man 2 is a man standing at the gate.", "Man 2 is standing at the gate.")]
    [TestCase("Person 2 seems to be a man.", "Person 2 seems to be a man.")]
    [TestCase("Man 2 seems to be a man in an orange jacket.", "Man 2 seems to be a man in an orange jacket.")]
    public void ThatAManIsAMan_IsNotSaid(string words, string told) =>
        Assert.That(Keep(words, Here(AMan)), Is.EqualTo(told));

    /// <summary>The one woman of a sentence is "her" in it, and not "them".</summary>
    [TestCase("Woman 1 is back in the middle, walking past the metal fence, after I last saw them leaving.",
        "Woman 1 is back in the middle, walking past the metal fence, after I last saw her leaving.")]
    [TestCase("Man 1 is at the gate with their bag, and they're looking at the camera.",
        "Man 1 is at the gate with his bag, and he is looking at the camera.")]
    [TestCase("Man 1 waits, and they don't move.", "Man 1 waits, and he doesn't move.")]
    public void OneWhoseSexIsKnown_IsHeOrShe(string words, string told) =>
        Assert.That(Keep(words, Here(AWoman)), Is.EqualTo(told));

    /// <summary>In doubt whom it means the word stays as it was written.</summary>
    [TestCase("Person 1 is back after I last saw them leaving.")]
    [TestCase("Woman 1 meets man 2, and I saw them leaving.")]
    [TestCase("Woman 1 looks at the white cars and walks past them.")]
    [TestCase("Woman 1 stops, and they walk on.")]
    [TestCase("Woman 1 and somebody are there, and I saw them leaving.")]
    public void WhoeverElseItMayMean_StaysThey(string words) =>
        Assert.That(Keep(words, Here(AWoman)), Is.EqualTo(words));

    /// <summary>With two people there, "them" may be both.</summary>
    [Test]
    public void WithTwoPeopleThere_TheyStay()
    {
        const string words = "Woman 1 is back after I last saw them leaving.";

        Assert.That(Keep(words, Here(AWoman, AMan)), Is.EqualTo(words));
    }

    /// <summary>Whoever was told as gone isn't told as missing again ten seconds later, in whatever words.</summary>
    [TestCase("Man 2 is standing on the right. Woman 1 isn't seen now, and may be hidden.",
        "Man 2 is standing on the right.")]
    [TestCase("Man 2 is standing on the right, and I can't see woman 1 any more.", "Man 2 is standing on the right.")]
    [TestCase("Woman 1 is no longer visible, but man 2 is standing on the right.", "Man 2 is standing on the right.")]
    [TestCase("The woman isn't seen now; she may be hidden.", "")]
    [TestCase("Woman 1 is gone.", "")]
    [TestCase("Man 2 is no longer visible.", "Man 2 is no longer visible.")]
    [TestCase("Woman 1 is back on the left.", "Woman 1 is back on the left.")]
    public void WhoWasToldAsGone_IsNotMissingAgain(string words, string told)
    {
        var visit = Here(AWoman);
        visit.See();
        visit.See();
        visit.See(Who(AMan, "standing"));

        Assert.That(Keep(words, visit), Is.EqualTo(told));
    }

    /// <summary>That somebody has just gone is news, and so is that one may be hidden.</summary>
    [TestCase(1, "Woman 1 isn't seen now, and may be hidden.")]
    [TestCase(2, "Woman 1 is gone.")]
    [TestCase(2, "She is gone.")]
    public void WhoJustWent_IsToldOf(int looksWithout, string words)
    {
        var visit = Here(AWoman);
        for (var look = 0; look < looksWithout; look++) visit.See();

        Assert.That(Keep(words, visit), Is.EqualTo(words));
    }

    /// <summary>A line over fifty words loses whole sentences from its end, and never a warning or its first.</summary>
    [Test]
    public void ALineThatIsTooLong_LosesItsLastSentences()
    {
        const string first = "Woman 1 is in the middle and looks at the camera.";
        const string second = "She has a small brown box in front of her feet and turns it round and round slowly.";
        const string third = "The dog on the left is asleep beside the big green bin near the corner of the yard.";
        const string warning = "Get up and look now.";

        Assert.Multiple(() =>
        {
            Assert.That(Keep($"{first} {second}", Here(AWoman)), Is.EqualTo($"{first} {second}"));
            Assert.That(Keep($"{first} {second} {third}", Here(AWoman)), Is.EqualTo($"{first} {second}"));
            Assert.That(Keep($"{first} {second} {third} {warning}", Here(AWoman)),
                Is.EqualTo($"{first} {second} {warning}"));
        });
    }

    /// <summary>A visit in which these people were just seen.</summary>
    private static PlayedVisit Here(params string[] people)
    {
        var visit = new PlayedVisit();
        visit.See([.. people.Select(looks => Who(looks, "standing"))]);
        return visit;
    }

    /// <summary>What is left of words about the last look, by an AI that was woken with the scene of then.</summary>
    private static string Keep(string words, PlayedVisit visit)
    {
        var (scene, names) = visit.TakeScene();
        var borneOut = new BorneOutWords();
        borneOut.NoteWoken(scene, action: null, names);
        return borneOut.Keep(words, visit.Last);
    }
}
