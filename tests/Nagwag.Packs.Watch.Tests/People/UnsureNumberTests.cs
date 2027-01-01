using LouisAgent.Choices;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Looks;
using static Nagwag.Packs.Watch.Tests.People.Descriptions;

namespace Nagwag.Packs.Watch.Tests.People;

/// <summary>
/// The unsure number: somebody keeps one of before by the easier rules alone, which a reader that wavers needs, and it
/// is said to be unsure.
/// </summary>
public sealed class UnsureNumberTests
{
    /// <summary>A man of before who is read as only a person the next time keeps his number, unsurely.</summary>
    [Test]
    public void AManReadAsAPerson_KeepsHisNumberUnsurely()
    {
        var people = Remember(PersonWord.Man, Clear);

        Assert.That(See(people, PersonWord.Person, Clear), Is.EqualTo("man 1 unsure"));
    }

    /// <summary>Somebody read with one telling look is remembered, and known again by two of which one is it.</summary>
    [Test]
    public void SomebodyReadWithOneLook_IsRememberedAndKnownAgain()
    {
        var people = Remember(PersonWord.Man, Wear("hoodie cannot_tell cannot_tell cannot_tell cannot_tell"));

        var named = See(people, PersonWord.Man, Wear("hoodie black cannot_tell cannot_tell cannot_tell"));

        Assert.That(named, Is.EqualTo("man 1 unsure"));
    }

    /// <summary>A hoodie read as a shirt, and black read as grey, don't make another man of him.</summary>
    [Test]
    public void AReadingThatWavers_KeepsTheNumberUnsurely()
    {
        var people = Remember(PersonWord.Man, Wear("hoodie black cannot_tell boots cannot_tell"));

        var named = See(people, PersonWord.Man, Wear("shirt grey cannot_tell boots cannot_tell"));

        Assert.That(named, Is.EqualTo("man 1 unsure"));
    }

    /// <summary>
    /// Near garments are no difference. The colours here differ, but not so plainly that they alone make another man,
    /// so only the garment keeps it. A shirt is another top than a jacket or a coat then.
    /// </summary>
    [TestCase("hoodie", "shirt", "man 1 unsure")]
    [TestCase("hoodie", "jacket", "man 1 unsure")]
    [TestCase("hoodie", "coat", "man 1 unsure")]
    [TestCase("shirt", "jacket", "man 2")]
    [TestCase("shirt", "coat", "man 2")]
    [TestCase("jacket", "coat", "man 1 unsure")]
    [TestCase("coat", "dress", "man 2")]
    [TestCase("shirt", "overall", "man 2")]
    public void OfGarments_OnlyNearOnesAreNoDifference(string before, string now, string named)
    {
        var people = Remember(PersonWord.Man, Wear($"{before} red cannot_tell boots cannot_tell"));

        Assert.That(See(people, PersonWord.Man, Wear($"{now} pink cannot_tell boots cannot_tell")),
            Is.EqualTo(named));
    }

    /// <summary>
    /// Every two of the near colours are no difference. The garments here differ for sure, so only that keeps it.
    /// </summary>
    [TestCase("black", "grey", "man 1 unsure")]
    [TestCase("black", "blue", "man 1 unsure")]
    [TestCase("black", "brown", "man 1 unsure")]
    [TestCase("grey", "blue", "man 1 unsure")]
    [TestCase("grey", "brown", "man 1 unsure")]
    [TestCase("blue", "brown", "man 1 unsure")]
    [TestCase("black", "white", "man 2")]
    [TestCase("black", "red", "man 2")]
    [TestCase("blue", "green", "man 2")]
    public void OfColours_OnlyNearOnesAreNoDifference(string before, string now, string named)
    {
        var people = Remember(PersonWord.Man, Wear($"dress {before} cannot_tell boots cannot_tell"));

        Assert.That(See(people, PersonWord.Man, Wear($"overall {now} cannot_tell boots cannot_tell")),
            Is.EqualTo(named));
    }

    /// <summary>Near is never the same: with nothing that is the same, two near choices make another person.</summary>
    [Test]
    public void NearChoices_AreNeverTheSame()
    {
        var people = Remember(PersonWord.Man, Wear("coat black cannot_tell cannot_tell cannot_tell"));

        var named = See(people, PersonWord.Man, Wear("jacket grey cannot_tell cannot_tell cannot_tell"));

        Assert.That(named, Is.EqualTo("man 2"));
    }

    /// <summary>What the rules of before speak for stays sure, near choices in it or not.</summary>
    [Test]
    public void WhatWasSure_StaysSure()
    {
        var people = Remember(PersonWord.Man, Wear("coat black cannot_tell boots cannot_tell"));

        var named = See(people, PersonWord.Man, Wear("jacket black cannot_tell boots cannot_tell"));

        Assert.That(named, Is.EqualTo("man 1"));
    }

    /// <summary>A man, woman or child of before may be read as only a person. No other word becomes another.</summary>
    [TestCase(PersonWord.Woman, PersonWord.Person, "woman 1 unsure")]
    [TestCase(PersonWord.Child, PersonWord.Person, "child 1 unsure")]
    [TestCase(PersonWord.Woman, PersonWord.Man, "man 2")]
    [TestCase(PersonWord.Man, PersonWord.Child, "child 2")]
    public void AnotherWord_KeepsItOnlyAsAPerson(PersonWord before, PersonWord now, string named)
    {
        var people = Remember(before, Clear);

        Assert.That(See(people, now, Clear), Is.EqualTo(named));
    }

