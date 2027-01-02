using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Anthropic.Core;
using Anthropic;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Bench.Cli.Messages.Awake.Holes.Notes;
using Nagwag.Bench.Cli.Messages.Awake;
using Nagwag.Bench.Cli.ModelView.Claims;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Bench.Cli.Tests.ModelView.Claims;

/// <summary>
/// What Claude is sent back of its own answers, through its own client and with no network. Claude refuses a request
/// in which anything new stands before one of its thoughts.
/// </summary>
public sealed class ThoughtFirstTests
{
    /// <summary>The person's line, behind our note of who is there.</summary>
    private static readonly string Line = string.Join("\n\n",
        MessageText.Format(ToldNoteText.SeenNow, new SeenNowHoles("A man in a blue shirt.")),
        MessageText.Format(ToldNoteText.TheirLine, new TheirLineHoles("is anybody there now?")));

    /// <summary>
    /// A yes of the program's own, said before Claude thought, stands behind that thought in each later request.
    /// </summary>
    [Test]
    public async Task OurYes_NeverStandsBeforeAThought()
    {
        using var claude = new Claude(
            [Claude.Thought("t1"), Claude.Call(GuardedChat.Presence)],
            [Claude.Thought("t2"), Claude.Words("The radar has them at four metres.")],
            [Claude.Words("Good evening.")]);

        var said = await claude.ChatAsync(Line, "hello");

        Assert.That(said[0], Does.StartWith("Yes. A man in a blue shirt."));
        Assert.That(claude.Shapes, Is.EqualTo(new[]
        {
            "user:text",
            "user:text assistant:t1,text,tool_use user:tool_result",
            "user:text assistant:t1,text,tool_use user:tool_result assistant:t2,text user:text"
        }));
    }

    /// <summary>Where Claude only repeats our yes, its words are left out and so is the thought before them.</summary>
    [Test]
    public async Task AnAnswerWithNothingNew_NeverEndsInAThought()
    {
        using var claude = new Claude(
            [Claude.Thought("t1"), Claude.Call(GuardedChat.Presence)],
            [Claude.Thought("t2"), Claude.Words("Somebody is there.")],
            [Claude.Words("Good evening.")]);

        await claude.ChatAsync(Line, "hello");

        Assert.That(claude.Shapes.Last(),
            Is.EqualTo("user:text assistant:t1,text,tool_use user:tool_result user:text"));
    }

    /// <summary>Claude's own server, which streams these answers in turn and keeps what it was sent.</summary>
    private sealed class Claude(params string[][] answers) : HttpMessageHandler
    {
        private readonly List<JsonNode> _sent = [];

        /// <summary>Each request's messages by their kinds of blocks, a thought by its signature.</summary>
        public IEnumerable<string> Shapes => _sent.Select(request => string.Join(' ', request["messages"]!.AsArray()
            .Select(message => $"{message!["role"]}:{string.Join(',', Blocks(message).Select(Kind))}")));

        public static string Thought(string signature) => Block("""{"type":"thinking","thinking":"","signature":""}""",
            $$$"""{"type":"signature_delta","signature":"{{{signature}}}"}""");

        public static string Words(string words) => Block("""{"type":"text","text":""}""",
            $$$"""{"type":"text_delta","text":"{{{words}}}"}""");

        public static string Call(string tool) => Block(
            $$$"""{"type":"tool_use","id":"toolu_1","name":"{{{tool}}}","input":{}}""",
            """{"type":"input_json_delta","partial_json":"{}"}""");

        /// <summary>What the person reads to each of these lines, typed in one chat.</summary>
        public async Task<List<string>> ChatAsync(params string[] lines)
        {
            using var http = new HttpClient(this, disposeHandler: false);
            var options = new ClientOptions { ApiKey = "test", HttpClient = http, MaxRetries = 0 };
            using var chat = new ChatClientBuilder(new ClaimGuardClient(
                    new AnthropicClient(options).AsIChatClient("claude-haiku-5-5", 64), () => "",
                    () => NullLogger.Instance))
                .UseFunctionInvocation(NullLoggerFactory.Instance).Build();
            var tools = new ChatOptions
            {
                Tools =
                [
                    AIFunctionFactory.Create(() => "{}", GuardedChat.Presence),
                    AIFunctionFactory.Create(() => "", nameof(PhotoTools.ShowPhoto))
                ]
            };
            List<ChatMessage> kept = [];
            List<string> said = [];
            foreach (var line in lines)
            {
                kept.Add(new ChatMessage(ChatRole.User, line));
                var answer = await chat.GetStreamingResponseAsync(kept, tools).ToChatResponseAsync();
                kept.AddRange(answer.Messages);
                said.Add(answer.Text);
            }

            return said;
        }

        /// <inheritdoc />
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            _sent.Add(JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancellationToken))!);
            var blocks = answers[_sent.Count - 1];
            var stop = blocks.Any(block => block.Contains("tool_use")) ? "tool_use" : "end_turn";
            var body = new StringBuilder(Event("message_start",
                $$$"""
                "message":{"id":"msg_{{{_sent.Count}}}","type":"message","role":"assistant","model":"claude-haiku-5-5",
                "content":[],"stop_reason":null,"stop_sequence":null,"usage":{"input_tokens":1,"output_tokens":1}}
                """));
            foreach (var (index, block) in blocks.Index()) body.Append(block.Replace("INDEX", $"{index}"));
            body.Append(Event("message_delta",
                $$$"""
                "delta":{"stop_reason":"{{{stop}}}","stop_sequence":null},"usage":{"output_tokens":5}
                """));
            body.Append("event: message_stop\ndata: {\"type\":\"message_stop\"}\n\n");
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body.ToString(), Encoding.UTF8, "text/event-stream"),
                RequestMessage = request
            };
        }

        private static string Block(string opens, string adds) =>
            Event("content_block_start", $"\"index\":INDEX,\"content_block\":{opens}") +
            Event("content_block_delta", $"\"index\":INDEX,\"delta\":{adds}") +
            Event("content_block_stop", "\"index\":INDEX");

        private static string Event(string name, string rest) =>
            $"event: {name}\ndata: {{\"type\":\"{name}\",{rest.ReplaceLineEndings("")}}}\n\n";

        private static IEnumerable<JsonNode> Blocks(JsonNode message) =>
            message["content"] is JsonArray blocks ? blocks.OfType<JsonNode>() : [new JsonObject { ["type"] = "text" }];

        private static string Kind(JsonNode block) => $"{block["signature"] ?? block["type"]}";
    }
}
