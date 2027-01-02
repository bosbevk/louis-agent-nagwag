using System.Runtime.CompilerServices;
using LouisAgent.Core.Config;
using LouisAgent.Core.Llm.Providers;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.Awake;
using Nagwag.Bench.Cli.Thinking;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Looks;

namespace Nagwag.Bench.Cli.Tests.ModelView;

/// <summary>An answer in the chat calls nobody "man 1": the person reads their clothes.</summary>
public sealed class WornNamesClientTests
{
    private static readonly ListedPerson[] Known =
    [
        new(1, PersonWord.Man, new PersonLooks(ClothingKind.Coat, ClothingColour.Black, HatKind.None, ShoeKind.Boots,
            CarriedThing.Bag))
    ];

    /// <summary>The name is changed also when it comes in pieces, and words without such a name stay.</summary>
    [TestCase("I could not tell what man 1 was holding.",
        "I could not tell what the man in the black coat was holding.")]
    [TestCase("Man 1 left. Then man 1 came back.",
        "The man in the black coat left. Then the man came back.")]
    [TestCase("Person 2 left. Then person 3 came.", "Somebody left. Then somebody else came.")]
    [TestCase("I saw woman 4 there.", "I saw the woman there.")]
    [TestCase("I saw person 2 there.", "I saw somebody there.")]
    [TestCase("It was 18:20, and 2 cars stood there.", "It was 18:20, and 2 cars stood there.")]
    [TestCase("The man held a torch.", "The man held a torch.")]
    public async Task InTheChat_NobodyIsCalledByANumber(string written, string read)
    {
        Assert.That(await AskAsync(written, isChat: true, streams: true), Is.EqualTo(read));
        Assert.That(await AskAsync(written, isChat: true, streams: false), Is.EqualTo(read));
    }

    /// <summary>The watch's own turn keeps the numbers, since the program works with them there.</summary>
    [Test]
    public async Task InTheWatchsTurn_TheNumberStays([Values] bool streams)
    {
        Assert.That(await AskAsync("I see man 1.", isChat: false, streams), Is.EqualTo("I see man 1."));
    }

    /// <summary>What the person reads, asked through the program's own provider.</summary>
    private static async Task<string> AskAsync(string written, bool isChat, bool streams)
    {
        var provider = new UnshownThinkingProvider(new Lettering(written))
        {
            NameByClothes = words => AwakeWords.NameByClothes(words, Known)
        };
        using var client = provider.Create(new LlmOptions());
        var tool = AIFunctionFactory.Create(() => "", isChat ? nameof(PhotoTools.ShowPhoto) : "StayQuiet");
        var options = new ChatOptions { Tools = [tool] };
        if (!streams) return (await client.GetResponseAsync("what did he hold", options)).Text;

        var updates = await client.GetStreamingResponseAsync("what did he hold", options).ToListAsync();
        return string.Concat(updates.Select(update => update.Text));
    }

    /// <summary>A model that gives these words three letters at a time.</summary>
    private sealed class Lettering(string words) : ILlmProvider, IChatClient
    {
        public string Name => "lettering";

        public IChatClient Create(LlmOptions options) => this;

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, words)));

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            await Task.Yield();
            foreach (var piece in words.Chunk(3))
                yield return new ChatResponseUpdate(ChatRole.Assistant, new string(piece));
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
