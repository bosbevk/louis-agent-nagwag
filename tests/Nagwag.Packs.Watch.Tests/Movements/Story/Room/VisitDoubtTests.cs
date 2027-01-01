using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room;

/// <summary>
/// What a doubt that somebody is still the same says: why, by what clearly differs from how they last clearly looked,
/// or that too little can be seen, which waits for their next line or the next look.
/// </summary>
public sealed class VisitDoubtTests
{
    private const string Blue = "man shirt blue none boots 1";
    private const string Red = "man jacket red none boots 1";
    private const string Unseen = "person cannot_tell cannot_tell cannot_tell cannot_tell ?";
    private const string CannotSee = "I can't see enough to tell if this is still man 1.";
    private const string Otherwise = "Man 1 wears a red jacket now, not a blue shirt. It may be somebody else.";

    [Test]
    public void WhatClearlyDiffers_IsToldAtOnce_AndOnce()
    {
        var visit = new PlayedVisit();
        visit.See(Who(Blue));

        Assert.That((visit.See(Who(Red)), visit.See(Who(Red))), Is.EqualTo((Otherwise, "")));
    }

    /// <summary>
    /// A hat and shoes are read in fixed choices too. A garment and a colour near the ones before are no difference.
    /// </summary>
    [TestCase("man jacket black helmet boots 1", "a helmet now, not a cap")]
    [TestCase("man jacket black cap sandals 1", "sandals now, not boots")]
    public void AnotherHatOrOtherShoes_AreSaidToo(string now, string differs)
    {
        var visit = new PlayedVisit();
        visit.See(Who("man shirt blue cap boots 1"));

        Assert.That(visit.See(Who(now)), Is.EqualTo($"Man 1 wears {differs}. It may be somebody else."));
    }

    [Test]
    public void WithNothingToGoBy_ItWaitsALook_AndIsThenSaidOnce()
    {
        var visit = new PlayedVisit();
        visit.See(Who(Blue));

        string[] told = [visit.See(Who(Unseen)), visit.See(Who(Unseen)), visit.See(Who(Unseen))];

        Assert.That(told, Is.EqualTo(new[] { "", CannotSee, "" }));
    }

    [Test]
    public void ItGoesWithTheNextLineAboutThem()
    {
        var visit = new PlayedVisit();
        visit.See(Who(Blue));

        Assert.That(visit.See(Who(Unseen, "sitting")), Is.EqualTo($"{CannotSee} Man 1 is sitting now."));
    }

    [Test]
    public void ALookThatCanTellAgain_LetsItGo()
    {
        var visit = new PlayedVisit();
        visit.See(Who(Blue));

        string[] told = [visit.See(Who(Unseen)), visit.See(Who(Blue)), visit.See(Who(Blue))];

        Assert.That(told, Is.EqualTo(new[] { "", "", "" }));
    }

    /// <summary>A poor look in between says nothing of how they look, so the last clear one still counts.</summary>
    [Test]
    public void ItIsHeldAgainstTheLastClearLooks_NotTheLastLook()
    {
        var visit = new PlayedVisit();
        visit.See(Who(Blue));
        visit.See(Who(Unseen));

        Assert.That(visit.See(Who(Red)), Is.EqualTo(Otherwise));
    }

    [Test]
    public void AnAnimal_IsToldOfTheSameWay()
    {
        var visit = new PlayedVisit();
        var dog = What("dog white small", "small white dog");
        visit.See(What("cat white small", "white cat"));

        Assert.That((visit.See(dog), visit.See(dog)),
            Is.EqualTo(("", "I can't see enough to tell if this is still the cat.")));
    }

    [Test]
    public void SomebodyWhoIsThere_IsAlwaysToldOf()
    {
        var visit = new PlayedVisit();
        var first = visit.See(Who(Unseen));
        // Gone takes two looks without them.
        visit.See();
        visit.See();

        Assert.That((first, visit.See(Who(Unseen))),
            Is.EqualTo(("Person 1 is there: in the middle.", "Person 1 is back, I think: in the middle.")));
    }

    /// <summary>
    /// One look that misses them says nothing of their going. They are still held against their clear looks, so whoever
    /// plainly wears another top in the next one is somebody new.
    /// </summary>
    [Test]
    public void WhoeverWasOnlyMissed_IsStillHeldAgainstTheirClearLooks()
    {
        var visit = new PlayedVisit();
        visit.See(Who(Blue));
        var missed = visit.See();

        Assert.That((missed, visit.See(Who(Red))), Is.EqualTo(("",
            "Man 2 is there: in the middle. Man 1 is no longer seen, and wasn't seen leaving.")));
    }

    /// <summary>
    /// A doubt about who somebody is is no look without them. With quiet sensors one look without them would say that
    /// they have gone, and a doubted one says no such thing.
    /// </summary>
    [Test]
    public void ADoubt_NeverCountsThemAsGone()
    {
        var visit = new PlayedVisit();
        visit.See(Who(Blue));
        visit.IsQuiet = true;

        Assert.That((visit.See(Who(Red)), visit.MissesSomebody), Is.EqualTo((Otherwise, false)));
    }
}
