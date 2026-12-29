using System.Text;
using System.Text.Json;

namespace Nagwag.Packs.Watch.Reading.Story.Parsing;

/// <summary>
/// Opens the form in a model's answer as far as it came through whole. Words round it are left out, and one that broke
/// off or is broken halfway ends after its last whole part.
/// </summary>
internal static class AnswerJson
{
    /// <summary>The form, and whether it broke off; none when there is no form.</summary>
    public static (JsonDocument? Form, bool IsCut) Open(string answer)
    {
        var start = answer.IndexOf('{');
        if (start < 0) return (null, false);

        var bytes = Encoding.UTF8.GetBytes(answer[start..]);
        var (length, closing) = FindWholePart(bytes);
        var whole = Encoding.UTF8.GetString(bytes, 0, length) + closing;
        return (JsonDocument.Parse(whole), closing.Length > 0);
    }

    /// <summary>
    /// How many of these bytes are whole, and what closes them; closed by nothing when the form came to its own end.
    /// </summary>
    private static (int Length, string Closing) FindWholePart(byte[] bytes)
    {
        var (length, closing, inside) = (1, "}", "}");
        // It is told that more may come, so it reads up to where the answer broke off.
        var reader = new Utf8JsonReader(bytes, isFinalBlock: false, state: default);
        try
        {
            while (reader.Read())
            {
                var (token, depth) = (reader.TokenType, reader.CurrentDepth);
                if (token is JsonTokenType.EndObject && depth == 0) return ((int)reader.BytesConsumed, "");
                if (token is JsonTokenType.PropertyName || depth is 0 or > 2) continue;

                var opens = token is JsonTokenType.StartObject or JsonTokenType.StartArray;
                // An entry that only just begins isn't whole, and one of the form's own lists may be empty so far.
                if (depth == 2 && (opens || inside == "}}")) continue;

                if (opens) inside = token is JsonTokenType.StartArray ? "]}" : "}}";
                (length, closing) = ((int)reader.BytesConsumed, depth == 2 || opens ? inside : "}");
            }
        }
        catch (JsonException)
        {
            // What came before the mistake still counts.
        }

        return (length, closing);
    }
}
