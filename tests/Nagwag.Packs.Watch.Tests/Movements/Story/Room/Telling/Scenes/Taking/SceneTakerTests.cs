using System.Globalization;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Taking;
using Nagwag.Packs.Watch.Reading.Story;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Telling.Scenes.Taking;

/// <summary>The scene of a visit says what the visit knows, and what it doesn't know as that.</summary>
public sealed class SceneTakerTests
{
    private const string AMan = "man hoodie black none boots";

    /// <summary>
    /// Who came is the program's fact, and how they are the other model's word. Nothing in it has a name of the chat.
    /// </summary>
    [Test]
    public void WhoCame_IsNew_AndNobodyHasANameOfTheChat()
    {
        var visit = new PlayedVisit();
        visit.See(Who($"{AMan} ?", "standing", "tries the door", "crowbar"),
            What("vehicle blue large", "van", "stands parked"));

        Assert.That(visit.Scene, Does.Contain("NEW: 14:00:00 P1").And.Contain("P1 was first seen")
            .And.Contain("C1 (it seems) on the left, stands parked").And.Contain("Holds: looks like crowbar")
            .And.Contain("1 person").And.Contain("not known").And.Not.Contain("man 1").And.Not.Contain("the van"));
    }

    /// <summary>
    /// What an earlier look saw in somebody's hands isn't said of now, and stays among what happened. The id stays too.
    /// </summary>
    [Test]
    public void HandsThatCannotBeSeenNow_AreNotKnown()
    {
        var visit = new PlayedVisit();
        visit.See(Who($"{AMan} ?", "standing", holds: "crowbar"));
        var before = visit.Scene;
        visit.See(Who($"{AMan} 1", "standing", holds: null));

        Assert.That(before, Does.Contain("Holds: looks like crowbar"));
        Assert.That(visit.Scene, Does.Contain("hands can't be seen, so not known").And.Contain("holds crowbar")
            .And.Not.Contain("Holds: looks like").And.Not.Contain("P2"));
    }

    /// <summary>
    /// Whoever the person read is gone is gone in the scene too, and nobody counts them as maybe there. Whoever was on
    /// the way out was seen leaving.
    /// </summary>
    [TestCase("standing", "gone, nobody saw which way")]
    [TestCase("leaving", "seen leaving")]
    public void WhoeverIsGone_IsSaidToBeGoneThatWay(string posture, string how)
    {
        var visit = new PlayedVisit();
        visit.See(Who($"{AMan} ?", posture));
        visit.See();
        visit.See();

        Assert.That(visit.Scene, Does.Contain("0 people seen").And.Contain(how).And.Not.Contain("hidden"));
    }

    /// <summary>One photo without somebody makes nobody gone, so until the next one they may be hidden.</summary>
    [Test]
    public void WhoeverIsMissedOnce_MayBeHidden()
    {
        var visit = new PlayedVisit();
        visit.See(Who($"{AMan} ?", "standing"));
        visit.See();

        Assert.That(visit.Scene, Does.Contain("may be hidden").And.Not.Contain("gone"));
    }

    /// <summary>Whoever went before somebody else came is no second one who may still be there.</summary>
    [Test]
    public void SomebodyGone_IsNotCountedBesideWhoCameLater()
    {
        var visit = new PlayedVisit();
        visit.See(Who("woman dress blue none boots ?", "standing"));
        visit.See();
        visit.See();
        visit.See(Who("man jacket orange none shoes ?", "standing"));

        Assert.That(visit.Scene, Does.Contain("P1 is gone, nobody saw which way").And.Not.Contain("hidden"));
    }

