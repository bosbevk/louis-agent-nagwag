using Microsoft.Extensions.Time.Testing;
using Nagwag.Bench.Cli.Awake;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Naming;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Reading.First;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Looks;

namespace Nagwag.Bench.Cli.Tests.Awake;

/// <summary>What the person reads of the AI that is woken, and what it reads itself, each word for word.</summary>
public sealed class AwakeWordsTests
{
    private static readonly DateTimeOffset At = new(2027, 1, 10, 20, 0, 0, TimeSpan.Zero);

    /// <summary>Two minutes later, on a clock two hours ahead of UTC, as the person's is.</summary>
    private static readonly FakeTimeProvider Clock = MakeClock();

    /// <summary>A line is the person's time and its words, and asks only for a photo and only when it is to.</summary>
    [Test]
    public void WhatItSaid_IsTold_AndAsksOnlyWhenItIsTo()
    {
        var words = new AwakeWords(Clock);
        var news = new AwakeNews(At, "A man sits at the desk.", Why: null);
        string[] told =
        [
            words.Write(news with { Asks = true }), words.Write(news with { HasPhoto = true, Asks = true }),
            words.Write(news with { HasPhoto = true })
        ];

        Assert.That(told, Is.EqualTo((string[])
        [
            "22:00:00  A man sits at the desk.",
            "22:00:00  A man sits at the desk. Want to see it?",
            "22:00:00  A man sits at the desk."
        ]));
    }

    /// <summary>A line about a photo has the photo's time, not the time of the movement it was taken for.</summary>
    [Test]
    public void ALineAboutAPhoto_HasThePhotosTime()
    {
        var news = new AwakeNews(At, "A man sits at the desk.", Why: null, PhotoAt: At.AddSeconds(150));

        Assert.That(new AwakeWords(Clock).Write(news), Is.EqualTo("22:02:30  A man sits at the desk."));
    }

    /// <summary>Words about a photo from before the one last told of say so.</summary>
    [TestCase(false, "22:00:00  A moment earlier: A man sits at the desk.")]
    [TestCase(true, "22:00:00  A moment earlier: A man sits at the desk. Want to see it?")]
    public void WordsAboutAnOlderPhoto_SayThatTheyAreOlder(bool asks, string line)
    {
        var news = new AwakeNews(At, "A man sits at the desk.", Why: null, HasPhoto: true)
        {
            IsOlder = true,
            Asks = asks
        };

        Assert.That(new AwakeWords(Clock).Write(news), Is.EqualTo(line));
    }

    /// <summary>People the AI had no word for are told of in the program's own sentence, with the photo.</summary>
    [TestCase(PeopleSeen.One, "22:00:00  I see somebody. Want to see it?")]
    [TestCase(PeopleSeen.MoreThanOne, "22:00:00  I see more than one person. Want to see it?")]
    public void PeopleItHadNoWordFor_AreToldOfByTheProgram(PeopleSeen people, string line)
    {
        var news = new AwakeNews(At, Said: null, Why: null, HasPhoto: true, Sees: people) { Asks = true };

        Assert.That(new AwakeWords(Clock).Write(news), Is.EqualTo(line));
    }

    /// <summary>
    /// People who have a name are told of by what they wear, and one of before only as somebody who looks like them.
    /// When not all who were seen have one, or there are more than fit a line, the line says how many it sees, as ever.
    /// </summary>
    [TestCase(PeopleSeen.One, "1", "I see the man in the black coat.")]
    [TestCase(PeopleSeen.One, "1 again", "I see somebody who looks like the man in the black coat.")]
    [TestCase(PeopleSeen.One, "1 unsure", "I see somebody who looks like the man in the black coat.")]
    [TestCase(PeopleSeen.MoreThanOne, "1,2 again",
        "I see the man in the black coat and somebody who looks like another man in the black coat.")]
    [TestCase(PeopleSeen.MoreThanOne, "1,2,3",
        "I see the man in the black coat, another man in the black coat and another man in the black coat.")]
    [TestCase(PeopleSeen.MoreThanOne, "1,2,3,4", "I see more than one person.")]
    [TestCase(PeopleSeen.MoreThanOne, "1", "I see more than one person.")]
    [TestCase(PeopleSeen.One, "", "I see somebody.")]
    public void PeopleWithAName_AreToldOfByIt(PeopleSeen people, string names, string line)
    {
        var looks = new PersonLooks(ClothingKind.Coat, ClothingColour.Black, HatKind.None, ShoeKind.Boots,
            CarriedThing.Bag);
        var seen = names.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(name => name.Split(' '))
            .Select(name => new SeenPerson(int.Parse(name[0]), PersonWord.Man, looks,
                IsAgain: name is [_, "again"], IsUnsure: name is [_, "unsure"]));
        var news = new AwakeNews(At, Said: null, Why: null, HasPhoto: true, Sees: people, Names: [.. seen])
        {
            Asks = true
        };

        Assert.That(new AwakeWords(Clock).Write(news), Is.EqualTo($"22:00:00  {line} Want to see it?"));
    }

