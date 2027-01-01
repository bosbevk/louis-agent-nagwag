using Nagwag.Bench.Cli.Telling.Drawing.Answers;

namespace Nagwag.Bench.Cli.Telling.Drawing.Room;

/// <summary>
/// The empty row right over "You:", which the next line of ours takes the place of. The framework writes rows under
/// "You:" and goes back up, so this follows the cursor to know whether that row can still be found.
/// </summary>
internal sealed class RoomOverYou
{
    /// <summary>How many rows the cursor is below the one of "You:"; none when there is no such empty row.</summary>
    private int? _below;

    /// <summary>Whether we wrote the empty row, and not the framework at the end of its opening.</summary>
    private bool _isOurs;

    /// <summary>How many rows were ended with nothing written since.</summary>
    private int _ended;

    /// <summary>Whether the cursor stands right under the empty row, and these rows may take its place.</summary>
    public bool GivesWayTo(string rows) =>
        _below == 0 && (_isOurs || rows.StartsWith(Environment.NewLine, StringComparison.Ordinal));

    /// <summary>"You:" comes next.</summary>
    /// <param name="isOurs">Whether we have just written the empty row.</param>
    /// <param name="isFree">Whether an empty row of the framework's may go too.</param>
    public void Put(bool isOurs, bool isFree)
    {
        // "You:" is drawn again and again, and the row above it stays whose it was.
        if (isOurs || (isFree && _ended > 1)) (_below, _isOurs) = (0, isOurs);
    }

    /// <summary>Something else stands there now.</summary>
    public void Forget() => (_below, _ended) = (null, 0);

    /// <summary>
    /// Follows the cursor through what is written. After a person's Enter nothing goes back up, so the row is lost.
    /// </summary>
    public void Follow(string text)
    {
        for (var at = 0; at < text.Length;)
        {
            var end = text[at] is '\e' ? ScreenCodes.FindEnd(text, at) : at + 1;
            var up = ScreenCodes.CountRowsUp(text[at..end]);
            _below += text[at] is '\n' ? 1 : -up;
            _ended = text[at] switch
            {
                '\n' => _ended + 1,
                '\r' => _ended,
                '\e' when up == 0 => _ended,
                _ => 0
            };
            at = end;
        }
    }
}
