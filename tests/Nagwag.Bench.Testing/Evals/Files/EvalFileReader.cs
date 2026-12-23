using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Testing.Messages;
using Nagwag.Bench.Testing.Messages.Holes.Files;

namespace Nagwag.Bench.Testing.Evals.Files;

/// <summary>
/// Reads an eval file, and refuses a wrong one at its first fault, saying where it is and what is wrong.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0134-an-eval-is-one-file-of-conversations.md">the framework's ADR 0134: an eval is one file of conversations</seealso>
public static class EvalFileReader
{
    /// <summary>What the serializer puts between its reason and the place, which a fault here tells first.</summary>
    private const string BeforeThePlace = " Path: ";

    /// <summary>Where the bench's own eval is, in the command line's folder, beside the voice it measures.</summary>
    private static readonly string BenchFile = Path.Combine("agents", "bench", "bench.eval.json");

    /// <summary>The bench's own eval, as it stands in the repository.</summary>
    public static EvalFile ReadBench() => Read(File.ReadAllText(BenchProgram.PathOf(BenchFile)));

    /// <summary>The eval this text holds.</summary>
    public static EvalFile Read(string json)
    {
        // A text that is only "null" is an eval with nothing in it.
        var file = Deserialize(json) ?? new EvalFile([]);
        if (EvalFileFaults.FindFirst(file) is { } fault)
            throw new EvalFileException(MessageText.Format(EvalFileText.FaultOfMeaning, fault));

        return file;
    }

    /// <summary>The records the text spells, before anyone looks at what they mean.</summary>
    private static EvalFile? Deserialize(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<EvalFile>(json, EvalJson.Options);
        }
        catch (JsonException wrong)
        {
            // Its lines count from zero, a person's from one.
            var fault = new FaultOfShapeHoles(wrong.Path ?? "$", (wrong.LineNumber ?? 0) + 1,
                wrong.Message.Split(BeforeThePlace)[0]);
            throw new EvalFileException(MessageText.Format(EvalFileText.FaultOfShape, fault), wrong);
        }
    }
}
