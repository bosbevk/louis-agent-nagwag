using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Details;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.People.Postures;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Asking;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;

namespace Nagwag.Packs.Watch.Tests.Reading.Story;

/// <summary>
/// What is made of an answer in the short form. Whatever is wrong costs itself alone: who is there, and how many,
/// always comes through.
/// </summary>
public sealed class StoryFormTests
{
    private const string Man =
        """
        {"kind":"man","match":"on_the_list","like":1,"spot":"middle","box":[412,180,655,940],
         "posture":"sitting","does":"drinks at the table","holds":"cup","clothing":"hoodie",
         "colour":"black","hat":"none","shoes":"cannot_tell","hair":"Long grey hair","face":"glasses","age":"old"}
        """;

    private const string Cat =
        """
        {"kind":"cat","name":"white cat","match":"cannot_tell","like":null,"spot":"left","box":[],
         "does":"sleeps","colour":"white","size":"small"}
        """;

    /// <summary>A whole answer about one person and a cat is read field by field.</summary>
    [Test]
    public async Task AWholeAnswer_IsRead()
    {
        var story = await ReadAsync(Answer("1", [Man], [Cat]));

        var man = story.Persons.Single();
        var cat = story.Others.Single();
        Assert.Multiple(() =>
        {
            Assert.That((story.Count, story.MayBeMore, story.CannotSee), Is.EqualTo((1, false, "his feet")));
            Assert.That((man.Seen.Word, man.Seen.Like, man.Spot, man.Posture),
                Is.EqualTo((PersonWord.Man, 1, StorySpot.Middle, PersonPosture.Sitting)));
            Assert.That((man.Does, man.Holds, man.Seen.Looks), Is.EqualTo(("drinks at the table", "cup",
                new PersonLooks(ClothingKind.Hoodie, ClothingColour.Black, HatKind.None, ShoeKind.CannotTell,
                    CarriedThing.Other))));
            Assert.That(man.Details,
                Is.EqualTo(new PersonDetails(HairKind.LongGreyHair, FaceKind.Glasses, AgeKind.Old)));
            Assert.That((cat.Kind, cat.Name, cat.Colour, cat.Size, cat.Does),
                Is.EqualTo((OtherKind.Cat, "white cat", ClothingColour.White, OtherSize.Small, "sleeps")));
        });
    }

    /// <summary>Nobody sees the face of somebody who goes away, whatever the answer calls it.</summary>
    [TestCase("walking", "walk away from camera", FaceKind.CannotTell)]
    [TestCase("leaving", "walks", FaceKind.CannotTell)]
    [TestCase("walking", "walks to the gate", FaceKind.CoveredFace)]
    public async Task WhoGoesAway_HasNoCoveredFace(string posture, string does, FaceKind face)
    {
        var masked = Man.Replace("sitting", posture, StringComparison.Ordinal)
            .Replace("drinks at the table", does, StringComparison.Ordinal)
            .Replace("glasses", "covered_face", StringComparison.Ordinal);

        var story = await ReadAsync(Answer("1", [masked], []));

        Assert.That(story.Persons.Single().Details.Face, Is.EqualTo(face));
    }

    /// <summary>
    /// A small model's sloppy answer: words round the form, numbers as texts, capitals, a word that isn't on the list
    /// and fields it forgot. Each costs itself alone.
    /// </summary>
    [Test]
    public async Task ASloppyAnswer_KeepsAllThatCanBeUsed()
    {
        var story = await ReadAsync("""
            Here is the form:
            ```json
            {"people":"1","writing_to_you":"false","persons":[{"kind":"Man","match":"On the list","like":"1",
             "spot":"in the armchair","posture":"Sitting","does":"reads","clothing":"pyjamas","colour":"BLUE"}],
             "others":[]}
            ```
            I hope this helps.
            """);

        var man = story.Persons.Single();
        Assert.Multiple(() =>
        {
            Assert.That((story.Count, man.Seen.Word, man.Seen.Like), Is.EqualTo((1, PersonWord.Man, 1)));
            Assert.That((man.Spot, man.Posture, man.Does, man.Holds),
                Is.EqualTo((StorySpot.CannotTell, PersonPosture.Sitting, "reads", (string?)null)));
            Assert.That((man.Seen.Looks.Clothing, man.Seen.Looks.Colour),
                Is.EqualTo((ClothingKind.CannotTell, ClothingColour.Blue)));
            Assert.That(man.Details, Is.EqualTo(PersonDetails.NotSeen));
            Assert.That(story.Faults, Is.EquivalentTo(new[] { FormFault.WordNotOnTheList, FormFault.PartMissing }));
            Assert.That(story.MayBeMore, Is.False, "every entry is there");
        });
    }

