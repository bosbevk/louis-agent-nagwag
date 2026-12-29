using System.Text.Json;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.ModelView;

namespace Nagwag.Bench.Cli.Tests.ModelView;

/// <summary>What the model is given of the tools and of their answers, on the way to it.</summary>
public sealed class ModelViewClientTests
{
    private const string Raw = "eye_camera_capture_frame";
    private const string Taken = "Taken at 2027-01-10T16:33:57Z, facing pan -17 and tilt 0 degrees.";

    /// <summary>
    /// A time an Eye gave in UTC reaches the model as the place's own, and a raw picture's answer says that nothing was
    /// opened. The chat's own history stays as it was. A server's tool answers with its words as JSON.
    /// </summary>
    [Test]
    public async Task AnAnswer_ReachesTheModelAsItReadsHere([Values] bool isRawPicture, [Values] bool isJson)
    {
        var tool = isRawPicture ? Raw : "eye_motion_get_presence";
        object answer = isJson ? JsonSerializer.SerializeToElement(Taken) : Taken;
        List<ChatMessage> history =
        [
            new(ChatRole.Assistant, [new FunctionCallContent("call_1", tool)]),
            new(ChatRole.Tool, [new FunctionResultContent("call_1", answer)])
        ];
        var model = new Kept();

        await new ModelViewClient(model, new TwoHoursAhead()).GetResponseAsync(history);

        var here = "Taken at 18:33, facing pan -17 and tilt 0 degrees.";
        if (isRawPicture) here += "\nNothing was opened on the person's screen.";
        Assert.Multiple(() =>
        {
            Assert.That(model.Read, Is.EqualTo(here));
            Assert.That(((FunctionResultContent)history[1].Contents[0]).Result, Is.EqualTo(answer));
        });
    }

    /// <summary>
    /// The raw picture tool is left out only where the photo tool is there and the Eye can't turn: a turn needs it to
    /// know where the camera faces.
    /// </summary>
    [TestCase("ShowPhoto", false)]
    [TestCase("ShowPhoto eye_camera_set_pan eye_camera_set_tilt", true)]
    [TestCase("DescribeView", true)]
    public async Task TheRawPictureTool_IsGivenOnlyWhereItIsNeeded(string others, bool isGiven)
    {
        string[] names = [Raw, .. others.Split(' ')];
        var options = new ChatOptions { Tools = [.. names.Select(Named)] };
        var model = new Kept();

        await new ModelViewClient(model, TimeProvider.System).GetResponseAsync([], options);

        Assert.That(model.Offered, Is.EqualTo(names.Where(name => isGiven || name != Raw)));
        Assert.That(options.Tools.Select(tool => tool.Name), Is.EqualTo(names), "the chat keeps its own list");
    }

    private static AITool Named(string name) => AIFunctionFactory.Create(() => "", name);

    /// <summary>A model that keeps the tools it was offered and the last tool's answer it read.</summary>
    private sealed class Kept : IChatClient
    {
        public IReadOnlyList<string> Offered { get; private set; } = [];

        public object? Read { get; private set; }

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            Offered = [.. (options?.Tools ?? []).Select(tool => tool.Name)];
            var answers = messages.SelectMany(message => message.Contents).OfType<FunctionResultContent>();
            Read = answers.LastOrDefault()?.Result;
            return Task.FromResult(new ChatResponse());
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }

    /// <summary>Half past six in the evening, two hours ahead of UTC.</summary>
    private sealed class TwoHoursAhead : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2027, 1, 10, 16, 40, 0, TimeSpan.Zero);

        public override TimeZoneInfo LocalTimeZone { get; } =
            TimeZoneInfo.CreateCustomTimeZone("ahead", TimeSpan.FromHours(2), "ahead", "ahead");
    }
}
