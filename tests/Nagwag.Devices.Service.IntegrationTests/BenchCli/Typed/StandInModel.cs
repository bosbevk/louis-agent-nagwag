using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Photos;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Typed;

/// <summary>
/// Stands in for the model's own server, so the real command line can be driven without a paid request. It streams
/// what a test wrote for it, one reply a request, and once that is used up it says it is done.
/// </summary>
internal sealed class StandInModel : IAsyncDisposable
{
    private readonly WebApplication _server;
    private readonly ConcurrentQueue<Block[]> _replies = [];
    private readonly ConcurrentQueue<string> _bodies = [];
    private readonly TaskCompletionSource _asked = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _hungUp = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly bool _keepsSilent;
    private int _requests;
    private int _calls;

    /// <summary>A server that is not started yet.</summary>
    private StandInModel(bool keepsSilent)
    {
        _keepsSilent = keepsSilent;
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        _server = builder.Build();
        _server.MapFallback(AnswerAsync);
    }

    /// <summary>Where it answers.</summary>
    public string Address => _server.Urls.Single();

    /// <summary>How often it was asked.</summary>
    public int Requests => Volatile.Read(ref _requests);

    /// <summary>What it was sent in each request it answered, as it came.</summary>
    public IReadOnlyList<string> Bodies => [.. _bodies];

    /// <summary>How many of its replies nobody asked for yet.</summary>
    public int Unused => _replies.Count;

    /// <summary>Done once it was asked for the first time.</summary>
    public Task Asked => _asked.Task;

    /// <summary>Done once whoever asked went away before it answered, as a program that is ended does.</summary>
    public Task HungUp => _hungUp.Task;

    /// <summary>Starts one on a port of its own, which may take every request and never answer it.</summary>
    public static async Task<StandInModel> StartAsync(bool keepsSilent = false)
    {
        var model = new StandInModel(keepsSilent);
        await model._server.StartAsync();
        return model;
    }

    /// <summary>Its next reply makes these calls together.</summary>
    public void AddCalls(params IEnumerable<EyeCall> calls) => _replies.Enqueue([.. WriteCalls(calls)]);

    /// <summary>Its next reply is these words, and then the call that shows the person a photo.</summary>
    public void AddPhoto(string words) => _replies.Enqueue([WriteWords(words), WriteCall(PhotoCall.Written())]);

    /// <summary>Its next reply is these words, and then these calls if there are any.</summary>
    public void AddWords(string words, params IEnumerable<EyeCall> calls) =>
        _replies.Enqueue([WriteWords(words), .. WriteCalls(calls)]);

    /// <summary>
    /// Its next reply is a thought it shows no text of, signed like this, as one asked to leave thinking out sends it,
    /// and then this call.
    /// </summary>
    public void AddThought(string signature, FunctionCallContent call) => _replies.Enqueue(
    [
        new Block(false, """{"type":"thinking","thinking":"","signature":""}""",
            $$$"""{"type":"signature_delta","signature":"{{{signature}}}"}"""),
        WriteCall(call)
    ]);

    /// <summary>Stops it and lets its port go.</summary>
    public ValueTask DisposeAsync() => _server.DisposeAsync();

    /// <summary>Answers one request with the next reply, or never.</summary>
    private async Task AnswerAsync(HttpContext context)
    {
        Interlocked.Increment(ref _requests);
        _asked.TrySetResult();
        if (!_keepsSilent)
        {
            using var body = new StreamReader(context.Request.Body);
            _bodies.Enqueue(await body.ReadToEndAsync());
            var reply = _replies.TryDequeue(out var next) ? next : [WriteWords("Done.")];
            await StreamAsync(context.Response, reply);
            return;
        }

        context.RequestAborted.Register(() => _hungUp.TrySetResult());
        await _hungUp.Task;
    }

    /// <summary>Streams a reply the way Anthropic's Messages API does.</summary>
    private static async Task StreamAsync(HttpResponse response, Block[] reply)
    {
        response.ContentType = "text/event-stream";
        await WriteEventAsync(response, "message_start", """
            "message":{"id":"msg_1","type":"message","role":"assistant","model":"claude-haiku-5-5","content":[],
            "stop_reason":null,"stop_sequence":null,"usage":{"input_tokens":10,"output_tokens":1}}
            """);
        for (var index = 0; index < reply.Length; index++)
        {
            await WriteEventAsync(response, "content_block_start",
                $"\"index\":{index},\"content_block\":{reply[index].Opens}");
            await WriteEventAsync(response, "content_block_delta", $"\"index\":{index},\"delta\":{reply[index].Adds}");
            await WriteEventAsync(response, "content_block_stop", $"\"index\":{index}");
        }

        var ends = reply.Any(block => block.IsCall) ? "tool_use" : "end_turn";
        await WriteEventAsync(response, "message_delta",
            $$$"""
            "delta":{"stop_reason":"{{{ends}}}","stop_sequence":null},"usage":{"output_tokens":5}
            """);
        await response.WriteAsync("event: message_stop\ndata: {\"type\":\"message_stop\"}\n\n");
    }

    /// <summary>One event of the stream, with its name inside it too, on the single line the format wants.</summary>
    private static Task WriteEventAsync(HttpResponse response, string name, string rest) =>
        response.WriteAsync($"event: {name}\ndata: {{\"type\":\"{name}\",{rest.ReplaceLineEndings("")}}}\n\n");

    /// <summary>Calls to the Eye, one piece each.</summary>
    private IEnumerable<Block> WriteCalls(IEnumerable<EyeCall> calls) =>
        calls.Select(call => WriteCall(call.Written()));

    /// <summary>A call: that there is one, then what the tool is given, as text of its own.</summary>
    private Block WriteCall(FunctionCallContent written)
    {
        var given = written.Arguments is { } arguments ? JsonSerializer.Serialize(arguments) : "{}";
        return new Block(true,
            $$$"""{"type":"tool_use","id":"toolu_{{{++_calls}}}","name":"{{{written.Name}}}","input":{}}""",
            $$$"""{"type":"input_json_delta","partial_json":{{{JsonSerializer.Serialize(given)}}}}""");
    }

    /// <summary>Words the model says.</summary>
    private static Block WriteWords(string words) => new(false, """{"type":"text","text":""}""",
        $$$"""{"type":"text_delta","text":{{{JsonSerializer.Serialize(words)}}}}""");

    /// <summary>One piece of a reply as it streams: how it opens, and what is added to it.</summary>
    private sealed record Block(bool IsCall, string Opens, string Adds);
}
