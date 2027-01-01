using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Models;

/// <summary>
/// A model's server on this computer, which answers "Hello." in the way of whichever provider asks, and keeps where
/// it was asked, under which key and with what.
/// </summary>
internal sealed class ModelStandIn : IDisposable
{
    private readonly HttpListener _listener = new();
    private readonly ConcurrentQueue<string> _asked = new();
    private readonly ConcurrentQueue<string> _keys = new();
    private readonly ConcurrentQueue<string> _bodies = new();

    /// <summary>One that listens on a free port.</summary>
    public ModelStandIn()
    {
        Address = $"http://127.0.0.1:{FreePort()}";
        _listener.Prefixes.Add($"{Address}/");
        _listener.Start();
        _ = ServeAsync();
    }

    /// <summary>Where it listens.</summary>
    public string Address { get; }

    /// <summary>The paths it was asked at.</summary>
    public IReadOnlyList<string> Asked => [.. _asked];

    /// <summary>The keys that came with them, none for a request that carried none.</summary>
    public IReadOnlyList<string> Keys => [.. _keys];

    /// <summary>What each request held, as it came.</summary>
    public IReadOnlyList<string> Bodies => [.. _bodies];

    /// <summary>A thought it sends ahead of its answer, in Ollama's way and in OpenAI's; blank, none.</summary>
    public string Thought { get; init; } = "";

    /// <summary>What it answers in OpenAI's way and in Anthropic's.</summary>
    public string Words { get; init; } = "Hello.";

    /// <summary>What it says as it refuses everybody; blank, it refuses nobody.</summary>
    public string Refusal { get; init; } = "";

    /// <summary>The price table it answers at <c>/prices.json</c>; blank, it has none there.</summary>
    public string Prices { get; init; } = "";

    /// <summary>The model it says it runs, in the way of llama's server; blank, it doesn't say.</summary>
    public string Running { get; init; } = "";

    /// <summary>What stands under the model's aliases there, as it is written; blank, it has none.</summary>
    public string Aliases { get; init; } = "";

    /// <summary>What the answer to a request waits for, by its body; nothing until a test holds one back.</summary>
    public Func<string, Task> BeforeAnswer { get; init; } = _ => Task.CompletedTask;

    /// <summary>A price table with this one model in it.</summary>
    public static string TableOf(string model) => $$"""
        {"models":{"{{model}}":
        {"input":1,"output":1,"cache_read":1,"cache_write_5m":1,"cache_write_1h":1} } }
        """;

    /// <inheritdoc />
    public void Dispose() => _listener.Close();

    /// <summary>Answers until it is closed.</summary>
    private async Task ServeAsync()
    {
        while (_listener.IsListening)
        {
            try
            {
                // Not awaited, so one answer that is held back holds back no other.
                _ = AnswerAsync(await _listener.GetContextAsync());
            }
            catch (Exception) when (!_listener.IsListening)
            {
                return;
            }
        }
    }

    /// <summary>Keeps the request and answers it.</summary>
    private async Task AnswerAsync(HttpListenerContext context)
    {
        var path = context.Request.Url!.AbsolutePath;
        _asked.Enqueue(path);
        var headers = context.Request.Headers;
        _keys.Enqueue(headers["x-api-key"] ?? headers["Authorization"] ?? "");
        string asked;
        using (var sent = new StreamReader(context.Request.InputStream, Encoding.UTF8))
            asked = await sent.ReadToEndAsync();
        _bodies.Enqueue(asked);
        await BeforeAnswer(asked);

        var (type, body) = path switch
        {
            _ when Refusal.Length > 0 => ("application/json", $$$"""{"error":{"message":"{{{Refusal}}}"}}"""),
            // Ollama loads the model for a request with no message, and says nothing.
            "/api/chat" when HasNoMessage(asked) => ("application/json", OllamaLoaded),
            "/v1/messages" when !AsksForAStream(asked) => ("application/json", AnthropicWhole),
            "/v1/messages" => ("text/event-stream", Anthropic),
            "/api/chat" => ("application/x-ndjson", Ollama),
            "/v1/chat/completions" when !AsksForAStream(asked) => ("application/json", OpenAiWhole),
            "/v1/chat/completions" => ("text/event-stream", OpenAi),
            "/prices.json" => ("application/json", Prices),
            "/v1/models" when Running.Length > 0 => ("application/json",
                $$"""{"object":"list","data":[{"id":"{{Running}}",{{AliasesField}}"object":"model","meta":null}]}"""),
            _ => ("text/plain", "")
        };
        context.Response.StatusCode = Refusal.Length > 0 ? 401 : body.Length > 0 ? 200 : 404;
        context.Response.ContentType = type;
        var bytes = Encoding.UTF8.GetBytes(body);
        context.Response.ContentLength64 = bytes.Length;
        context.Response.OutputStream.Write(bytes);
        context.Response.Close();
    }