    /// <summary>
    /// Whoever has no number yet, or just got one after that, has a sentence of their own: beside the others' names,
    /// after a mere count, and after the AI's words.
    /// </summary>
    [TestCase(null, 2, "I see the man in the black coat. There's a man on the left, I can't tell yet if I've " +
                       "seen them before. I haven't seen them before.")]
    [TestCase(null, 1, "I see more than one person. There's a man on the left, I can't tell yet if I've seen " +
                       "them before. I haven't seen them before.")]
    [TestCase("A man waits", 1, "A man waits. There's a man on the left, I can't tell yet if I've seen them " +
                                "before. I haven't seen them before.")]
    public void WhoeverHasNoNumberYet_HasASentence(string? said, int others, string line)
    {
        var looks = new PersonLooks(ClothingKind.Coat, ClothingColour.Black, HatKind.None, ShoeKind.Boots,
            CarriedThing.Bag);
        var one = new SeenPerson(1, PersonWord.Man, looks, IsAgain: false);
        var waits = one with { Number = null, MayBe = "man 2 or man 3", CameUnheard = true, Where = FirstPlace.Left };
        var decided = new SeenPerson(4, PersonWord.Woman, looks, IsAgain: false) { HasWaited = true, IsNot = "man 2" };
        SeenPerson[] names = others == 2 ? [one, waits, decided] : [one, one, waits, decided];
        var doubts = said is null ? null : new Doubts([], []) { WithOwnSentence = [waits, decided] };
        var news = new AwakeNews(At, said, Why: null, Sees: PeopleSeen.MoreThanOne, Names: names, Doubts: doubts);

        Assert.That(new AwakeWords(Clock).Write(news), Is.EqualTo($"22:00:00  {line}"));
        Assert.That(waits.TellName(), Is.EqualTo("man"));
    }

    /// <summary>With nobody to name, as for a woman where only man 1 is missing, the sentences name nobody.</summary>
    [TestCase(null, null, "There's a woman, I can't tell yet if I've seen them before.")]
    [TestCase(null, FirstPlace.Right, "There's a woman on the right, I can't tell yet if I've seen them before.")]
    [TestCase(3, null, "I haven't seen them before.")]
    public void WithNobodyToName_TheSentenceNamesNobody(int? number, FirstPlace? where, string line)
    {
        var looks = new PersonLooks(ClothingKind.Coat, ClothingColour.Black, HatKind.None, ShoeKind.Boots,
            CarriedThing.Bag);
        var woman = new SeenPerson(number, PersonWord.Woman, looks, IsAgain: false)
        {
            CameUnheard = true,
            HasWaited = number is not null,
            Where = where
        };
        var news = new AwakeNews(At, Said: null, Why: null, Sees: PeopleSeen.One, Names: [woman]);

        Assert.That(new AwakeWords(Clock).Write(news), Is.EqualTo($"22:00:00  {line}"));
    }

    /// <summary>Whatever may be a person or an animal is told as just that, and is still told.</summary>
    [TestCase(null, "Somebody or an animal is there, I can't tell which.")]
    [TestCase(FirstPlace.Left, "Somebody or an animal is there on the left, I can't tell which.")]
    public void WhateverMayBeAnAnimal_IsToldAsThat(FirstPlace? where, string line)
    {
        var looks = new PersonLooks(ClothingKind.CannotTell, ClothingColour.Yellow, HatKind.None, ShoeKind.CannotTell,
            CarriedThing.Nothing);
        var one = new SeenPerson(null, PersonWord.Person, looks, IsAgain: false)
        {
            CameUnheard = true,
            MayBeAnimal = true,
            Where = where
        };
        var news = new AwakeNews(At, Said: null, Why: null, Sees: PeopleSeen.One, Names: [one]);

        Assert.That(new AwakeWords(Clock).Write(news), Is.EqualTo($"22:00:00  {line}"));
    }

