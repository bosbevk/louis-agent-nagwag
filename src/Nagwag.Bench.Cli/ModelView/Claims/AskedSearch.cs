using System.Text.Json;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.ModelView.Claims.Finding;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Tools;

namespace Nagwag.Bench.Cli.ModelView.Claims;

/// <summary>
/// The model's own search for kept photos, held to what the person typed. Asked for all photos with a car, a model
/// may look only for the silver sedan it remembers.
/// </summary>
internal static class AskedSearch
{
    /// <summary>What the search tool calls the words it looks for.</summary>
    private const string Words = "words";

    /// <summary>The words of a line that asks for every one there is.</summary>
    private static readonly string[] OfAll = ["all", "any", "every"];

    /// <summary>The words that point at somebody or something the chat told of, which only the model knows.</summary>
    private static readonly string[] Pointing = ["that", "this", "those", "these", "same", "him", "her", "them"];

    /// <summary>This content, where a search for all of something looks for the typed words too.</summary>
    public static AIContent Widen(AIContent content, AskedLine asked)
    {
        if (content is not FunctionCallContent { Name: nameof(KeptPhotoTools.ShowKeptPhotos) } call) return content;
        if (!asked.WantsPhotos || asked.Words.Length == 0 || !AsksForAll(asked.Line)) return content;

        // With no words every photo of that time opens, which leaves out none.
        var given = ReadWords(call);
        if (given.Length == 0 || given.Contains(asked.Words, StringComparer.OrdinalIgnoreCase)) return content;

        // Any one of the entries is enough, so an entry more never loses a photo.
        string[] both = [.. given, asked.Words];
        call.Arguments![Words] = both;
        return call;
    }

    private static bool AsksForAll(string line)
    {
        var words = line.ToLowerInvariant().Split([' ', ',', '.', '?', '!'], StringSplitOptions.RemoveEmptyEntries);
        return words.Any(OfAll.Contains) && !words.Any(Pointing.Contains);
    }

    /// <summary>The words the model looks for; none when it gave none, or something that is no list of words.</summary>
    private static string[] ReadWords(FunctionCallContent call)
    {
        object? words = null;
        call.Arguments?.TryGetValue(Words, out words);
        return words switch
        {
            JsonElement { ValueKind: JsonValueKind.Array } list when list.EnumerateArray().All(IsText) =>
                [.. list.EnumerateArray().Select(word => word.GetString()!)],
            IEnumerable<string> list => [.. list],
            _ => []
        };
    }

    private static bool IsText(JsonElement word) => word.ValueKind == JsonValueKind.String;
}
