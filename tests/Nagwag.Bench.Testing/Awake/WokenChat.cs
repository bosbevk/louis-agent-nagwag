using System.Collections.Concurrent;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nagwag.Bench.Cli;
using Nagwag.Bench.Cli.Listening;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Bench.Cli.Telling.Drawing;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Testing.Awake;

/// <summary>
/// All that the program starts beside its chat when the AI may be woken, on a chat of the test's own: the listening,
/// the lines on the screen and the look at what the person types.
/// </summary>
public sealed class WokenChat : IAsyncDisposable
{
    private readonly ConcurrentQueue<string> _lines = new();
    private readonly ChatPause _pause = new();
    private readonly HealthRead _opening;
    private readonly ChatListening _listening;

    /// <summary>One that listens already, to a person who leaves room for a turn.</summary>
    private WokenChat(BenchChat chat, HealthRead opening)
    {
        _opening = opening;
        var settings = chat.Services!.GetRequiredService<IConfiguration>();
        var limits = ChatLimits.ReadFrom(settings);
        _listening = new ChatListening(chat.Pack!, opening, opensPhotos: false, limits,
            EyeParts.ReadFrom(settings).Sensors, Show, [])
        {
            Awake = BenchComposition.MakeAwakeAgent(chat.Services!, chat.Pack!, limits),
            Pause = _pause
        };
        _pause.Begin();
        _listening.Start();
    }

    /// <summary>What stands on the person's screen under the visit's first line, in order.</summary>
    public IReadOnlyList<string> Lines => [.. _lines];

    /// <summary>The visit's first line, once it stood on the screen before anything else; none otherwise.</summary>
    public string? VisitLine { get; private set; }

    /// <summary>Starts it beside this chat, whose settings have the switch on, with this Eye.</summary>
    public static async Task<WokenChat> StartAsync(BenchChat chat, PretendEye eye)
    {
        var opening = await EyeHealthReader.ReadAsync(eye.Address, EyeHealthLimits.Default);
        Assert.That(opening.Health, Is.Not.Null, opening.Failure);
        return new WokenChat(chat, opening);
    }

    /// <summary>The person types this at the prompt, and this is what of it goes on to the chat.</summary>
    public string? Type(string line) => Type(line, _opening);

    /// <summary>The same while the Eye can't be read, when no line reaches the chat.</summary>
    public string? TypeWhileAway(string line) => Type(line, HealthRead.Unread(new TimeoutException()));

    /// <summary>The person types this while the Eye reads like this.</summary>
    private string? Type(string line, HealthRead now)
    {
        using var lines = new TypedLines(new StringReader(line), _opening, () => Task.FromResult(now), _listening)
        {
            Pause = _pause
        };
        var passed = lines.ReadLine();
        _pause.Begin();
        return passed;
    }

    /// <summary>The person is busy from now on.</summary>
    public void KeepBusy() => _pause.End();

    /// <summary>Ends it, as the end of the chat does.</summary>
    public ValueTask DisposeAsync() => _listening.DisposeAsync();

    /// <summary>The chat's place for a line.</summary>
    private Func<ChatText, bool>? Show(ChatText text)
    {
        var isVisitLine = VisitLine is null && _lines.IsEmpty &&
                          text.Words.EndsWith("noticed something.", StringComparison.Ordinal);
        if (isVisitLine) VisitLine = text.Words;
        else _lines.Enqueue(text.Words);
        return null;
    }
}
