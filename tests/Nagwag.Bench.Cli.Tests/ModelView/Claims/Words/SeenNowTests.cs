using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.Listening;
using Nagwag.Bench.Cli.ModelView.Claims;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Told.Seen;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Bench.Cli.Tests.ModelView.Claims.Words;

/// <summary>"Anybody there now?" a moment after the watch's photo showed somebody: that photo is the answer.</summary>
public sealed class SeenNowTests
{
    private const string Seen = "The one in the blue shirt was there at 11:49:49, in the middle.";
    private const string Quiet =
        """{"radar":{"detected":false,"metres":0},"heat":{"detected":false}}""";

    private const string LastSeen = "I last saw the person in the blue shirt at 11:49.";

    /// <summary>The AI may say so with no sensor read, and the program says it where the AI doesn't.</summary>
    [TestCase($"Yes. {Seen}", $"Yes. {Seen}")]
    [TestCase("Yes, somebody is there now: I saw them at 11:49:49.",
        $"Yes. {Seen}")]
    [TestCase("Yes, somebody is there. Want a photo?", $"Yes. {Seen}")]
    [TestCase("The woman is there. She holds a bag.", $"Yes. {Seen} She holds a bag.")]
    [TestCase("No, nobody is there now.", $"Yes. {Seen}")]
    [TestCase("No. I don't see anybody.", $"Yes. {Seen}")]
    public async Task ThePhoto_IsTheAnswer(string answer, string read)
    {
        using var chat = Ask(answer);

        Assert.That(await chat.AskAsync(), Is.EqualTo(read));
        Assert.That(chat.Calls, Is.Empty);
    }

    /// <summary>The yes is read as they ask. Once the model is done nobody may be there any more.</summary>
    [Test]
    public async Task TheYes_WaitsForNoModel()
    {
        var thought = new TaskCompletionSource();
        using var chat = Ask("The sensors did not notice any movement or warmth right now.");
        using var guard = new ClaimGuardClient(new SlowChat(chat, thought.Task), () => LastSeen);
        var options = new ChatOptions { Tools = [AIFunctionFactory.Create(() => "", nameof(PhotoTools.ShowPhoto))] };
        await using var answer = guard.GetStreamingResponseAsync(new ChatMessage(ChatRole.User, chat.Line), options)
            .GetAsyncEnumerator();

        Assert.That(await answer.MoveNextAsync(), Is.True);
        Assert.That(answer.Current.Text, Is.EqualTo($"Yes. {Seen}"));
        thought.SetResult();
    }

    /// <summary>After sensors that are quiet by now the yes still stands first, once, with its time.</summary>
    [TestCase("The sensors did not notice any movement or warmth right now. I last saw the woman at 11:49:49.")]
    public async Task QuietSensorsAfterTheYes_LeaveItFirst(string answer)
    {
        using var chat = Ask("CALL", answer);

        Assert.That((await chat.AskAsync()).TrimEnd(),
            Is.EqualTo($"Yes. {Seen} The sensors did not notice any movement or warmth right now."));
    }

    /// <summary>What a sensor notices still rests on a read, and the photo goes with it.</summary>
    [Test]
    public async Task AReadingOfTheSensors_StillNeedsOne()
    {
        using var chat = Ask("The radar notices movement 2 metres away.", "The radar notices movement 4 metres away.");

        Assert.That(await chat.AskAsync(), Is.EqualTo($"Yes. {Seen} The radar notices movement 4 metres away."));
        Assert.That(chat.Calls, Is.EqualTo(new[] { GuardedChat.Presence }));
    }

    /// <summary>
    /// A look of some minutes ago and a sensor that notices something now make a yes, which comes first and says who.
    /// </summary>
    [TestCase("Both the radar and the heat sensor are noticing something now.",
        $"Yes. {Seen} Both the radar and the heat sensor are noticing something now.")]
    [TestCase("Both sensors notice something. I last saw the person in the blue shirt at 11:49.",
        $"Yes. {Seen} Both sensors notice something. ")]
    [TestCase("No, nobody is there now.", $"Yes. {Seen}")]
    [TestCase("Yes, somebody is there. Want a photo?", $"Yes, somebody is there. {Seen}")]
    public async Task ASensorAndALookOfLately_SayYesAndWho(string answer, string read)
    {
        using var chat = new GuardedChat("CALL", answer) { LastSeen = LastSeen, ShownLately = Seen };

        Assert.That(await chat.AskAsync(), Is.EqualTo(read));
    }

