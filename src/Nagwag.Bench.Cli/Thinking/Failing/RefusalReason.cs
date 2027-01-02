using System.Text.Json;
using System.Text.RegularExpressions;
using Anthropic.Exceptions;

namespace Nagwag.Bench.Cli.Thinking.Failing;

/// <summary>Claude's own reason for turning a request down, made fit for the log.</summary>
internal static partial class RefusalReason
{
    private const int Longest = 400;

    /// <summary>
    /// The reason in this failure; empty when it is no refusal of Claude's. What it quotes is left out, since that
    /// could be of the chat, and so is anything like a key.
    /// </summary>
    public static string Of(Exception failure)
    {
        for (var one = failure; one is not null; one = one.InnerException)
        {
            if (one is not AnthropicApiException refused) continue;

            var reason = Quoted.Replace(Read(refused.ResponseBody), Leave).ReplaceLineEndings(" ");
            return reason.Length > Longest ? reason[..Longest] : reason;
        }

        return "";
    }

    /// <summary>What stands for a quote: a field's own name as it is, anything else left out.</summary>
    private static string Leave(Match quote) => quote.Groups["field"].Success ? quote.Value : "[...]";

    /// <summary>The message in an error's body; empty when the body has another shape.</summary>
    private static string Read(string? body)
    {
        try
        {
            using var json = JsonDocument.Parse(body ?? "");
            return json.RootElement.GetProperty("error").GetProperty("message").GetString() ?? "";
        }
        catch (Exception broken) when (broken is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return "";
        }
    }

    /// <summary>Words in quotes or backticks, of which a field's name is one word, and a key.</summary>
    [GeneratedRegex("""
        "[^"]*"?|(?<!\w)'[^']*(?:'(?!\w)|$)|`(?<field>[\w.]+)`|`[^`]*`?|\bsk-[\w-]+
        """, RegexOptions.CultureInvariant)]
    private static partial Regex Quoted { get; }
}
