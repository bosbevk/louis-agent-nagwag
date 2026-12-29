namespace Nagwag.Packs.Watch.Marks.Checking;

/// <summary>
/// A place as a model says it: whole numbers in its own scale over the whole picture, from the top left corner. Any of
/// them may be missing. The left and top edges are in the place, and the right and bottom ones are just past it.
/// </summary>
/// <param name="Left">Where it starts across.</param>
/// <param name="Top">Where it starts down.</param>
/// <param name="Right">Where it ends across.</param>
/// <param name="Bottom">Where it ends down.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record SaidPlace(int? Left, int? Top, int? Right, int? Bottom);
