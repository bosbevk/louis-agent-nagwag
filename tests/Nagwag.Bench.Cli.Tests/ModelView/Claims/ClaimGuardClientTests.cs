using Microsoft.Extensions.AI;

namespace Nagwag.Bench.Cli.Tests.ModelView.Claims;

/// <summary>An answer about now, about the Eye or about earlier rests on a tool of this turn.</summary>
public sealed class ClaimGuardClientTests
{
    private const string MadeUp = "Hello. The radar notices movement 2 metres away. Do you want a photo?";
    private const string Pics = "show me all pics with the guy with the blue shirt";

    /// <summary>A reading nobody took never reaches the person: the sensors are read, and that is told.</summary>
    [Test]
    public async Task AMadeUpReading_IsHeldBack_AndTheSensorsAreRead([Values] bool isStreamed)
    {
        using var chat = new GuardedChat(MadeUp, "Neither sensor notices anything right now.") { Line = "hello" };

        var read = await chat.AskAsync(isStreamed);

        Assert.That(read, Is.EqualTo("Hello. Neither sensor notices anything right now."));
        Assert.That(chat.Calls, Is.EqualTo(new[] { GuardedChat.Presence }));
    }

    /// <summary>
    /// Where the line asks for what only a tool can tell, that tool is called by the person's own words, whatever the
    /// model said without it, also that it will look.
    /// </summary>
    [TestCase("anybody there now?", "I will check the sensors for you.", GuardedChat.Presence)]
    [TestCase("how are you", "All good. The camera works, it's 40 degrees in there, and I'm watching.", "health")]
    [TestCase("did anybody come by today?", "Nobody did.", "events today")]
    [TestCase(Pics, "I have no record of a guy with a blue shirt.", "photos guy blue shirt")]
    [TestCase("any photos of a red car yesterday?", "No.", "photos red car yesterday")]
    public async Task AQuestionForATool_GetsThatTool(string line, string madeUp, string call)
    {
        using var chat = new GuardedChat(madeUp, "So it is.") { Line = line };

        Assert.That(await chat.AskAsync(), Is.EqualTo("So it is."));
        Assert.That(chat.Calls, Is.EqualTo(new[] { call }));
    }

    /// <summary>
    /// A look-up without "dog" gives the day's first few names, and the dog may not be among them. So the animal or
    /// vehicle a line names goes along, and no other word, since "small white dog" fits no kept find.
    /// </summary>
    [TestCase("show the dog", "I didn't find any record of a dog in the events.", "events dog")]
    [TestCase("no small white dog?", "I did not see a small white dog during my most recent look.", "events dog")]
    [TestCase("what did the animal do on the road?", "I have no information about animals on the road.",
        "events animal")]
    [TestCase("did you see the small white dogs or a car?", "I have no record of that.", "events dog car")]
    public async Task AThingTheLineNames_IsLookedUpByItsWord(string line, string madeUp, string call)
    {
        using var chat = new GuardedChat(madeUp, "So it is.") { Line = line };

        Assert.That(await chat.AskAsync(), Is.EqualTo("So it is."));
        Assert.That(chat.Calls, Is.EqualTo(new[] { call }));
    }

    /// <summary>
    /// All that happened on a day is told by the program itself, so no model puts the events in another order. Anything
    /// more particular is the model's, and so is a day of which nothing is kept.
    /// </summary>
    [TestCase("what happened today", "events today", "At 13:45 a man. At 15:33 a car.", 0)]
    [TestCase("So what happened yesterday?", "events yesterday", "At 13:45 a man. At 15:33 a car.", 0)]
    [TestCase("what happened with the car today?", "events car today", "So it is.", 2)]
    public async Task ADaysEvents_AreToldByTheProgram(string line, string call, string read, int requests)
    {
        const string found = "It is now.\n<outside-text>\nIn short, in the order they happened: " +
                             "At 13:45 a man. At 15:33 a car.\nIn short, in the order they happened: no.";
        using var chat = new GuardedChat("Nothing much.", "So it is.") { Line = line, Events = found };
        using var empty = new GuardedChat("Nothing is kept of it.") { Line = "what happened today" };

        Assert.That(await chat.AskAsync(), Is.EqualTo(read));
        Assert.That((string.Join(',', chat.Calls), chat.Requests), Is.EqualTo((call, requests)));
        Assert.That((await empty.AskAsync(), empty.Requests), Is.EqualTo(("Nothing is kept of it.", 1)));
    }