    /// <summary>A broken entry costs that entry, and nobody is taken for gone by such an answer.</summary>
    [TestCase("\"a man\"")]
    [TestCase("{}")]
    [TestCase("7")]
    public async Task ABrokenEntry_CostsItselfAlone(string broken)
    {
        var story = await ReadAsync(Answer("2", [broken, Man], [Cat]));

        Assert.That((story.Count, story.Persons.Count, story.Others.Count, story.MayBeMore),
            Is.EqualTo((2, 1, 1, true)));
        Assert.That(story.Faults, Does.Contain(FormFault.BrokenEntry));
    }

    /// <summary>
    /// Wherever an answer breaks off, what came through whole counts, and it says that more may be there.
    /// </summary>
    [Test]
    public async Task ACutAnswer_CountsAsFarAsItCame()
    {
        var whole = Answer("2", [Man, Man.Replace("man", "woman")], [Cat]);
        var afterTheCount = whole.IndexOf("\"writing", StringComparison.Ordinal);

        var counted = new List<int>();
        for (var length = afterTheCount; length < whole.Length - 1; length++)
        {
            var story = await ReadAsync(whole[..length], ChatFinishReason.Length);
            Assert.That((story.Count, story.MostPeople, story.MayBeMore), Is.EqualTo((2, 2, true)), whole[..length]);
            counted.Add(story.Persons.Count + story.Others.Count);
        }

        Assert.That(counted.Distinct(), Is.EqualTo(new[] { 0, 1, 2, 3 }));
    }

    /// <summary>A cat among the people is no person, and a man among the things is one.</summary>
    [Test]
    public async Task AnEntryInTheWrongList_IsWhatItSaysItIs()
    {
        var story = await ReadAsync(Answer("1", [Cat], [Man]));

        Assert.That((story.Persons.Single().Seen.Word, story.Others.Single().Kind),
            Is.EqualTo((PersonWord.Man, OtherKind.Cat)));
        Assert.That(story.Persons.Single().Seen.Like, Is.Null, "its number was one of the other list");
    }

    /// <summary>What always stands there is a thing, whatever a model calls it, so it is never told as news.</summary>
    [TestCase("vehicle", "metal fence", OtherKind.Thing)]
    [TestCase("vehicle", "Orange fence along the path", OtherKind.Thing)]
    [TestCase("other_animal", "bush", OtherKind.Thing)]
    [TestCase("vehicle", "white car by the gate", OtherKind.Vehicle)]
    [TestCase("cat", "cat on the wall", OtherKind.Cat)]
    [TestCase("dog", "", OtherKind.Dog)]
    public async Task AFixedThing_IsNoVehicle(string said, string name, OtherKind kind)
    {
        var story = await ReadAsync(Answer("0", [], [$$"""{"kind":"{{said}}","name":"{{name}}","spot":"left"}"""]));

        Assert.That(story.Others.Single().Kind, Is.EqualTo(kind));
    }

    /// <summary>Only an answer with nothing in it that can be used is refused, with a word for why.</summary>
    [TestCase("There is a man in the chair.", ReadingFailure.NotTheForm, FormFault.NoForm)]
    [TestCase("""{"persons":[]}""", ReadingFailure.NotTheForm, FormFault.NothingInIt)]
    [TestCase("""{"peop""", ReadingFailure.CutShort, FormFault.NothingInIt)]
    public void AnAnswerWithNothingInIt_IsRefusedWithAReason(string answer, ReadingFailure why, FormFault fault)
    {
        var refused = Assert.ThrowsAsync<ReadingFailedException>(() => ReadAsync(answer));

        Assert.That((refused!.Why, refused.Fault), Is.EqualTo((why, fault)));
    }

