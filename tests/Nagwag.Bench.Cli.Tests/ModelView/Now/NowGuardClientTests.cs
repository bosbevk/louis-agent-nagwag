using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Bench.Cli.ModelView.Now;

namespace Nagwag.Bench.Cli.Tests.ModelView.Now;

/// <summary>An answer about now rests on a read of this turn, through the framework's own tool loop.</summary>
public sealed class NowGuardClientTests
{
    private const string MadeUp = "I looked. The radar notices movement 2 metres away. Do you want a photo?";
    private const string Presence = "eye_motion_get_presence";

    /// <summary>A reading nobody took never reaches the person: the sensors are read, and that is told.</summary>
    [Test]
    public async Task AMadeUpReading_IsHeldBack_AndTheSensorsAreRead([Values] bool isStreamed)
    {
        var chat = new Chat(MadeUp, "Neither sensor notices anything right now.");

        var read = await chat.AskAsync(isStreamed);

        Assert.That(read, Is.EqualTo("I looked. Neither sensor notices anything right now."));
        Assert.That((chat.Reads, chat.Requests), Is.EqualTo((1, 2)));
    }

    /// <summary>An answer of anything else goes on as it came, with no request or read more.</summary>
    [TestCase("There were two events today. Do you want the photos?")]
    [TestCase("It is 2.5 kg, e.g. a box.\n\n- One\n- Two ")]
    public async Task AnyOtherAnswer_IsLeftAlone(string answer)
    {
        var chat = new Chat(answer);

        Assert.That(await chat.AskAsync(), Is.EqualTo(answer));
        Assert.That((chat.Reads, chat.Requests), Is.EqualTo((0, 1)));
    }

    /// <summary>A model that calls the sensors behind such words has them read once.</summary>
    [Test]
    public async Task ItsOwnCall_IsEnough()
    {
        var chat = new Chat("Nobody is there now. CALL", "Nobody is there now.");

        Assert.That(await chat.AskAsync(), Is.EqualTo("Nobody is there now."));
        Assert.That(chat.Reads, Is.EqualTo(1));
    }

    /// <summary>A read for an earlier message is no read for this one.</summary>
    [Test]
    public async Task AnEarlierRead_IsNotOfNow()
    {
        var chat = new Chat("Nobody is there.", "Somebody is there.");
        List<ChatMessage> earlier =
        [
            new(ChatRole.User, "anybody there?"),
            new(ChatRole.Assistant, [new FunctionCallContent("old", Presence)]),
            new(ChatRole.Tool, [new FunctionResultContent("old", "nothing")])
        ];

        Assert.That(await chat.AskAsync(before: earlier), Is.EqualTo("Somebody is there."));
        Assert.That(chat.Reads, Is.EqualTo(1));
    }

    /// <summary>With no sensor to read it says so, and never what the model made up.</summary>
    [Test]
    public async Task WithNoSensors_ItSaysSo()
    {
        var chat = new Chat(MadeUp) { HasSensors = false };

        Assert.That(await chat.AskAsync(), Is.EqualTo(
            "I looked. I can't read the sensors now, so I can't say if anybody is there."));
    }

    /// <summary>The watch's own turn has its look in its message and none of the chat's tools.</summary>
    [Test]
    public async Task TheWatch_IsLeftAlone()
    {
        var chat = new Chat(MadeUp) { IsChat = false };

        Assert.That(await chat.AskAsync(), Is.EqualTo(MadeUp));
    }

    /// <summary>A chat whose model gives these answers in turn, a few letters at a time.</summary>
    private sealed class Chat(params string[] answers) : IChatClient
    {
        public int Reads { get; private set; }

        public int Requests { get; private set; }

        public bool HasSensors { get; init; } = true;

        public bool IsChat { get; init; } = true;

        public async Task<string> AskAsync(bool isStreamed = true, List<ChatMessage>? before = null)
        {
            using var loop = new ChatClientBuilder(new NowGuardClient(this, () => NullLogger.Instance))
                .UseFunctionInvocation(NullLoggerFactory.Instance).Build();
            List<AITool> tools = [];
            if (IsChat) tools.Add(AIFunctionFactory.Create(() => "", "ShowPhoto"));
            if (HasSensors) tools.Add(AIFunctionFactory.Create(() => $"read {++Reads}", Presence));
            List<ChatMessage> messages = [.. before ?? [], new(ChatRole.User, "is anybody there now?")];
            var options = new ChatOptions { Tools = tools };
            return isStreamed
                ? string.Concat(await loop.GetStreamingResponseAsync(messages, options).ToListAsync())
                : string.Concat((await loop.GetResponseAsync(messages, options)).Messages.Select(one => one.Text));
        }

        public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            CancellationToken cancellationToken = default) =>
            await GetStreamingResponseAsync(messages, options, cancellationToken)
                .ToChatResponseAsync(cancellationToken);

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            await Task.CompletedTask;
            var answer = answers[Requests++];
            foreach (var piece in answer.Replace("CALL", "").Chunk(7))
                yield return new ChatResponseUpdate(ChatRole.Assistant, new string(piece));
            if (answer.Contains("CALL"))
                yield return new ChatResponseUpdate(ChatRole.Assistant, [new FunctionCallContent("own", Presence)]);
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