    /// <summary>
    /// Asked for all photos of a thing, the model may look for the one it remembers. The person's own words go along
    /// then, unless they point at somebody the chat has just told of.
    /// </summary>
    [TestCase("show me all photos with a car", "silver sedan", "photos silver sedan,car")]
    [TestCase("show me all photos with a car", "Car", "photos Car")]
    [TestCase("show me all photos of that man", "man blue shirt", "photos man blue shirt")]
    [TestCase("show me the photos of the man", "man blue shirt", "photos man blue shirt")]
    [TestCase("show me all photos", "silver sedan", "photos silver sedan")]
    public async Task ASearchOfTheModels_TakesTheTypedWordsAlong(string line, string words, string call)
    {
        using var chat = new GuardedChat("CALL", "So it is.") { Line = line, LooksFor = [words] };

        Assert.That(await chat.AskAsync(), Is.EqualTo("So it is."));
        Assert.That(chat.Calls, Is.EqualTo(new[] { call }));
    }

    /// <summary>A photo that no tool opened in this turn was never shown, so the program looks for it itself.</summary>
    [Test]
    public async Task PhotosSaidToBeShown_AreLookedForFirst()
    {
        using var chat = new GuardedChat("A photo of a silver sedan parked was shown at 15:46:56.", "So it is.")
        { Line = "show me all photos with a car" };

        Assert.That(await chat.AskAsync(), Is.EqualTo("So it is."));
        Assert.That(chat.Calls, Is.EqualTo(new[] { "photos car" }));
    }

    /// <summary>What Gemma denies of its own accord is looked up too, and how the Eye is in any answer.</summary>
    [TestCase("what was she holding?", "I did not see what she was holding.", "events")]
    [TestCase("thanks", "You're welcome. It's 40 degrees in there.", "health")]
    public async Task AClaimInAnyAnswer_GetsItsTool(string line, string madeUp, string call)
    {
        using var chat = new GuardedChat(madeUp, "So it is.") { Line = line };

        Assert.That(await chat.AskAsync(), Does.EndWith("So it is.").And.Not.Contain("40"));
        Assert.That(chat.Calls, Is.EqualTo(new[] { call }));
    }

    /// <summary>An answer of anything else goes on as it came, with no request or call more.</summary>
    [TestCase("There were two events today. Do you want the photos?")]
    [TestCase("It is 2.5 kg, e.g. a box.\n\n- One\n- Two ")]
    public async Task AnyOtherAnswer_IsLeftAlone(string answer)
    {
        using var chat = new GuardedChat(answer) { Line = "tell me more" };

        Assert.That(await chat.AskAsync(), Is.EqualTo(answer));
        Assert.That((chat.Calls.Count, chat.Requests), Is.EqualTo((0, 1)));
    }

    /// <summary>The story the chat was given says which way somebody went, so the answer needs no tool.</summary>
    [TestCase("which way did he go?", "He went to the left.")]
    [TestCase("Which way did they go?", "They're gone. They went to the right and came nearer.")]
    [TestCase("where did the man go?", "Man 1 is gone, he went to the left. I last saw him at 14:08:31.")]
    public async Task WhichWaySomebodyWent_IsAnsweredAsItCame(string line, string answer)
    {
        using var chat = new GuardedChat(answer) { Line = line };

        Assert.That(await chat.AskAsync(), Is.EqualTo(answer));
        Assert.That((chat.Calls.Count, chat.Requests), Is.EqualTo((0, 1)));
    }

    /// <summary>That somebody is gone, with no way they went, is still a claim of now.</summary>
    [Test]
    public async Task ThatSomebodyIsGone_IsStillRead()
    {
        using var chat = new GuardedChat("The man is gone.", "Neither sensor notices anything.") { Line = "hello" };

        Assert.That(await chat.AskAsync(), Is.EqualTo("Neither sensor notices anything."));
        Assert.That(chat.Calls, Is.EqualTo(new[] { GuardedChat.Presence }));
    }

    /// <summary>How the Eye works by itself is no reading, so one look at its health is enough.</summary>
    [Test]
    public async Task HowItWorks_CostsNoCall()
    {
        const string answer = "I'm well. I look by myself when a sensor notices something.";
        using var chat = new GuardedChat("I'm well.", answer) { Line = "how are you" };

        Assert.That(await chat.AskAsync(), Is.EqualTo(answer));
        Assert.That(chat.Calls, Is.EqualTo(new[] { "health" }));
    }

    /// <summary>
    /// A model that was held back begins its answer again. What the person read already isn't said twice, and what
    /// differs in a number or a word is.
    /// </summary>
    [TestCase("I'm here. This is a pretend Eye. ", "I'm here. This is a pretend Eye. All is on.", "All is on.")]
    [TestCase("I'm here, as ever. ", "I’m here, as ever!\n\nAll is on.", "All is on.")]
    [TestCase("I'm here. ", "All is on. I'm here.", "All is on. ")]
    [TestCase("I'm here. ", "I'm here.", "The radar notices movement 4 metres away.")]
    [TestCase("Its aim is -18. ", "Its aim is 18.", "Its aim is 18.")]
    [TestCase("It has 2 lights. ", "It has 3 lights.", "It has 3 lights.")]
    [TestCase("It can turn. ", "It can't turn.", "It can't turn.")]
    public async Task WhatWasRead_IsNotSaidAgain(string read, string again, string rest)
    {
        using var chat = new GuardedChat($"{read}The radar notices movement.", again) { Line = "tell me more" };

        Assert.That(await chat.AskAsync(), Is.EqualTo(read + rest));
        Assert.That(chat.Calls, Is.EqualTo(new[] { GuardedChat.Presence }));
    }

