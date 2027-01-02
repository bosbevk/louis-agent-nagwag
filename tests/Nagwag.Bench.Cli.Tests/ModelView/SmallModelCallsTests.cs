using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Bench.Cli.ModelView;
using Nagwag.Packs.Watch.Movements.Keeping.Finding;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Told.Asking;

namespace Nagwag.Bench.Cli.Tests.ModelView;

/// <summary>
/// A tool takes what a small model writes for it, and what it can't take never comes back as an exception's text.
/// </summary>
public sealed class SmallModelCallsTests
{
    /// <summary>The look-up as it is offered, which tells what it was given.</summary>
    private static readonly AIFunction Find = AIFunctionFactory.Create(
        (string name, string[]? words = null, PeopleWanted people = PeopleWanted.Any, int page = 1,
            bool drawing = false) => string.Create(CultureInfo.InvariantCulture,
            $"{name}|{string.Join('+', words ?? [])}|{people}|{page}|{drawing}"), "FindEvents");

    /// <summary>The words Gemma wrote, and others like them, each come to what it meant.</summary>
    [TestCase("""{"name":"one","words":"blue shirt"}""", "one|blue shirt|Any|1|False")]
    [TestCase("""{"name":"one","words":"[\"dog\",\"cat\"]"}""", "one|dog+cat|Any|1|False")]
    [TestCase("""{"name":"one","people":["With"]}""", "one||With|1|False")]
    [TestCase("""{"Name":"one","people":"without"}""", "one||Without|1|False")]
    [TestCase("""{"name":["one"],"page":"2","drawing":"True"}""", "one||Any|2|True")]
    [TestCase("""{"name":7,"words":null,"people":null,"page":null}""", "7||Any|1|False")]
    [TestCase("""{"name":"one","words":["a","b"],"page":[3]}""", "one|a+b|Any|3|False")]
    public async Task ACall_IsTakenAsItWasMeant(string written, string given)
    {
        var (answer, _) = await CallAsync(Find, written);

        Assert.That(answer, Is.EqualTo(given));
    }

    /// <summary>Whatever Gemma writes for the number of a told photo, the tool itself runs and answers.</summary>
    [TestCase("\"man 1 (red jacket)\"")]
    [TestCase("\"1\"")]
    [TestCase("1")]
    [TestCase("1.0")]
    [TestCase("null")]
    [TestCase("[1]")]
    public async Task ANumberOfAToldPhoto_NeverBreaksTheCall(string number)
    {
        var notes = new WatchNotes(TimeProvider.System);
        var ask = AIFunctionFactory.Create(new AskToldPhotoTools(notes, reader: null, () => true).AskToldPhoto);

        var (answer, log) = await CallAsync(ask, $$"""{"question":"What is in their hands?","number":{{number}}}""");

        Assert.That(answer, Does.StartWith("Having a picture read is switched off"));
        Assert.That(log, Is.Empty);
    }

    /// <summary>One that is meant in no way we know, or that leaves out what it needs, gets a plain sentence.</summary>
    [TestCase("""{"name":"one","people":"some"}""")]
    [TestCase("""{"name":"one","people":["With","Without"]}""")]
    [TestCase("""{"words":["dog"]}""")]
    public async Task ACallThatCantBeTaken_GivesNoExceptionsText(string written)
    {
        var (answer, _) = await CallAsync(Find, written);

        Assert.That(answer, Does.StartWith("That call couldn't be read").And.Not.Contain("Exception"));
    }

    /// <summary>A tool of ours that breaks down says so plainly, and what the Eye says of a fault stays.</summary>
    [TestCase("FindEvents", "That didn't work")]
    [TestCase("eye_camera_set_pan", "Error: Function failed. Exception: The disk is C:\\secret")]
    public async Task ABrokenTool_SaysSoPlainly(string name, string begins)
    {
        var broken = AIFunctionFactory.Create(string () => throw new IOException("The disk is C:\\secret"), name);

        var (answer, _) = await CallAsync(broken, "{}");

        Assert.That(answer, Does.StartWith(begins));
    }

    /// <summary>The log has what the model and the person don't read, once.</summary>
    [Test]
    public async Task TheLog_HasTheRest()
    {
        var (_, log) = await CallAsync(Find, """{"words":["dog"]}""");

        Assert.That(log.Single(), Does.Contain("FindEvents").And.Contain("ArgumentException"));
    }

    /// <summary>One message through the framework's own loop, with a model that calls the tool once.</summary>
    private static async Task<(string? Answer, IReadOnlyList<string> Log)> CallAsync(AIFunction tool, string written)
    {
        var model = new OneCall(tool.Name, JsonSerializer.Deserialize<Dictionary<string, object?>>(written)!);
        var log = new KeptLog();
        using var loop = new ChatClientBuilder(new ModelViewClient(model, TimeProvider.System, () => log))
            .UseFunctionInvocation(NullLoggerFactory.Instance, client => client.IncludeDetailedErrors = true).Build();

        await loop.GetResponseAsync("what happened today", new ChatOptions { Tools = [tool] });

        return (model.Answer, log.Lines);
    }

    private sealed class KeptLog : ILogger
    {
        public List<string> Lines { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Lines.Add(formatter(state, exception));
    }

    /// <summary>Calls one tool, and then keeps what came of it.</summary>
    private sealed class OneCall(string tool, Dictionary<string, object?> arguments) : IChatClient
    {
        public string? Answer { get; private set; }

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            Answer = messages.SelectMany(message => message.Contents).OfType<FunctionResultContent>().LastOrDefault()
                ?.Result?.ToString();
            AIContent next = Answer is null
                ? new FunctionCallContent("call_1", tool, arguments)
                : new TextContent("Done.");
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, [next])));
        }

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            var response = await GetResponseAsync(messages, options, cancellationToken);
            foreach (var update in response.ToChatResponseUpdates())
                yield return update;
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
