using System.Text.Json;
using System.Text.Json.Nodes;
using Nagwag.Packs.Watch.Reading.CloseUps;
using static Nagwag.Packs.Watch.Reading.Story.StoryForm;

namespace Nagwag.Packs.Watch.Reading.Story.Parsing;

/// <summary>
/// The fields that ask for people a second time: a word for each close-up where some go along, and else whether there
/// is anybody. A model that leaves one out has no second opinion, which is no fault.
/// </summary>
internal static class OpinionFields
{
    /// <summary>The most letters of what a model says is there.</summary>
    private const int MostLetters = 120;

    private static readonly string CloseUps = NameOf(nameof(Answer.Closeups));
    private static readonly string What = NameOf(nameof(Answer.What));
    private static readonly string Somebody = NameOf(nameof(Answer.Somebody));

    /// <summary>
    /// Leaves in a form what is asked with this many close-ups: a word for each and what is there, or with none only
    /// whether there is anybody.
    /// </summary>
    public static void Fit(JsonObject form, int closeUps)
    {
        if (closeUps == 0)
        {
            TakeOut(form, CloseUps, What);
            return;
        }

        TakeOut(form, Somebody);
        var words = form["properties"]![CloseUps]!.AsObject();
        (words["minItems"], words["maxItems"]) = (closeUps, closeUps);
    }

    /// <summary>What an answer says of it. A word that is none of the form's is unclear.</summary>
    public static SecondOpinion Read(JsonElement root, FormFields fields)
    {
        IReadOnlyList<CloseUpSeen> closeUps =
            root.TryGetProperty(CloseUps, out var words) && words.ValueKind is JsonValueKind.Array
                ? [.. words.EnumerateArray().Select(word => FormFields.ChoiceIn(word, CloseUpSeen.Unclear))]
                : [];
        var isAnybody = root.TryGetProperty(Somebody, out _) ? fields.FindChoice<SomebodySeen>(root, Somebody) : null;
        return new SecondOpinion(closeUps, isAnybody, fields.FindWords(root, What, MostLetters) ?? "");
    }
}