    private string AliasesField => Aliases.Length > 0 ? $"\"aliases\":{Aliases}," : "";

    /// <summary>A reply as Anthropic gives one in a single piece.</summary>
    private string AnthropicWhole => $$"""
        {"id":"msg_1","type":"message","role":"assistant","model":"a-model",
        "content":[{"type":"text","text":{{JsonSerializer.Serialize(Words)}}}],"stop_reason":"end_turn",
        "stop_sequence":null,"usage":{"input_tokens":1,"output_tokens":2} }
        """;

    /// <summary>A reply as Anthropic streams one.</summary>
    private string Anthropic => Events(
        ("message_start", """
            {"type":"message_start","message":{"id":"msg_1","type":"message","role":"assistant","model":"a-model",
            "content":[],"stop_reason":null,"stop_sequence":null,"usage":{"input_tokens":1,"output_tokens":1}}}
            """),
        ("content_block_start", """
            {"type":"content_block_start","index":0,"content_block":{"type":"text","text":""}}
            """),
        ("content_block_delta", $$"""
            {"type":"content_block_delta","index":0,
            "delta":{"type":"text_delta","text":{{JsonSerializer.Serialize(Words)}}} }
            """),
        ("content_block_stop", """{"type":"content_block_stop","index":0}"""),
        ("message_delta", """
            {"type":"message_delta","delta":{"stop_reason":"end_turn","stop_sequence":null},
            "usage":{"output_tokens":2}}
            """),
        ("message_stop", """{"type":"message_stop"}"""));

    /// <summary>A reply as Ollama streams one, an object a line.</summary>
    private string Ollama => string.Concat(OnOneLine($$"""
        {"model":"a-model","created_at":"2026-01-01T00:00:00Z","done":false,
        "message":{"role":"assistant","content":"","thinking":"{{Thought}}"} }
        """), "\n", OnOneLine("""
        {"model":"a-model","created_at":"2026-01-01T00:00:00Z","done":false,
        "message":{"role":"assistant","content":"Hello."}}
        """), "\n", OnOneLine("""
        {"model":"a-model","created_at":"2026-01-01T00:00:00Z","done":true,"done_reason":"stop",
        "message":{"role":"assistant","content":""},"prompt_eval_count":1,"eval_count":2}
        """), "\n");

    /// <summary>What Ollama answers once it has loaded a model and was asked nothing.</summary>
    private static string OllamaLoaded => OnOneLine("""
        {"model":"a-model","created_at":"2026-01-01T00:00:00Z","done":true,"done_reason":"load",
        "message":{"role":"assistant","content":""} }
        """);

    /// <summary>Whether this request holds an empty list of messages.</summary>
    private static bool HasNoMessage(string request) =>
        OnOneLine(request).Contains("\"messages\":[]", StringComparison.Ordinal);

    /// <summary>Whether this request wants its answer piece by piece, which the reader of a photo never does.</summary>
    private static bool AsksForAStream(string request) =>
        request.Replace(" ", "").Contains("\"stream\":true", StringComparison.Ordinal);

    /// <summary>A reply as OpenAI's chat API gives one in a single piece.</summary>
    private string OpenAiWhole => $$"""
        {"id":"c1","object":"chat.completion","created":1,"model":"a-model","choices":[{"index":0,
        "message":{"role":"assistant","content":{{JsonSerializer.Serialize(Words)}}},"finish_reason":"stop"}],
        "usage":{"prompt_tokens":1,"completion_tokens":2,"total_tokens":3} }
        """;

    /// <summary>A reply as OpenAI's chat API streams one.</summary>
    private string OpenAi => string.Concat(Data($$"""
        {"id":"c1","object":"chat.completion.chunk","created":1,"model":"a-model",
        "choices":[{"index":0,"delta":{"role":"assistant","reasoning_content":"{{Thought}}"},"finish_reason":null}]}
        """), Data($$"""
        {"id":"c1","object":"chat.completion.chunk","created":1,"model":"a-model",
        "choices":[{"index":0,"delta":{"role":"assistant","content":{{JsonSerializer.Serialize(Words)}}},
        "finish_reason":null}]}
        """), Data("""
        {"id":"c1","object":"chat.completion.chunk","created":1,"model":"a-model",
        "choices":[{"index":0,"delta":{},"finish_reason":"stop"}]}
        """), Data("[DONE]"));

    /// <summary>These events, each with its name.</summary>
    private static string Events(params IReadOnlyList<(string Name, string Data)> events) =>
        string.Concat(events.Select(one => $"event: {one.Name}\n{Data(one.Data)}"));

    /// <summary>One event's data.</summary>
    private static string Data(string data) => $"data: {OnOneLine(data)}\n\n";

    /// <summary>These words with no line ending in them.</summary>
    private static string OnOneLine(string words) => words.ReplaceLineEndings("");

    /// <summary>A port on this computer that nothing listens on.</summary>
    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
