using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Bench.Cli.ModelView.Claims;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Tools;
using Nagwag.Packs.Watch.Movements.Waking.Told.Asking;
using Nagwag.Packs.Watch.Movements.Waking.Told.Seen;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Bench.Cli.Tests.ModelView.Claims;

/// <summary>
/// A guarded chat whose model gives these answers in turn, a few letters at a time, through the framework's own tool
/// loop. An answer with CALL in it calls the sensors behind its words.
/// </summary>
internal sealed class GuardedChat(params string[] answers) : IChatClient
{
    /// <summary>What the model calls the tool that reads the sensors.</summary>
    public const string Presence = "eye_motion_get_presence";

    /// <summary>Every call the chat ran, with what it was given.</summary>
    public List<string> Calls { get; } = [];

    /// <summary>How often the model was asked.</summary>
    public int Requests { get; private set; }

    /// <summary>What the person types.</summary>
    public string Line { get; init; } = "is anybody there now?";

    /// <summary>What came before it.</summary>
    public IReadOnlyList<ChatMessage> Before { get; init; } = [];

    /// <summary>Whether there are sensors to read.</summary>
    public bool HasSensors { get; init; } = true;

    /// <summary>Whether it is the person's own chat, and not the watch's turn.</summary>
    public bool IsChat { get; init; } = true;

    /// <summary>What the sensors answer.</summary>
    public string Sensed { get; init; } = """{"radar":{"detected":true,"metres":4},"heat":{"detected":false}}""";

    /// <summary>What the Eye says of itself.</summary>
    public string Health { get; init; } = "No part of it is pretend.";

    /// <summary>What a look for kept photos gives.</summary>
    public string Photos { get; init; } = "No kept photo fits.";

    /// <summary>What a look for kept events gives.</summary>
    public string Events { get; init; } = "one event";

    /// <summary>The words the model looks for kept photos with, where CALL is that and not the sensors.</summary>
    public string[]? LooksFor { get; init; }

    /// <summary>What the model that looks says of the photo.</summary>
    public string Looked { get; init; } = "The right hand hangs empty.";

    /// <summary>Who the watch saw last.</summary>
    public string LastSeen { get; init; } = "";

    /// <summary>Who the watch's newest look showed, some time ago.</summary>
    public string ShownLately { get; init; } = "";

    /// <summary>Who the newest photos show once the model answers.</summary>
    public SeenLately Seen { get; init; } = SeenLately.Nobody;

    /// <summary>Whether the Eye can't be heard, so that only the kept events are offered.</summary>
    public bool IsOfKeptAlone { get; init; }

    /// <summary>The tools the model was offered last.</summary>
    public IReadOnlyList<string> Offered { get; private set; } = [];

    /// <summary>What the person reads as the answer.</summary>
    public async Task<string> AskAsync(bool isStreamed = true)
    {
        using var loop = new ChatClientBuilder(new ClaimGuardClient(this, () => LastSeen, () => NullLogger.Instance)
        { IsOfKeptAlone = () => IsOfKeptAlone, TellShownLately = () => ShownLately, TellSeen = () => Seen })
            .UseFunctionInvocation(NullLoggerFactory.Instance).Build();
        List<AITool> tools = [];
        if (HasSensors) tools.Add(AIFunctionFactory.Create(() => Note(Presence, Sensed), Presence));
        if (IsChat)
        {
            tools.AddRange(
            [
                AIFunctionFactory.Create(() => Note("photo", "taken"), nameof(PhotoTools.ShowPhoto)),
                AIFunctionFactory.Create(() => Note("health", Health), nameof(HealthTools.ReadEyeHealth)),
                AIFunctionFactory.Create((string question, string day = "") => Note($"ask {question} {day}", Looked),
                    nameof(AskToldPhotoTools.AskToldPhoto)),
                AIFunctionFactory.Create((string[]? words = null, string day = "") =>
                        Note(string.Join(' ', ["events", .. words ?? [], day]), Events),
                    nameof(EventTools.FindEvents)),
                AIFunctionFactory.Create((string[]? words = null, string day = "") =>
                        Note($"photos {string.Join(',', words ?? [])} {day}", Photos),
                    nameof(KeptPhotoTools.ShowKeptPhotos))
            ]);
        }

        List<ChatMessage> messages = [.. Before, new(ChatRole.User, Line)];
        var options = new ChatOptions { Tools = tools };
        return isStreamed
            ? string.Concat(await loop.GetStreamingResponseAsync(messages, options).ToListAsync())
            : string.Concat((await loop.GetResponseAsync(messages, options)).Messages.Select(one => one.Text));

        string Note(string call, string answer)
        {
            Calls.Add(call.Trim());
            return answer;
        }
    }

    /// <inheritdoc />
    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default) =>
        await GetStreamingResponseAsync(messages, options, cancellationToken).ToChatResponseAsync(cancellationToken);

    /// <inheritdoc />
    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;
        Offered = [.. (options?.Tools ?? []).Select(tool => tool.Name)];
        var answer = answers[Requests++];
        foreach (var piece in answer.Replace("CALL", "").Chunk(7))
            yield return new ChatResponseUpdate(ChatRole.Assistant, new string(piece));
        if (answer.Contains("CALL"))
        {
            var call = LooksFor is null
                ? new FunctionCallContent("own", Presence)
                : new FunctionCallContent("own", nameof(KeptPhotoTools.ShowKeptPhotos),
                    new Dictionary<string, object?> { ["words"] = JsonSerializer.SerializeToElement(LooksFor) });
            yield return new ChatResponseUpdate(ChatRole.Assistant, [call]);
        }

        // A real one says last what the answer cost.
        yield return new ChatResponseUpdate(ChatRole.Assistant, [new UsageContent(new UsageDetails())]);
    }

    /// <inheritdoc />
    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    /// <inheritdoc />
    public void Dispose()
    {
    }
}
