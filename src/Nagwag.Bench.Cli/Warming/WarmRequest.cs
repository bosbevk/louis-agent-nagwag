using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.Messages.Warming;
using Nagwag.Bench.Cli.Starting.Models;

namespace Nagwag.Bench.Cli.Warming;

/// <summary>
/// The one thing the chosen model is asked so it is loaded before anybody comes, and stays loaded. It holds no photo,
/// nothing about the home and no tool.
/// </summary>
/// <param name="Messages">What is sent, none where the model's server loads it on an empty request.</param>
/// <param name="Options">How it is sent.</param>
internal sealed record WarmRequest(IReadOnlyList<ChatMessage> Messages, ChatOptions Options)
{
    /// <summary>
    /// What Ollama's API calls how long a model stays loaded after a request. Its client takes it from a request's
    /// added properties under this name.
    /// </summary>
    /// <seealso href="https://docs.ollama.com/faq">Ollama: preload a model, and keep_alive</seealso>
    private const string KeepAlive = "keep_alive";

    /// <summary>The request for a model of this provider, which is to stay loaded this long after it.</summary>
    public static WarmRequest For(ChatProvider provider, TimeSpan stayLoaded) =>
        provider.LoadsOnAnEmptyRequest ? Load(stayLoaded) : AskAWord();

    /// <summary>
    /// No message, so the server loads the model and makes no answer, and no option of the model's own, which would
    /// load it anew for the next look. What the server holds of the last look's prompt stays as it is.
    /// </summary>
    private static WarmRequest Load(TimeSpan stayLoaded) =>
        new([], new ChatOptions
        {
            AdditionalProperties = new AdditionalPropertiesDictionary
            {
                [KeepAlive] = $"{(long)stayLoaded.TotalSeconds}s"
            }
        });

    /// <summary>One word, and an answer of one token at most.</summary>
    private static WarmRequest AskAWord() =>
        new([new ChatMessage(ChatRole.User, MessageText.Format(WarmingPromptText.Ready))],
            new ChatOptions { MaxOutputTokens = 1 });
}
