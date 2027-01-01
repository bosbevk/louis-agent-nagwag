using Nagwag.Bench.Cli.Listening;
using Nagwag.Packs.Watch.Movements.Waking.Told;

namespace Nagwag.Bench.Cli.Tests.ModelView.Claims.Words;

/// <summary>"Anybody there now?" a moment after the watch's photo showed somebody: that photo is the answer.</summary>
public sealed class SeenNowTests
{
    private const string Seen = "The one in the blue shirt was there at 11:49:49, in the middle.";
    private const string LastSeen = "I last saw the person in the blue shirt at 11:49.";

    /// <summary>The AI may say so with no sensor read, and the program says it where the AI doesn't.</summary>
    [TestCase($"Yes. {Seen}", $"Yes. {Seen}")]
    [TestCase("Yes, somebody is there now: I saw them at 11:49:49.",
        "Yes, somebody is there now: I saw them at 11:49:49.")]
    [TestCase("Yes, somebody is there. Want a photo?", $"Yes, somebody is there. {Seen} Want a photo?")]
    [TestCase("No, nobody is there now.", $"Yes. {Seen}")]
    [TestCase("No. I don't see anybody.", $"Yes. {Seen}")]
    public async Task ThePhoto_IsTheAnswer(string answer, string read)
    {
        using var chat = Ask(answer);

        Assert.That(await chat.AskAsync(), Is.EqualTo(read));
        Assert.That(chat.Calls, Is.Empty);
    }

    /// <summary>What a sensor notices still rests on a read, and the photo goes with it.</summary>
    [Test]
    public async Task AReadingOfTheSensors_StillNeedsOne()
    {
        using var chat = Ask("The radar notices movement 2 metres away.", "The radar notices movement 4 metres away.");

        Assert.That(await chat.AskAsync(), Is.EqualTo($"The radar notices movement 4 metres away. {Seen}"));
        Assert.That(chat.Calls, Is.EqualTo(new[] { GuardedChat.Presence }));
    }

    /// <summary>Any other line gets no such answer.</summary>
    [Test]
    public async Task AnotherLine_IsNotAnsweredWithIt()
    {
        using var chat = Ask("You're welcome.", line: "thanks");

        Assert.That(await chat.AskAsync(), Is.EqualTo("You're welcome."));
    }

    private static GuardedChat Ask(string answer, string next = "", string line = "anybody there now?") =>
        new(answer, next)
        {
            Line = ToldNotesWords.PutBefore(new NewNotes([], LeftOut: 0) { SeenNow = Seen }, line),
            LastSeen = LastSeen
        };
}