    /// <summary>
    /// Whoever the AI's words name as if they are surely one of before is said to look like them, after those words, so
    /// that what can't wait stays first.
    /// </summary>
    [TestCase("Man 1 tries the door. Get up and look now.", "1",
        "The man in the black coat tries the door. Get up and look now. Looks like somebody from before.")]
    [TestCase("Man 1 and man 2 wait", "1,2", "The man in the black coat and another man in the black coat " +
        "wait. Looks like somebody from before. Looks like somebody from before.")]
    public void SomebodyOfBefore_IsSaidToLookLikeThem(string said, string numbers, string told)
    {
        var looks = new PersonLooks(ClothingKind.Coat, ClothingColour.Black, HatKind.Cap, ShoeKind.Boots,
            CarriedThing.Bag);
        var like = numbers.Split(',')
            .Select(number => new SeenPerson(int.Parse(number), PersonWord.Man, looks, IsAgain: true));
        var news = new AwakeNews(At, said, Why: null, HasPhoto: true, Doubts: new Doubts([.. like], []))
        {
            Asks = true
        };

        Assert.That(new AwakeWords(Clock).Write(news), Is.EqualTo($"22:00:00  {told} Want to see it?"));
    }

    /// <summary>
    /// Whom the AI's words leave out comes after them in one sentence, and that there are others last. Its own note
    /// of what it told has the same.
    /// </summary>
    [TestCase("", "1", false, "I also see somebody who looks like man 1.")]
    [TestCase("", "1,2", false, "I also see somebody who looks like man 1 and somebody who looks like man 2.")]
    [TestCase("3", "1", false, "Looks like man 3 again. I also see somebody who looks like man 1.")]
    [TestCase("1,2,3", "", true, "Looks like man 1 again. Looks like man 2 again. Looks like man 3 again. " +
                                 "Some others only look like people of before.")]
    public void Doubts_ComeAfterItsWords_AndInItsNote(string tooSure, string leftOut, bool hasOthers, string added)
    {
        var doubts = new Doubts(Named(tooSure), Named(leftOut), hasOthers);
        var news = new AwakeNews(At, "Get up now", Why: null, HasPhoto: true, Doubts: doubts) { Asks = true };
        var call = new WakeCall([new Moved(At, NoticingSensors.Radar)], NoticingSensors.None, IsNewVisit: false,
            CanLook: true, new ToldBefore(At, "Get up now", doubts), LastFailed: false);

        // The person reads what each wears where its own note has the number.
        var read = added.Replace("man 1", "the man in the black coat").Replace("man 2", "the man in the red coat")
            .Replace("man 3", "the man in the blue coat");
        Assert.That(new AwakeWords(Clock).Write(news), Is.EqualTo($"22:00:00  Get up now. {read} Want to see it?"));
        Assert.That(new AwakePrompt(Clock).Write(call), Does.Contain($"you told the person \"Get up now. {added}\""));

        static SeenPerson[] Named(string numbers) =>
        [
            .. numbers.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(number => new SeenPerson(
                int.Parse(number), PersonWord.Man, new PersonLooks(ClothingKind.Coat,
                    number switch
                    {
                        "1" => ClothingColour.Black,
                        "2" => ClothingColour.Red,
                        _ => ClothingColour.Blue
                    }, HatKind.Cap, ShoeKind.Boots, CarriedThing.Bag), IsAgain: false, IsUnsure: true))
        ];
    }

