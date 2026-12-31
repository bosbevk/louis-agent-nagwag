namespace Nagwag.Bench.Cli.Telling.Blocks;

/// <summary>What stands above the lines of one photo, and again once something else was said in between.</summary>
/// <param name="Number">Which photo of this chat it is.</param>
/// <param name="Words">Its time and its number, as the person reads them.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record PhotoHead(int Number, string Words);
