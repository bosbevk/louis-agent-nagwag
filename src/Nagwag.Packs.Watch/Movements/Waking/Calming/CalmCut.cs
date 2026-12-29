namespace Nagwag.Packs.Watch.Movements.Waking.Calming;

/// <summary>What is left of an answer once its calming words are out.</summary>
/// <param name="Said">The words that are left; empty when there were no others.</param>
/// <param name="WasCut">Whether anything was taken out.</param>
/// <param name="MayHaveLostNews">
/// Whether a whole sentence went that said more than calming words, so the program has to tell the look itself.
/// </param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record CalmCut(string Said, bool WasCut, bool MayHaveLostNews);
