using Microsoft.Extensions.AI;
using ChatCompletionOptions = OpenAI.Chat.ChatCompletionOptions;
using OpenAiFormat = OpenAI.Chat.ChatResponseFormat;

namespace Nagwag.Bench.Cli.Thinking.Forms;

/// <summary>
/// The client of a model on a server the person starts. It sends a form with its limits, such as how many entries a
/// list may have, and leaves the model no room to think before it fills the form in.
/// </summary>
/// <remarks>Decorator (Gang of Four), as <see cref="DelegatingChatClient"/> is made for.</remarks>
/// <param name="inner">The client that talks to the model.</param>
internal sealed class WholeFormClient(IChatClient inner) : DelegatingChatClient(inner)
{
    /// <summary>
    /// No line breaks between a form's fields, as the server writes it: they are a third of a short answer's time.
    /// </summary>
    private static readonly BinaryData OnOneLine = BinaryData.FromString("""[["\n",false],["\n\n",false]]""");

    /// <inheritdoc />
    public override Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default) =>
        base.GetResponseAsync(messages, SendWhole(options), cancellationToken);

    /// <summary>The same options, with the form as it is where there is one.</summary>
    private static ChatOptions? SendWhole(ChatOptions? options)
    {
        if (options is not { ResponseFormat: ChatResponseFormatJson { Schema: { } schema } form }) return options;

        var whole = options.Clone();
        // The usual way writes a list's limits as a remark, which the server doesn't hold the model to.
        whole.RawRepresentationFactory = client =>
        {
            var request = options.RawRepresentationFactory?.Invoke(client) as ChatCompletionOptions ?? new();
            request.ResponseFormat = OpenAiFormat.CreateJsonSchemaFormat(form.SchemaName ?? nameof(form),
                BinaryData.FromString(schema.GetRawText()));
            // Gemma may begin a thought even on a server started with "--reasoning off", and then no form holds it.
#pragma warning disable SCME0001 // The package's only way to send a field of the server's own.
            request.Patch.Set("$.thinking_budget_tokens"u8, 0);
            request.Patch.Set("$.logit_bias"u8, OnOneLine);
#pragma warning restore SCME0001
            return request;
        };
        return whole;
    }
}
