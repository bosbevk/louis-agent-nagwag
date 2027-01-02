using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.ModelView.Claims;

namespace Nagwag.Bench.Cli.ModelView;

/// <summary>
/// A model's client whose answers in the chat call nobody by a number, such as "man 1". The number is the program's
/// own, and the person knows that man by what he wears.
/// </summary>
/// <remarks>
/// Decorator (Gang of Four), as <see cref="DelegatingChatClient"/> is made for. It stands around
/// <see cref="ClaimGuardClient"/>, which lets whole sentences through, so a name is never cut in two here.
/// </remarks>
/// <param name="inner">The client whose answers come a sentence at a time.</param>
/// <param name="nameByClothes">Writes these words with everybody called by their clothes.</param>
internal sealed class WornNamesClient(IChatClient inner, Func<string, string> nameByClothes)
    : DelegatingChatClient(inner)
{
    /// <inheritdoc />
    public override async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var response = await base.GetResponseAsync(messages, options, cancellationToken);
        if (!ChatTurn.IsOfChat(options)) return response;

        var answer = new Answer(nameByClothes);
        foreach (var message in response.Messages) message.Contents = [.. message.Contents.Select(answer.Rename)];
        return response;
    }

    /// <inheritdoc />
    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var answer = ChatTurn.IsOfChat(options) ? new Answer(nameByClothes) : null;
        await foreach (var update in base.GetStreamingResponseAsync(messages, options, cancellationToken))
        {
            if (answer is not null) update.Contents = [.. update.Contents.Select(answer.Rename)];
            yield return update;
        }
    }

    /// <summary>One answer as it comes, since how somebody is called hangs on who was named before them.</summary>
    /// <param name="nameByClothes">Writes these words with everybody called by their clothes.</param>
    private sealed class Answer(Func<string, string> nameByClothes)
    {
        private string _written = "";

        /// <summary>This piece, or words in its place that name nobody by a number.</summary>
        public AIContent Rename(AIContent piece)
        {
            if (piece is not TextContent { Text: var words }) return piece;

            var before = nameByClothes(_written);
            _written += words;
            // Words without a figure hold no such name, and stay just as the model wrote them.
            if (!words.Any(char.IsAsciiDigit)) return piece;

            // All of it is written anew, and what the person has of it already is taken off.
            var all = nameByClothes(_written);
            return new TextContent(all.StartsWith(before, StringComparison.Ordinal)
                ? all[before.Length..]
                : nameByClothes(words));
        }
    }
}