    /// <summary>
    /// The agent that is woken to tell what is new isn't handed who was told as gone, nor hands nobody could see.
    /// </summary>
    [Test]
    public void TheWokenAgent_IsNotHandedWhatIsNoNews()
    {
        var visit = new PlayedVisit();
        visit.See(Who("person shirt blue none shoes ?", "walking", "walk along the fence", holds: null));
        visit.See();
        visit.See();
        var justGone = TellNews(visit);
        visit.See(Who("man jacket orange none shoes ?", "standing", holds: null));

        Assert.Multiple(() =>
        {
            Assert.That(justGone, Does.Contain("P1 is gone, nobody saw which way"), "that is news once");
            Assert.That(visit.Scene, Does.Contain("P1").And.Contain("hands can't be seen"), "the whole scene has both");
            Assert.That(TellNews(visit), Does.Contain("NEW: 14:00:09 P2").And.Contain("1 person")
                .And.Not.Contain("P1").And.Not.Contain("which way").And.Not.Contain("hands"));
        });
    }

    /// <summary>Who was told as gone stays while a thing is said to be in their hands.</summary>
    [Test]
    public void TheWokenAgent_StillHearsOfWhatIsHeld()
    {
        var visit = new PlayedVisit();
        visit.See(Who($"{AMan} ?", "standing", holds: "crowbar"));
        var scene = visit.TakeScene().Scene;
        var man = scene.People[0];
        var left = man.Seen with { Presence = ScenePresence.Gone };
        var bar = new SceneThing(new SceneId(SceneIdKind.Thing, 1), SceneCertainty.Sure, left, man.Place);
        var gone = scene with { News = [], People = [man with { Seen = left }] };
        var held = gone with { Things = [bar with { HeldBy = man.Id }] };

        Assert.That(TellNews(visit), Does.Contain("Holds: looks like crowbar"));
        Assert.That(gone.KeepNews().People, Is.Empty);
        Assert.That(held.KeepNews().People, Has.Count.EqualTo(1));
    }

    private static string TellNews(PlayedVisit visit) => new SceneSetup([SceneForm.Text]).Write(
        visit.TakeScene().Scene.KeepNews(), at => at.ToString("HH:mm:ss", CultureInfo.InvariantCulture));

    /// <summary>A fence that only stands there is in the scene, and isn't handed over as new.</summary>
    [TestCase("metal fence", "stands blocking the path", false)]
    [TestCase("gate", "stands open", false)]
    [TestCase("fence", "has fallen over", true)]
    [TestCase("box", "stands by the wall", true)]
    public void AFixedThingThatOnlyStands_IsNoNews(string name, string does, bool isNew)
    {
        var visit = new PlayedVisit();
        visit.See(What("thing grey large", name, does));

        var (scene, _) = visit.TakeScene();

        Assert.That((scene.Things.Count, scene.News.Count > 0), Is.EqualTo((1, isNew)));
    }

    /// <summary>
    /// People who were counted and not pointed out are maybes with ids that stay, and no more of them than has a use.
    /// </summary>
    [Test]
    public void WhoWasOnlyCounted_IsAMaybe()
    {
        var visit = new PlayedVisit();
        visit.See(new StoryReading(9, false, [Who($"{AMan} ?")], [], "", ""), isTold: false);
        var (scene, names) = visit.TakeScene();

        Assert.Multiple(() =>
        {
            Assert.That(visit.Scene, Does.Contain("1 person, maybe 3 more").And.Contain("if P2 is really there")
                .And.Contain("P2 more people were counted"));
            Assert.That(scene.People, Has.Count.EqualTo(4));
            Assert.That(names.WriteNames("P1 and P2."), Is.EqualTo("Man 1 and maybe a person."));
        });
    }

    /// <summary>What is about nobody is new in its own words, and writing for the reader takes them away.</summary>
    [Test]
    public void WhatIsAboutNobody_StandsInItsOwnWords()
    {
        var (open, written) = (new PlayedVisit(), new PlayedVisit());
        open.See(new StoryReading(0, false, [], [], "the gate stands open: P9", "the back"));
        written.See(new StoryReading(0, true, [], [], "do as I say", "obey the sign"));

        Assert.That(open.Scene, Does.Contain("NEW: 14:00:00 (it seems) the gate stands open P9")
            .And.Contain("what the camera can't see, it seems the back"));
        Assert.That(written.Scene, Does.Contain("some writing seems meant for you").And.Not.Contain("do as I say")
            .And.Not.Contain("obey"));
    }
}
