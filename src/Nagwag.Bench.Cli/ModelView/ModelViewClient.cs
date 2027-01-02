using System.Runtime.CompilerServices;
using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using LouisAgent.Core.Logging;
using LouisAgent.Core.Mcp;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Bench.Cli.ModelView;

/// <summary>
/// A model's client that gives the model the tools it may use and their answers as they read here: each time the
/// person's own, a plain sentence for a tool that broke down, and after a raw picture's answer that nothing was opened.
/// Where the photo tool is there and the Eye can't turn, the raw picture tool is left out. What the model calls a tool
/// with is read as it was meant. The chat's history and its tool list stay as they are.
/// </summary>
/// <remarks>Decorator (Gang of Four), as <see cref="DelegatingChatClient"/> is made for.</remarks>
/// <param name="inner">The client that talks to the model.</param>
/// <param name="clock">The time now and the person's zone.</param>
/// <param name="findLog">Finds the log once a tool broke down; left out, the program's own.</param>
internal sealed class ModelViewClient(IChatClient inner, TimeProvider clock, Func<ILogger>? findLog = null)
    : DelegatingChatClient(inner)
{
    private readonly Func<ILogger> _findLog = findLog ?? AgentLogging.For<ModelViewClient>;

    /// <summary>The Eye's own picture tool, by the name the model calls it by. It opens nothing.</summary>
    private static readonly string RawPicture = NameOf(DeviceTool.CameraCaptureFrame);

    /// <summary>The tools only an Eye that can turn has.</summary>
    private static readonly string[] Turning = [NameOf(DeviceTool.CameraSetPan), NameOf(DeviceTool.CameraSetTilt)];

    /// <inheritdoc />
    public override async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var response = await base.GetResponseAsync(ReadHere(messages), Offered(options), cancellationToken);
        foreach (var message in response.Messages) message.Contents = ReadAsMeant(message.Contents, options);
        return response;
    }

    /// <inheritdoc />
    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var update in base.GetStreamingResponseAsync(ReadHere(messages), Offered(options),
                           cancellationToken))
        {
            update.Contents = ReadAsMeant(update.Contents, options);
            yield return update;
        }
    }

    /// <summary>These pieces of an answer, with each call as the model meant it.</summary>
    private static IList<AIContent> ReadAsMeant(IList<AIContent> pieces, ChatOptions? options) =>
        pieces.Any(piece => piece is FunctionCallContent)
            ? [.. pieces.Select(piece => MeantArguments.Read(piece, options?.Tools))]
            : pieces;

    private static string NameOf(DeviceTool tool) => ServerToolName.Of(BenchComposition.Eye, tool.Wire());

    /// <summary>These options, or a copy without the raw picture tool where nothing needs it.</summary>
    private static ChatOptions? Offered(ChatOptions? options)
    {
        if (options?.Tools is not { } tools) return options;

        var names = tools.Select(tool => tool.Name).ToHashSet(StringComparer.Ordinal);
        // A turn needs it, to know where the camera faces.
        if (!names.Contains(nameof(PhotoTools.ShowPhoto)) || Turning.Any(names.Contains)) return options;

        var copy = options.Clone();
        copy.Tools = [.. tools.Where(tool => tool.Name != RawPicture)];
        return copy;
    }

    /// <summary>These messages, with each tool's answer as it reads here. Those given are never changed.</summary>
    private List<ChatMessage> ReadHere(IEnumerable<ChatMessage> messages)
    {
        List<ChatMessage> sent = [.. messages];
        var tools = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var call in sent.SelectMany(message => message.Contents).OfType<FunctionCallContent>())
            tools[call.CallId] = call.Name;
        // The last message alone is new, and an older one was noted when it was.
        foreach (var answer in sent.TakeLast(1).SelectMany(message => message.Contents).OfType<FunctionResultContent>())
            BrokenCalls.Note(_findLog(), answer, NameIn(tools, answer), WordsOf(answer.Result) ?? "");
        return [.. sent.Select(message => ReadHere(message, tools))];
    }

    /// <summary>The tool that gave this answer; empty when its call isn't there.</summary>
    private static string NameIn(Dictionary<string, string> tools, FunctionResultContent answer) =>
        tools.GetValueOrDefault(answer.CallId, "");

    /// <summary>This message, or a copy of it when it holds a tool's answer.</summary>
    private ChatMessage ReadHere(ChatMessage message, Dictionary<string, string> tools)
    {
        if (!message.Contents.OfType<FunctionResultContent>().Any()) return message;

        var copy = message.Clone();
        copy.Contents = [.. message.Contents.Select(content => ReadHere(content, tools))];
        return copy;
    }

    /// <summary>An answer's words, which a server's tool hands back as a JSON text; none when it isn't words.</summary>
    private static string? WordsOf(object? result) => result switch
    {
        string words => words,
        JsonElement { ValueKind: JsonValueKind.String } json => json.GetString(),
        _ => null
    };

    /// <summary>A tool's answer in words as it reads here; anything else as it is.</summary>
    private AIContent ReadHere(AIContent content, Dictionary<string, string> tools)
    {
        if (content is not FunctionResultContent answer || WordsOf(answer.Result) is not { } said) return content;

        var tool = NameIn(tools, answer);
        var here = BrokenCalls.Tell(answer, tool, said) ?? LocalTimes.Ready(said, clock);
        if (tool == RawPicture)
            here = $"{here}\n{MessageText.Format(BenchToolMessage.NothingOpened)}";
        return new FunctionResultContent(answer.CallId, here)
        {
            Exception = answer.Exception,
            AdditionalProperties = answer.AdditionalProperties
        };
    }
}