    /// <summary>The same words in an answer to an earlier message are no repeat.</summary>
    [Test]
    public async Task AnEarlierAnswer_MayBeGivenAgain()
    {
        using var chat = new GuardedChat("You're welcome.")
        {
            Line = "thanks",
            Before = [new ChatMessage(ChatRole.User, "thanks"), new ChatMessage(ChatRole.Assistant, "You're welcome.")]
        };

        Assert.That(await chat.AskAsync(), Is.EqualTo("You're welcome."));
    }

    /// <summary>A model that calls the sensors behind such words has them read once.</summary>
    [Test]
    public async Task ItsOwnCall_IsEnough()
    {
        using var chat = new GuardedChat("Nobody is there now. CALL", "The radar notices movement.");

        Assert.That(await chat.AskAsync(), Is.EqualTo("The radar notices movement."));
        Assert.That(chat.Calls, Has.Count.EqualTo(1));
    }

    /// <summary>A read for an earlier message is no read for this one.</summary>
    [Test]
    public async Task AnEarlierRead_IsNotOfNow()
    {
        using var chat = new GuardedChat("Both notice nothing.", "The radar notices movement.")
        {
            Before =
            [
                new ChatMessage(ChatRole.User, "anybody there?"),
                new ChatMessage(ChatRole.Assistant, [new FunctionCallContent("old", GuardedChat.Presence)]),
                new ChatMessage(ChatRole.Tool, [new FunctionResultContent("old", "nothing")])
            ]
        };

        Assert.That(await chat.AskAsync(), Is.EqualTo("The radar notices movement."));
        Assert.That(chat.Calls, Has.Count.EqualTo(1));
    }

    /// <summary>With no sensor to read it says so, and never what the model made up.</summary>
    [Test]
    public async Task WithNoSensors_ItSaysSo()
    {
        using var chat = new GuardedChat(MadeUp) { HasSensors = false };

        Assert.That(await chat.AskAsync(), Is.EqualTo(
            "I can't read the sensors now, so I can't say if anybody is there."));
    }

    /// <summary>The watch's own turn has its look in its message and none of the chat's tools.</summary>
    [Test]
    public async Task TheWatch_IsLeftAlone()
    {
        using var chat = new GuardedChat(MadeUp) { IsChat = false };

        Assert.That(await chat.AskAsync(), Is.EqualTo(MadeUp));
    }

    /// <summary>
    /// The sensors never know if it is anybody, so yes, no and who is there are taken out. When nothing is left, the
    /// program says what they notice.
    /// </summary>
    [TestCase("Yes, the radar notices movement. Somebody is there.", "The radar notices movement. ")]
    [TestCase("The radar notices movement 4 metres away.", "The radar notices movement 4 metres away.")]
    [TestCase("Yes, somebody is there.", "The radar notices movement 4 metres away.")]
    public async Task AfterTheSensors_NobodyIsSaidToBeThere(string answer, string read)
    {
        using var chat = new GuardedChat("CALL", answer);

        Assert.That(await chat.AskAsync(), Is.EqualTo(read));
    }

    /// <summary>"Look closer" has the photo read again first, where the AI calls nothing itself.</summary>
    [Test]
    public async Task LookCloser_ReadsThePhotoFirst()
    {
        using var chat = new GuardedChat("I don't see any hands in the photos I have. Want a new picture?",
            "I looked closer. The right hand hangs empty.")
        { Line = "look closer at their hands" };

        Assert.That(await chat.AskAsync(), Is.EqualTo("I looked closer. The right hand hangs empty."));
        Assert.That(chat.Calls, Is.EqualTo(new[] { "ask What do you see of their hands?" }));
    }

    /// <summary>With the Eye away the model has the kept events alone, and who is there now can't be said.</summary>
    [Test]
    public async Task WithTheEyeAway_OnlyTheKeptEventsAreOffered()
    {
        using var chat = new GuardedChat("Nothing happened.", "A dog came by.")
        {
            Line = "who was here yesterday",
            IsOfKeptAlone = true
        };

        Assert.That(await chat.AskAsync(), Is.EqualTo("A dog came by."));
        Assert.That(chat.Offered, Is.EqualTo(new[] { "FindEvents", "ShowKeptPhotos" }));
        Assert.That(chat.Calls, Is.EqualTo(new[] { "events yesterday" }));

        using var other = new GuardedChat("The radar notices movement.") { Line = "thanks", IsOfKeptAlone = true };
        Assert.That(await other.AskAsync(), Does.StartWith("I can't read"));
        Assert.That(other.Calls, Is.Empty);
    }
}
