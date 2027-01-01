using System.ClientModel;
using System.ClientModel.Primitives;
using System.Text;
using System.Text.Json;
using LouisAgent.Core.Anthropic;
using LouisAgent.Core.Config;
using LouisAgent.Core.Llm.Providers;
using LouisAgent.Core.OpenAi;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Thinking;
using Nagwag.Bench.Cli.Thinking.Forms;
using Nagwag.Bench.Cli.Thinking.Queueing;
using Nagwag.Bench.Cli.Thinking.Spent;
using OpenAI;

namespace Nagwag.Bench.Cli.Tests.Thinking.Spent;

/// <summary>
/// When a model on the person's own server thinks and gives no answer, the log says how to start that server, and
/// never what the model thought.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class SpentThinkingTests : ILogger
{
    private readonly List<string> _lines = [];

    /// <summary>
    /// An empty answer as llama's server sends it is told of when a thought came with it, or when it ran out of room.
    /// </summary>
    [Test]
    [Combinatorial]
    public async Task AnAnswerSpentOnThinking_IsInTheLog([Values("", "yes")] string content,
        [Values("", "a secret")] string thought, [Values("stop", "length")] string end, [Values] bool streams)
    {
        using var http = new HttpClient(new OneReply(content, thought, end, streams));
        using var client = Connect(http);

        if (streams) await client.GetStreamingResponseAsync("What is there?").ToListAsync();
        else await client.GetResponseAsync("What is there?");

        string[] told = content == "" && (thought != "" || end == "length")
            ? ["the model spent its answer on thinking; start it with --reasoning off"]
            : [];
        Assert.That(_lines, Is.EqualTo(told));
    }

    /// <summary>
    /// A server may send the whole form as a thought, with no answer beside it. Then that is the answer, and anything
    /// less than the whole form isn't.
    /// </summary>
    [TestCase("""{"now":"walks","seen":"clear"}""", "stop", true)]
    [TestCase("""{"now":"walks","seen":"clear"}""", "length", false)]
    [TestCase("""{"now":"walks"}""", "stop", false)]
    [TestCase("They walk.", "stop", false)]
    public async Task TheWholeFormInAThought_IsTheAnswer(string thought, string end, bool isAnswer)
    {
        var form = JsonDocument.Parse("""{"type":"object","required":["now","seen"]}""").RootElement;
        var options = new ChatOptions { ResponseFormat = ChatResponseFormat.ForJsonSchema(form, "form") };
        using var http = new HttpClient(new OneReply("", thought.Replace("\"", "\\\""), end, streams: false));
        using var client = Connect(http);

        var response = await client.GetResponseAsync("What do they do?", options);

        Assert.That((response.Text, _lines.Count), Is.EqualTo(isAnswer ? (thought, 0) : ("", 1)));
    }

    /// <summary>Only a model on this computer, on a server a person starts, gets that advice.</summary>
    [TestCase("http://127.0.0.1:1/v1", true, true)]
    [TestCase("https://models.example/v1", true, false)]
    [TestCase("http://127.0.0.1:1/v1", false, false)]
    public void OnlyTheirOwnServer_IsWatched(string address, bool hasOwnServer, bool isWatched)
    {
        ILlmProvider provider = hasOwnServer ? OpenAiCompatibleProvider.Instance : AnthropicProvider.Instance;
        var model = new LlmOptions
        {
            Model = "any",
            ApiKey = "test",
            Endpoint = address
        };

        using var client = new UnshownThinkingProvider(provider) { HasOwnServer = hasOwnServer }.Create(model);

        Assert.That(client.GetService<SpentThinkingClient>(), isWatched ? Is.Not.Null : Is.Null);
        Assert.That(client.GetService<WholeFormClient>(), isWatched ? Is.Not.Null : Is.Null);
        Assert.That(client.GetService<OneAtATimeClient>(), isWatched ? Is.Not.Null : Is.Null);
    }

    /// <inheritdoc />
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    /// <inheritdoc />
    public bool IsEnabled(LogLevel logLevel) => true;

    /// <inheritdoc />
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter) => _lines.Add($"{formatter(state, exception)}{exception}");

    /// <summary>What is tested, in front of llama's server as <paramref name="http"/> plays it.</summary>
    private SpentThinkingClient Connect(HttpClient http)
    {
        var options = new OpenAIClientOptions
        {
            Endpoint = new Uri("http://127.0.0.1:1/v1"),
            Transport = new HttpClientPipelineTransport(http)
        };
        return new SpentThinkingClient(
            new OpenAIClient(new ApiKeyCredential("test"), options).GetChatClient("any").AsIChatClient(), () => this);
    }

    /// <summary>Answers every request with this one reply, and reaches no network.</summary>
    private sealed class OneReply(string content, string thought, string end, bool streams) : HttpMessageHandler
    {
        /// <inheritdoc />
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var words = $$"""{"role":"assistant","content":"{{content}}","reasoning_content":"{{thought}}"}""";
            var part = streams ? "delta" : "message";
            var kind = streams ? "chat.completion.chunk" : "chat.completion";
            var choice = $$"""{"index":0,"finish_reason":"{{end}}","{{part}}":{{words}}}""";
            var body = $$"""{"id":"1","object":"{{kind}}","created":1,"model":"any","choices":[{{choice}}]}""";
            return Task.FromResult(new HttpResponseMessage
            {
                Content = streams
                    ? new StringContent($"data: {body}\n\ndata: [DONE]\n\n", Encoding.UTF8, "text/event-stream")
                    : new StringContent(body, Encoding.UTF8, "application/json")
            });
        }
    }
}