    /// <summary>The word alone never keeps it: the looks have to speak for it.</summary>
    [Test]
    public void APersonWhoLooksOtherwise_IsNew()
    {
        var people = Remember(PersonWord.Man, Clear);

        Assert.That(See(people, PersonWord.Person, Other), Is.EqualTo("person 2"));
    }

    /// <summary>One look is enough to be remembered by, and never enough in the new picture.</summary>
    [TestCase("hoodie cannot_tell cannot_tell cannot_tell cannot_tell")]
    [TestCase("dress red cannot_tell cannot_tell cannot_tell")]
    public void SomebodyOfOneLook_NeedsTwoAndTheOne(string now)
    {
        var people = Remember(PersonWord.Man, Wear("hoodie cannot_tell cannot_tell cannot_tell cannot_tell"));

        Assert.That(See(people, PersonWord.Man, Wear(now)), Is.EqualTo("man 2"));
    }

    /// <summary>
    /// Two people of one picture never share a number, when both fit the easier rules or only one of them does.
    /// </summary>
    [TestCase(PersonWord.Person, "man 1 unsure, person 2")]
    [TestCase(PersonWord.Man, "man 1 unsure, person 2")]
    public void TwoInOnePicture_NeverShareANumber(PersonWord first, string named)
    {
        var people = Remember(PersonWord.Man, Clear);
        var look = Look(new DescribedPerson(first, Clear, 1), new DescribedPerson(PersonWord.Person, Clear, 1));

        Assert.That(Tell(people.Name(look, people.List())), Is.EqualTo(named));
    }

    /// <summary>
    /// Once the person was told that he may be man 1, one who looks near enough so is no news while he stays, and is
    /// still only said to look like him. Looks that are clearly others make him unsure again.
    /// </summary>
    [TestCase(PersonWord.Man, "coat black cap boots nothing", "man 1")]
    [TestCase(PersonWord.Man, "coat black cannot_tell cannot_tell nothing", "man 1")]
    [TestCase(PersonWord.Person, "coat black cap boots nothing", "man 1")]
    [TestCase(PersonWord.Man, "coat red beanie sandals nothing", "man 1 unsure")]
    public void AfterTheDoubtWasTold_TheSameLooksAreNoNews(PersonWord now, string looks, string named)
    {
        var people = Remember(PersonWord.Man, Wear("coat cannot_tell cannot_tell cannot_tell cannot_tell"));
        var sent = people.List();
        foreach (var person in Name(people, PersonWord.Man, Wear("coat black cap boots nothing")))
            people.NoteTold(person);

        var seen = Name(people, now, Wear(looks));

        Assert.That((Tell(seen), seen.Single().IsAgain), Is.EqualTo((named, true)));
        Assert.That(people.List(), Is.EqualTo(sent), "the first looks are what is sent");
    }

    /// <summary>A man read as only a person each time is told of once too.</summary>
    [Test]
    public void AManReadAsAPersonEachTime_IsNoNewsTheSecondTime()
    {
        var people = Remember(PersonWord.Man, Clear);
        foreach (var person in Name(people, PersonWord.Person, Clear)) people.NoteTold(person);

        Assert.That(See(people, PersonWord.Person, Clear), Is.EqualTo("man 1"));
    }

    /// <summary>What the person wasn't told settles nothing, however often it is seen.</summary>
    [Test]
    public void ADoubtNobodyWasToldOf_StaysOne()
    {
        var people = Remember(PersonWord.Man, Clear);
        See(people, PersonWord.Person, Clear);

        Assert.That(See(people, PersonWord.Person, Clear), Is.EqualTo("man 1 unsure"));
    }

    /// <summary>
    /// A chat in which man 1, or whoever this word says, was seen once like this, in a visit that is over.
    /// </summary>
    private static PeopleInThisChat Remember(PersonWord word, PersonLooks looks)
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        See(people, word, looks, like: null);
        people.BeginVisit();
        return people;
    }

    /// <summary>One person in a picture, whom the reader takes for number 1 unless told otherwise.</summary>
    private static string See(PeopleInThisChat people, PersonWord word, PersonLooks looks, int? like = 1) =>
        Tell(Name(people, word, looks, like));

    /// <summary>The same, as what the chat makes of them.</summary>
    private static IReadOnlyList<SeenPerson> Name(PeopleInThisChat people, PersonWord word, PersonLooks looks,
        int? like = 1) => people.Name(Look(new DescribedPerson(word, looks, like)), people.List());

    /// <summary>Looks by the form's own words: clothing, colour, hat, shoes and what is carried.</summary>
    private static PersonLooks Wear(string looks)
    {
        var words = looks.Split(' ');
        return new PersonLooks(Of<ClothingKind>(words[0]), Of<ClothingColour>(words[1]), Of<HatKind>(words[2]),
            Of<ShoeKind>(words[3]), Of<CarriedThing>(words[4]));

        static T Of<T>(string word)
            where T : struct, Enum => Enum.GetValues<T>().Single(choice => choice.Wire() == word);
    }

    /// <summary>The names, and which of them are unsure.</summary>
    private static string Tell(IReadOnlyList<SeenPerson> seen) =>
        string.Join(", ", seen.Select(person => person.IsUnsure ? $"{person.TellName()} unsure" : person.TellName()));
}