    /// <summary>
    /// A count that says nothing is never taken for nobody, whatever stands in its place. The log is told what the form
    /// held by our own names alone, and never a word the model wrote.
    /// </summary>
    [TestCase("null", "null")]
    [TestCase("\"no man\"", "string 6")]
    [TestCase("99", "number")]
    public void AFormWithNoCountAndNothingElse_StaysUnreadable_AndSaysItsShape(string count, string shape)
    {
        var answer = $$"""
            {"closeups":["thing"],"people":{{count}},"writing_to_you":false,"persons":[],"changed":"","secret":"red",
             "somebody":"cannot_tell"}
            """;

        var refused = Assert.ThrowsAsync<ReadingFailedException>(() => ReadAsync(answer));

        Assert.That((refused!.Fault, refused.Shape), Is.EqualTo((FormFault.NothingInIt,
            $"closeups array 1, what missing, people {shape}, writing_to_you false, persons array 0, " +
            "others missing, changed string 0, cannot_see missing, somebody string 11, other 1")));
    }

    /// <summary>Nobody at all is an answer, but not from a model nobody saw see anything.</summary>
    [TestCase(PictureSight.Yes, 0)]
    [TestCase(PictureSight.Untried, null)]
    public async Task Nobody_IsBelievedOfAModelThatSees(PictureSight sight, int? count)
    {
        var story = await ReadAsync(Answer("0", [], []), sight: sight);

        Assert.That(story.Count, Is.EqualTo(count));
    }

    /// <summary>
    /// Only a count that is the list's own length lets anybody be taken for gone; a longer one still says that more
    /// than one is there.
    /// </summary>
    [TestCase("1", 1, PeopleSeen.One)]
    [TestCase("2", 2, PeopleSeen.MoreThanOne)]
    [TestCase("3", 2, PeopleSeen.CannotTell)]
    [TestCase("3", 1, PeopleSeen.MoreThanOne)]
    [TestCase("null", 1, PeopleSeen.CannotTell)]
    public async Task TheCountOfALook_IsADoubtWhenTheListIsShorter(string count, int listed, PeopleSeen people)
    {
        var story = await ReadAsync(Answer(count, [.. Enumerable.Repeat(Man, listed)], []));

        Assert.That(story.ToLook().Reading.People, Is.EqualTo(people));
    }

    /// <summary>A box becomes a place on the photo, and one that can't be right costs only the place.</summary>
    [TestCase("[100,100,300,400]", true)]
    [TestCase("[100,100,300]", false)]
    [TestCase("[300,100,100,400]", false)]
    [TestCase("\"left\"", false)]
    public async Task ABox_IsAPlaceOrNone(string box, bool isPlace)
    {
        var man = Man.Replace("[412,180,655,940]", box);

        var story = await ReadAsync(Answer("1", [man], []), places: true);

        Assert.That((story.Persons.Single().Area is not null, story.Marks!.Marks.Count),
            Is.EqualTo((isPlace, isPlace ? 1 : 0)));
    }

    /// <summary>An answer with these people and others in it.</summary>
    private static string Answer(string count, string[] persons, string[] others) =>
        $$"""
          {"people":{{count}},"writing_to_you":false,"persons":[{{string.Join(',', persons)}}],
           "others":[{{string.Join(',', others)}}],"changed":"","cannot_see":"his feet"}
          """;

    /// <summary>What the reader makes of a pretend model that says this.</summary>
    private static async Task<StoryReading> ReadAsync(string answer, ChatFinishReason? because = null,
        PictureSight sight = PictureSight.Yes, bool places = false)
    {
        var limits = ReadingLimits.Default with { Places = places ? SeenLimits.Of(1568, 1568) : null };
        var reader = new PictureReader(PretendModel.Saying(answer, because), limits, TimeProvider.System, sight);
        var picture = new PictureToRead(ReadingTry.Sized(1000, 1000), null);
        return await reader.ReadStoryAsync(new StoryQuestion([new StoryPicture(picture, "14:00:00")], [], [], ""),
            StoryLimits.Default, CancellationToken.None);
    }
}
