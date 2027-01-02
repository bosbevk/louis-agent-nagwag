namespace Nagwag.Bench.Cli.Telling.Drawing.Answers;

/// <summary>
/// The sentence of an answer that is being written, kept so that it can be taken back and written again whole.
/// </summary>
internal sealed class OpenSentence
{
    /// <summary>What may stand between the last mark of a sentence and the space after it.</summary>
    private static readonly char[] Closers = ['"', '\'', '”', '’', ')', ']', '*', '_', '`'];

    private readonly List<Word> _words = [];

    /// <summary>Where it began; none while no sentence is open.</summary>
    public Place? Start { get; private set; }

    /// <summary>
    /// Whether the last word ended it, as far as that can be known before the next word. The number of a line in a list
    /// ends nothing.
    /// </summary>
    private bool IsOver => _words is [.., var last] &&
                           last.Text.TrimEnd(Closers) is [.. var before, '.' or '!' or '?' or '…'] &&
                           !(_words.Count == 1 && before.All(char.IsAsciiDigit));

    /// <summary>A sentence begins here, unless one is open.</summary>
    public void Begin(Place here) => Start ??= here;

    /// <summary>Keeps a word of it.</summary>
    public void Add(Word word) => _words.Add(word);

    /// <summary>
    /// Whether the next word belongs to another sentence. After "e.g." comes a small letter, so that one goes on.
    /// </summary>
    public bool EndsBefore(string next) => IsOver && !(next.Length > 0 && char.IsLower(next[0]));

    /// <summary>
    /// Whether it can be taken back from this row: its first row is still in the window, which has kept its width.
    /// </summary>
    public bool CanBeTakenBack(int row, (int? Width, int? Height) window) =>
        Start is { } start && start.Width == window.Width && (row == start.Row || row - start.Row < window.Height);

    /// <summary>Forgets it, and gives back its words.</summary>
    public IReadOnlyList<Word> Take()
    {
        Word[] words = [.. _words];
        _words.Clear();
        Start = null;
        return words;
    }

    /// <summary>One word as it was written: the spaces before it, and its colour.</summary>
    internal readonly record struct Word(string Text, int Spaces, string Ink);

    /// <summary>A place on the screen, and what was still due there.</summary>
    /// <param name="Row">Its row, counted from where the program began.</param>
    /// <param name="Column">How many cells stand before it.</param>
    /// <param name="Width">How wide the window was, since another width puts every row elsewhere.</param>
    /// <param name="NeedsLabel">Whether the label comes first.</param>
    /// <param name="IsBroken">Whether a row that begins here goes on with the line before it.</param>
    internal sealed record Place(int Row, int Column, int? Width, bool NeedsLabel, bool IsBroken)
    {
        /// <summary>The code that goes back here from this row, and clears all that comes after.</summary>
        public string BackFrom(int row) =>
            $"{(row > Row ? $"\e[{row - Row}A" : "")}\r{(Column > 0 ? $"\e[{Column}C" : "")}\e[0J";
    }
}
