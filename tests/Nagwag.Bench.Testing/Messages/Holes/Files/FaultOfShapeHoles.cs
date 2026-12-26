using System.Text.Json;

namespace Nagwag.Bench.Testing.Messages.Holes.Files;

/// <summary>Where the file can't be read, as a path and a line, and why.</summary>
public sealed record FaultOfShapeHoles(string Place, long Line, string Reason)
{
    /// <summary>What the serializer puts between its reason and the place, which a fault tells first.</summary>
    private const string BeforeThePlace = " Path: ";

    /// <summary>What the serializer refused. Its lines count from zero, a person's from one.</summary>
    public static FaultOfShapeHoles Of(JsonException wrong) =>
        new(wrong.Path ?? "$", (wrong.LineNumber ?? 0) + 1, wrong.Message.Split(BeforeThePlace)[0]);
}
