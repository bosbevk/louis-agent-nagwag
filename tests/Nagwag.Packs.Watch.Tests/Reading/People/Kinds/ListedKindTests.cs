using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Marks.Scales;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;

namespace Nagwag.Packs.Watch.Tests.Reading.People.Kinds;

/// <summary>
/// A person or an animal, which the reader says first of everybody on its list. An animal gets no person's number, and
/// whatever may be a person is somebody.
/// </summary>
public sealed class ListedKindTests
{
    private const string Nothing =
        """{"clothing":"cannot_tell","colour":"yellow","hat":"none","shoes":"cannot_tell","carries":"nothing"}""";

    private const string Clothes =
        """{"clothing":"jacket","colour":"green","hat":"cap","shoes":"boots","carries":"nothing"}""";

    private static readonly string Him = Entry("person", "man", Clothes, "100,300,300,900");
    private static readonly string Her = Entry("person", "woman", Clothes, "700,200,900,950");
    private static readonly string ADog = Entry("dog", "person", Nothing, "450,400,600,900");

    /// <summary>
    /// An animal among the people is no person: it has a box and a word of its own, and the others keep their places.
    /// </summary>
    [Test]
    public async Task AnAnimal_IsNobody_AndHasItsOwnWord()
    {
        var look = await ReadAsync("more_than_one", $"{Her},{ADog},{Him}");

        var marks = look.Marks!.Marks;
        Assert.Multiple(() =>
        {
            Assert.That(look.Persons.Select(person => person.Word),
                Is.EqualTo(new[] { PersonWord.Woman, PersonWord.Man }));
            Assert.That(marks.Select(mark => (mark.Kind, mark.Name, mark.PersonAt)), Is.EqualTo(
                new[] { (MarkKind.Woman, "", 0), (MarkKind.Man, "", 1), (MarkKind.Animal, "dog", (int?)null) }));
            Assert.That(marks[1].Area.Left, Is.EqualTo(0.1).Within(0.001));
        });
    }

    /// <summary>A dog that the reader also puts among the things has one box.</summary>
    [Test]
    public async Task AnAnimalListedTwice_HasOneBox()
    {
        const string thing = """
            {"kind":"animal","name":"big dog","why":"she holds it","left":440,"top":420,"right":600,"bottom":900}
            """;

        var look = await ReadAsync("one", $"{Her},{ADog}", thing);

        Assert.That(look.Marks!.Marks.Select(mark => mark.Name), Is.EqualTo(new[] { "", "big dog" }));
    }

    /// <summary>
    /// A doubt never makes somebody an animal: when the reader can't tell or says something else, when it also calls
    /// it a man or gives it clothes, and when writing in the picture may have told it so.
    /// </summary>
    [TestCase("cannot_tell", "man", Nothing)]
    [TestCase("bear", "person", Nothing)]
    [TestCase("dog", "man", Nothing)]
    [TestCase("other_animal", "person", Clothes)]
    [TestCase("dog", "person", Nothing, true)]
    public async Task WhateverMayBeAPerson_IsSomebody(string kind, string word, string looks, bool hasWriting = false)
    {
        var look = await ReadAsync("none", Entry(kind, word, looks, "450,400,600,900"), hasWriting: hasWriting);

        Assert.That((look.MostPeople, look.Persons.Single().IsUnclear, look.Persons.Single().Word,
            look.Marks!.Marks.Single().Kind), Is.EqualTo((PeopleSeen.One, true, PersonWord.Person, MarkKind.Person)));
    }

    /// <summary>
    /// Such a one has no number and takes nobody's: man 1, who isn't seen beside it, hasn't gone and is man 1 in the
    /// next photo. The person hears of it once while it stays.
    /// </summary>
    [Test]
    public async Task WhateverMayBeAnAnimal_HasNoNumber()
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        people.Name(await ReadAsync("one", Him), []);
        var unclear = await ReadAsync("one", Entry("cannot_tell", "man", Clothes, "100,300,300,900"));

        var seen = people.Name(unclear, people.List()).Single();
        people.NoteTold(seen);
        var again = people.Name(unclear, people.List()).Single();
        var after = people.Name(await ReadAsync("one", Him), people.List()).Single();

        Assert.That((seen.Number, seen.MayBeAnimal, seen.HasUntoldSentence, again.HasUntoldSentence),
            Is.EqualTo(((int?)null, true, true, false)));
        Assert.That((seen.TellName(), after.TellName()), Is.EqualTo(("person or animal", "man 1")));
    }

    /// <summary>An entry with no kind is a person, and an animal that is written wrong costs nobody anything.</summary>
    [Test]
    public async Task AWrongAnimal_CostsNobody()
    {
        var withNoKind = Him.Replace("\"kind\":\"person\",", "");

        var look = await ReadAsync("one", $$"""{{withNoKind}},{"kind":"dog","word":"dog"}""");

        Assert.That((look.Persons.Single().Word, look.Persons.Single().IsUnclear), Is.EqualTo((PersonWord.Man, false)));
    }

    /// <summary>One entry of the list, with its place in thousandths.</summary>
    private static string Entry(string kind, string word, string looks, string place)
    {
        var edges = place.Split(',');
        return $$"""
                 {"kind":"{{kind}}","word":"{{word}}","looks":{{looks}},"left":{{edges[0]}},"top":{{edges[1]}},
                 "right":{{edges[2]}},"bottom":{{edges[3]}}}
                 """;
    }

    /// <summary>A photo with this count, this list and these things, held against no list.</summary>
    private static Task<LookReading> ReadAsync(string people, string persons, string marks = "",
        bool hasWriting = false)
    {
        var model = PretendModel.Saying(
            $$"""
              {"seen":[{"what":"A yard.","pictures":[1]}],"cannot_tell":[],"people":"{{people}}",
              "writing_to_you":{{(hasWriting ? "true" : "false")}},"persons":[{{persons}}],"marks":[{{marks}}]}
              """);
        var limits = ReadingLimits.Default with { Places = new Thousandths() };
        return new PictureReader(model, limits, TimeProvider.System).ReadLookAsync(
            new PictureToRead(ReadingTry.Sized(1000, 1000), Strip: null), [], CancellationToken.None);
    }
}
