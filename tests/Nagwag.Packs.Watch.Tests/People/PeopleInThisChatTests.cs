using LouisAgent.Choices;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Looks;
using static Nagwag.Packs.Watch.Tests.People.Descriptions;

namespace Nagwag.Packs.Watch.Tests.People;

/// <summary>
/// Who gets which number from one visit to the next: one count over the whole chat, never a number twice, and somebody
/// of before keeps theirs only when their looks speak for it.
/// </summary>
public sealed class PeopleInThisChatTests
{
    /// <summary>The count runs on from picture to picture, from left to right, whatever they are called.</summary>
    [Test]
    public void EverybodyNew_GetsTheNextNumber()
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);

        var first = Name(people, Look(Man(), new DescribedPerson(PersonWord.Woman, Other, null)));
        var second = Name(people, Look(new DescribedPerson(PersonWord.Child, Clear, null),
            new DescribedPerson(PersonWord.Person, Other, null) { IsSomebodyElse = true }));

        Assert.That((first, second), Is.EqualTo(("man 1, woman 2", "child 3, person 4")));
    }

    /// <summary>With nothing against it, somebody who looks like man 1 keeps that number.</summary>
    [Test]
    public void SomebodyWhoLooksLikeOneOfBefore_KeepsTheirNumber()
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        Name(people, Look(Man()));

        Assert.That(Name(people, Look(Man(like: 1))), Is.EqualTo("man 1 again"));
    }

    /// <summary>
    /// A number that wasn't on the list the reader was sent says nothing. He looks like man 1 all the same, so he keeps
    /// that number, unsurely.
    /// </summary>
    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(2)]
    public void ANumberThatIsNotOnTheList_IsOnlyADoubt(int number)
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        Name(people, Look(Man()));
        people.BeginVisit();

        var seen = people.Name(Look(Man(number)), people.List());

        Assert.That((Tell(seen), seen[0].IsUnsure), Is.EqualTo(("man 1 again", true)));
    }

    /// <summary>The number exists by now, but the list went out before that, so the reader can't mean it.</summary>
    [Test]
    public void ANumberGivenAfterTheListWasSent_IsOnlyADoubt()
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        var sent = people.List();
        Name(people, Look(Man()));
        people.BeginVisit();

        var seen = people.Name(Look(Man(like: 1)), sent);

        Assert.That((Tell(seen), seen[0].IsUnsure), Is.EqualTo(("man 1 again", true)));
    }

    /// <summary>They were on the list, and were forgotten while the picture was read.</summary>
    [Test]
    public void SomebodyForgottenMeanwhile_MakesThemNew()
    {
        var people = new PeopleInThisChat(new PeopleLimits(Most: 5));
        Name(people, Look(Man()));
        var sent = people.List();
        Name(people, Look([.. Enumerable.Repeat(new DescribedPerson(PersonWord.Man, Other, null), 5)]));
        people.BeginVisit();

        Assert.That(Tell(people.Name(Look(Man(like: 1)), sent)), Is.EqualTo("man 7"));
    }

    /// <summary>Two people of one picture can't both be man 1, so one of them is, unsurely. The other is new.</summary>
    [Test]
    public void TwoWhoLookLikeTheSameOne_ShareNoNumber()
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        Name(people, Look(Man()));
        people.BeginVisit();

        var seen = people.Name(Look(Man(like: 1), Man(like: 1)), people.List());

        Assert.That((Tell(seen), seen[0].IsUnsure), Is.EqualTo(("man 1 again, man 2", true)));
    }

    /// <summary>
    /// They have to be called the same. A person who turns out to be a man keeps the number, and the name with it.
    /// </summary>
    [TestCase(PersonWord.Man, PersonWord.Woman, "woman 2")]
    [TestCase(PersonWord.Child, PersonWord.Man, "man 2")]
    [TestCase(PersonWord.Person, PersonWord.Man, "person 1 again")]
    [TestCase(PersonWord.Person, PersonWord.Person, "person 1 again")]
    public void AnotherWord_MakesThemNew(PersonWord before, PersonWord now, string named)
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        Name(people, Look(new DescribedPerson(before, Clear, null)));

        Assert.That(Name(people, Look(new DescribedPerson(now, Clear, 1))), Is.EqualTo(named));
    }

    /// <summary>
    /// In a picture with writing meant for the reader, no number and no "somebody else" of its is believed. Man 1 keeps
    /// his number by his looks, unsurely.
    /// </summary>
    [TestCase(1, false)]
    [TestCase(2, false)]
    [TestCase(null, true)]
    public void WritingToTheReader_LeavesADoubt(int? like, bool isSomebodyElse)
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        Name(people, Look(Man(), new DescribedPerson(PersonWord.Man, Other, null)));
        people.BeginVisit();
        var look = Look(Man(like) with { IsSomebodyElse = isSomebodyElse });

        var seen = people.Name(look with { Reading = look.Reading with { WritingToYou = true } }, people.List());

        Assert.That((Tell(seen), seen[0].IsUnsure), Is.EqualTo(("man 1 again", true)));
    }

    /// <summary>With no choice known somebody has a number, and can't be known again by it.</summary>
    [Test]
    public void NothingToGoBy_IsNumberedAndNotRemembered()
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);

        var named = Name(people, Look(new DescribedPerson(PersonWord.Man, Unknown, null)));

        Assert.That((named, people.List().Count), Is.EqualTo(("man 1", 0)));
        Assert.That(Name(people, Look(Man())), Is.EqualTo("man 2"), "the number is used all the same");
    }

    /// <summary>No hat, nothing in the hands and "other" fit almost anybody, so nobody is known by them.</summary>
    [Test]
    public void ChoicesThatFitAlmostAnybody_AreNoneToGoBy()
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        var looks = new PersonLooks(ClothingKind.Other, ClothingColour.CannotTell, HatKind.None, ShoeKind.CannotTell,
            CarriedThing.Nothing);

        Name(people, Look(new DescribedPerson(PersonWord.Man, looks, null)));

        Assert.That(people.List(), Is.Empty);
    }

    /// <summary>
    /// Man 1 has a black coat, a cap, boots and a bag. Somebody keeps his number when at least two of their looks say
    /// something, one of those is the same, and no more differ than are the same. What a person puts on, takes off or
    /// puts down says nothing against them.
    /// </summary>
    [TestCase("coat black none cannot_tell nothing", "man 1 again")]
    [TestCase("coat red cannot_tell cannot_tell cannot_tell", "man 1 again")]
    [TestCase("coat black other sandals nothing", "man 1 again")]
    [TestCase("cannot_tell cannot_tell cannot_tell cannot_tell cannot_tell", "man 2")]
    [TestCase("coat cannot_tell cannot_tell cannot_tell cannot_tell", "man 2")]
    [TestCase("coat cannot_tell none cannot_tell nothing", "man 2")]
    [TestCase("other black other cannot_tell cannot_tell", "man 2")]
    [TestCase("jacket red cannot_tell cannot_tell cannot_tell", "man 2")]
    [TestCase("coat red beanie cannot_tell cannot_tell", "man 2")]
    [TestCase("other black cannot_tell sandals cannot_tell", "man 2")]
    public void TheirLooks_HaveToSpeakForIt(string looks, string named)
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        Name(people, Look(Man()));

        Assert.That(Name(people, Look(new DescribedPerson(PersonWord.Man, Wear(looks), 1))), Is.EqualTo(named));
    }

    /// <summary>Two dark shapes with nothing known of them aren't the same person.</summary>
    [Test]
    public void TwoOfWhomNothingIsKnown_AreTwo()
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        Name(people, Look(new DescribedPerson(PersonWord.Person, Clear, null)));

        Assert.That(Name(people, Look(new DescribedPerson(PersonWord.Person, Unknown, 1))), Is.EqualTo("person 2"));
    }

    /// <summary>Whose name nobody read yet isn't said to be of before, and keeps the number all the same.</summary>
    [Test]
    public void ANameNobodyRead_IsNotOneOfBefore()
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        people.Name(Look(Man()), []);

        var untold = people.Name(Look(Man(like: 1)), people.List());
        people.NoteTold(untold[0]);
        var told = people.Name(Look(Man(like: 1)), people.List());

        Assert.That((Tell(untold), Tell(told)), Is.EqualTo(("man 1", "man 1 again")));
    }

    /// <summary>A picture that shows them otherwise doesn't change what they are remembered by.</summary>
    [Test]
    public void TheFirstDescription_Stays()
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        Name(people, Look(Man()));

        var named = Name(people, Look(new DescribedPerson(PersonWord.Man, Clear with { Shoes = ShoeKind.Sandals }, 1)));

        Assert.That(named, Is.EqualTo("man 1 again"));
        Assert.That(people.List(), Is.EqualTo(new[] { new ListedPerson(1, PersonWord.Man, Clear) }));
    }

    /// <summary>
    /// Past the most, whoever wasn't seen for longest is forgotten, and who was seen again just now isn't. Their
    /// numbers are never given again.
    /// </summary>
    [Test]
    public void PastTheMost_TheOneNotSeenForLongestIsForgotten()
    {
        var people = new PeopleInThisChat(new PeopleLimits(Most: 5));
        Name(people, Look(Man(), Man(), Man(), Man(), Man()));

        // One new, and to their right the first of all again.
        var named = Name(people, Look(Man() with { IsSomebodyElse = true }, Man(like: 1)));

        Assert.Multiple(() =>
        {
            Assert.That(named, Is.EqualTo("man 6, man 1 again"));
            Assert.That(people.List().Select(person => person.Number), Is.EqualTo(new[] { 1, 3, 4, 5, 6 }));
            Assert.That(Name(people, Look(Man(like: 2))), Is.EqualTo("man 3 again"), "one of those who look like him");
            Assert.That(people.HasGiven(PersonWord.Man, 2), Is.True, "the name was given, and stays known as that");
        });
    }

    /// <summary>What a log could write of any of it holds no looks, no word and no number.</summary>
    [Test]
    public void NothingOfAnybody_IsInAToString()
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        var look = Look(Man(like: 73));
        var sent = new ListedPerson(73, PersonWord.Man, Clear);
        var seen = people.Name(look, [sent]);

        string[] written = [$"{look}", $"{look.Persons[0]}", $"{Clear}", $"{sent}", $"{seen[0]}", $"{people}"];

        Assert.That(string.Join('|', written), Is.EqualTo(
            "LookReading, 1 listed|DescribedPerson|PersonLooks|ListedPerson|SeenPerson|" +
            "Nagwag.Packs.Watch.People.PeopleInThisChat"));
    }

    /// <summary>
    /// Names those in this picture, the first of another visit, whose reader was sent the list as it is, and tells the
    /// person.
    /// </summary>
    private static string Name(PeopleInThisChat people, LookReading look)
    {
        people.BeginVisit();
        var seen = people.Name(look, people.List());
        foreach (var person in seen) people.NoteTold(person);
        return Tell(seen);
    }

    /// <summary>Looks by the form's own words: clothing, colour, hat, shoes and what is carried.</summary>
    private static PersonLooks Wear(string looks)
    {
        var words = looks.Split(' ');
        return new PersonLooks(Of<ClothingKind>(words[0]), Of<ClothingColour>(words[1]), Of<HatKind>(words[2]),
            Of<ShoeKind>(words[3]), Of<CarriedThing>(words[4]));

        static T Of<T>(string word)
            where T : struct, Enum => Enum.GetValues<T>().Single(choice => choice.Wire() == word);
    }

    /// <summary>The names, and who only looks like one of before.</summary>
    private static string Tell(IReadOnlyList<SeenPerson> seen) =>
        string.Join(", ", seen.Select(person => person.IsAgain ? $"{person.TellName()} again" : person.TellName()));
}
