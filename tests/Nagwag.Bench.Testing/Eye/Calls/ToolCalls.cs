using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Nagwag.Bench.Testing.Eye.Calls;

/// <summary>
/// Every call of a tool that reached the Eye, by the tool's name and before anything decided on it, whoever made it. A
/// test can hold the calls of one tool.
/// </summary>
public sealed class ToolCalls : IStartupFilter
{
    private readonly ConcurrentQueue<string> _names = new();
    private readonly TaskCompletionSource _letGo = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private volatile string? _held;
    private int _holding;

    /// <summary>The name of the tool of each call so far, in order.</summary>
    public IReadOnlyList<string> Names => [.. _names];

    /// <summary>How many calls it holds now, whose callers still wait.</summary>
    public int Holding => Volatile.Read(ref _holding);

    /// <summary>How many times this tool was called.</summary>
    public int CountOf(string tool) => _names.Count(name => name == tool);

    /// <summary>Holds each call of this tool from now on, until its caller goes away or the hold ends.</summary>
    public void Hold(string tool) => _held = tool;

    /// <summary>Lets go of every call it holds, and holds no more.</summary>
    public void LetGo()
    {
        _held = null;
        _letGo.TrySetResult();
    }

    /// <summary>Puts itself before everything else the Eye does with a request.</summary>
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(HearAsync);
        next(app);
    };

    /// <summary>Keeps the name of a tool that is called, and holds the call when it is told to.</summary>
    private async Task HearAsync(HttpContext context, RequestDelegate next)
    {
        if (await FindToolAsync(context.Request) is { } tool)
        {
            _names.Enqueue(tool);
            if (tool == _held) await HoldAsync(context.RequestAborted);
        }

        await next(context);
    }

    /// <summary>Holds one call.</summary>
    private async Task HoldAsync(CancellationToken gone)
    {
        Interlocked.Increment(ref _holding);
        try
        {
            await _letGo.Task.WaitAsync(gone);
        }
        finally
        {
            Interlocked.Decrement(ref _holding);
        }
    }

    /// <summary>The tool this request calls, or none, with its body left to be read again.</summary>
    private static async Task<string?> FindToolAsync(HttpRequest request)
    {
        if (!HttpMethods.IsPost(request.Method)) return null;

        request.EnableBuffering();
        using var asked = await JsonDocument.ParseAsync(request.Body);
        request.Body.Position = 0;
        return asked.RootElement.TryGetProperty("method", out var method) && method.GetString() == "tools/call"
            ? asked.RootElement.GetProperty("params").GetProperty("name").GetString()
            : null;
    }
}
