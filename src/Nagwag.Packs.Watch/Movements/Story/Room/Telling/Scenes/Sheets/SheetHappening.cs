namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Sheets;

/// <summary>One happening in words.</summary>
/// <param name="Time">When, as the person reads times.</param>
/// <param name="Who">The id of whom it is about; empty for nobody.</param>
/// <param name="Words">What it was. It says itself when it only seems so.</param>
/// <param name="SaidBy">Who says so, by the name the JSON has for it.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SheetHappening(string Time, string Who, string Words, string SaidBy)
{
    /// <summary>All of it on one line.</summary>
    public string Tell() => $"{string.Join(' ', new[] { Time, Who, Words }.Where(part => part.Length > 0))}.";
}