    /// <summary>
    /// When the person reads only a part, the program says so in words of its own, after all else of it and before the
    /// offer. What goes with it for the AI is all of it, with the same doubt about somebody of before.
    /// </summary>
    [TestCase("Man 1 waits.",
        "The man in the black coat waits. Looks like somebody from before. I saw more than this. Ask me.")]
    [TestCase("Man 1 waits at...", "The man in the black coat waits at... Looks like somebody from before. I saw " +
                                  "more than this. Ask me.")]
    public void APartOfIt_SaysThatMoreWasSeen(string said, string told)
    {
        var looks = new PersonLooks(ClothingKind.Coat, ClothingColour.Black, HatKind.Cap, ShoeKind.Boots,
            CarriedThing.Bag);
        var news = new AwakeNews(At, said, Why: null, HasPhoto: true,
            Doubts: new Doubts([new SeenPerson(1, PersonWord.Man, looks, IsAgain: true)], []),
            InFull: "Man 1 waits at the gate. A dog barks.")
        {
            Asks = true
        };

        Assert.That(new AwakeWords(Clock).Read(news), Is.EqualTo((told,
            "The man in the black coat waits at the gate. A dog barks. Looks like somebody from before.",
            $"22:00:00  {told} Want to see it?")));
        Assert.That(new AwakeWords(Clock).Write(news with { Doubts = null, HasPhoto = false }),
            Is.EqualTo($"22:00:00  {said.Replace("Man 1", "The man")} I saw more than this. Ask me."));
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
            Assert.That(told, Is.EqualTo((string[])
            [
                "22:02:00  I can't reach the Eye. Check that it's on.",
                "22:02:00  The camera was busy, so I didn't see it. Have a look yourself.",
                "22:02:00  I couldn't take a photo just now.",
                "22:02:00  No photo came. Check the camera.",
                "22:02:00  I can't look. Have a look yourself.",
                "22:02:00  I couldn't make out the photo. Have a look yourself.",
                "22:02:00  I looked, but my answer didn't come through. Have a look yourself.",
                "22:02:00  I looked, but my answer didn't come through. Have a look yourself.",
                "22:02:00  I looked, but my answer didn't come through. Have a look yourself.",
                "22:02:00  I'm too slow with this photo. Have a look yourself.",
                "22:02:00  I can see again.",
                "22:02:00  I couldn't tell what it was. Have a look yourself.",
                "22:02:00  I can't look any more: the AI's credit is used up or its limit is reached. The sensors " +
                "still notice. I try again when something moves.",
                "22:02:00  I can look again: the AI takes my photos again."
            ]));
            // What the Eye said names a tool and a state, so the person never reads it.
            const string eyeSaid = "camera_capture_frame isn't allowed while the camera is in Watching";
            Assert.That(words.Write(new AwakeNews(At, null, NoLook.Refused, eyeSaid)), Is.EqualTo(
                "22:02:00  I couldn't take a photo just now."));
        });
    }

    /// <summary>
    /// That there is still no credit is said with when it began, and with the date when that wasn't today.
    /// </summary>
    [TestCase(-50, "21:10")]
    [TestCase(-24 * 60, "9 January 22:00")]
    public void NoCreditSaidAgain_SaysSinceWhen(int minutes, string since)
    {
        var news = new AwakeNews(At, null, NoLook.NoCredit) { Since = At.AddMinutes(minutes) };

        Assert.That(new AwakeWords(Clock).Write(news), Is.EqualTo(
            $"22:02:00  I still can't look, since {since}: the AI's credit is used up or its limit is reached."));
    }

    /// <summary>A look that failed is said to be tried again only when another one follows.</summary>
    [TestCase(NoLook.AnswerNotTheForm, "22:02:00  I looked, but my answer didn't come through. I'm trying again.")]
    [TestCase(NoLook.ReaderTooSlow, "22:02:00  I'm too slow with this photo. I'm trying again.")]
    [TestCase(NoLook.NotRead, "22:02:00  I couldn't make out the photo. I'm trying again.")]
    [TestCase(NoLook.NoPhoto, "22:02:00  No photo came. Check the camera.")]
    public void ALookThatIsTriedAgain_SaysSo(NoLook why, string line) =>
        Assert.That(new AwakeWords(Clock).Write(new AwakeNews(At, null, why) { TriesAgain = true }),
            Is.EqualTo(line));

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

    /// <summary>
    /// A look of the program's own is last, as the pack wrote it, and the notes call whoever is in its scene by the id.
    /// </summary>
    [Test]
    public void ItsMessage_EndsWithTheProgramsOwnLook()
    {
        var call = new WakeCall([], NoticingSensors.None, IsNewVisit: true, CanLook: true,
            new ToldBefore(At, "Man 1 waits."), LastFailed: true)
        {
            Looked = "\nThe scene.",
            Names = new SceneNames([new SceneName("P1", "man 1", IsTheirsAlone: true)])
        };

        Assert.That(new AwakePrompt(Clock).Write(call), Does.Contain("you told the person \"P1 waits.\"")
            .And.EndsWith("so it is no news.\n\nThe scene."));
    }

    /// <summary>What happened is told as the pack put it, with the time of its photo.</summary>
    [Test]
    public void WhatHappened_IsToldInTheProgramsWords()
    {
        var news = new AwakeNews(At, Said: null, Why: null, HasPhoto: true)
        {
            Steps = "Man 1 has left.",
            Asks = true
        };

        Assert.That(new AwakeWords(Clock).Write(news), Is.EqualTo("22:00:00  The man has left. Want to see it?"));
    }

    /// <summary>A clock whose person lives two hours ahead of UTC.</summary>
    private static FakeTimeProvider MakeClock()
    {
        var clock = new FakeTimeProvider(At.AddMinutes(2));
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("ours", TimeSpan.FromHours(2), "ours", "ours"));
        return clock;
    }
}