    /// <summary>With both sensors quiet nobody says yes, and it is said who was last seen.</summary>
    [Test]
    public async Task QuietSensors_MakeNoYes()
    {
        using var chat = new GuardedChat("CALL", "Neither sensor notices anything.")
        {
            LastSeen = LastSeen,
            ShownLately = Seen,
            Sensed = """{"radar":{"detected":false,"metres":0},"heat":{"detected":false}}"""
        };

        Assert.That(await chat.AskAsync(), Is.EqualTo($"Neither sensor notices anything. {LastSeen}"));
    }

    /// <summary>
    /// Nothing was known as they asked, and the model took long. Then the newest photos say who was there, and that
    /// they are gone once more than one is without them, and never the sensors alone.
    /// </summary>
    [TestCase("The sensors see nothing right now. Would you like me to take a photo to check?", true,
        $"{Seen} They are gone now. The sensors see nothing right now. ")]
    [TestCase("The sensors see nothing right now.", false, $"{Seen} The sensors see nothing right now.")]
    [TestCase("No, nobody is there now.", true,
        $"Neither sensor notices anything right now. {Seen} They are gone now.")]
    [TestCase("The sensors see nothing. I last saw the man at 11:40.", true,
        $"{Seen} They are gone now. The sensors see nothing. ")]
    public async Task WhoWentWhileTheModelThought_IsTold(string answer, bool isGone, string read)
    {
        using var chat = new GuardedChat("CALL", answer)
        {
            LastSeen = LastSeen,
            Seen = new SeenLately("", Seen, isGone),
            Sensed = Quiet
        };

        Assert.That(await chat.AskAsync(), Is.EqualTo(read));
    }

    /// <summary>Who the newest photo still shows as the model answers is a yes, though the sensors are quiet.</summary>
    [Test]
    public async Task WhoIsStillThereAsItAnswers_IsAYes()
    {
        using var chat = new GuardedChat("CALL", "The sensors see nothing right now.")
        {
            Seen = new SeenLately(Seen, "", IsGone: false),
            Sensed = Quiet
        };

        Assert.That(await chat.AskAsync(), Is.EqualTo($"Yes. {Seen} The sensors see nothing right now."));
    }

    /// <summary>A yes that was so as they asked gets that they are gone, once the photos show that.</summary>
    [TestCase("The sensors see nothing right now.",
        $"Yes. {Seen} The sensors see nothing right now. They are gone now.")]
    [TestCase("", $"Yes. {Seen} They are gone now.")]
    [TestCase("Yes, somebody is there.  Do you want a photo taken?", $"Yes. {Seen} They are gone now.")]
    [TestCase(" The sensors see nothing.", $"Yes. {Seen} The sensors see nothing. They are gone now.")]
    public async Task AfterTheYes_ItIsToldThatTheyAreGone(string answer, string read)
    {
        using var chat = Ask("CALL", answer, seen: new SeenLately("", Seen, IsGone: true));

        Assert.That(await chat.AskAsync(), Is.EqualTo(read));
    }

    /// <summary>Any other line gets no such answer.</summary>
    [Test]
    public async Task AnotherLine_IsNotAnsweredWithIt()
    {
        using var chat = Ask("You're welcome.", line: "thanks");

        Assert.That(await chat.AskAsync(), Is.EqualTo("You're welcome."));
    }

    private static GuardedChat Ask(string answer, string next = "", string line = "anybody there now?",
        SeenLately? seen = null) =>
        new(answer, next)
        {
            Line = ToldNotesWords.PutBefore(new NewNotes([], LeftOut: 0) { SeenNow = Seen }, line),
            LastSeen = LastSeen,
            Seen = seen ?? SeenLately.Nobody
        };

    /// <summary>A model that thinks until it is let go.</summary>
    private sealed class SlowChat(IChatClient inner, Task thought) : DelegatingChatClient(inner)
    {
        /// <inheritdoc />
        public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            await thought.WaitAsync(cancellationToken);
            await foreach (var update in base.GetStreamingResponseAsync(messages, options, cancellationToken))
                yield return update;
        }
    }
}
