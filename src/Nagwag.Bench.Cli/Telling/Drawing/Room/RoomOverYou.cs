using Nagwag.Bench.Cli.Telling.Drawing.Answers;

namespace Nagwag.Bench.Cli.Telling.Drawing.Room;

/// <summary>
/// The empty row of ours right over "You:", which the next line of ours takes the place of. The framework writes rows
/// under "You:" and goes back up, so this follows the cursor to know whether that row can still be found.
/// </summary>
internal sealed class RoomOverYou
{
    /// <summary>How many rows the cursor is below the one of "You:"; none when there is no such empty row.</summary>
    private int? _below;

    /// <summary>Whether the cursor stands in the row right under it.</summary>
    public bool IsRightAbove => _below == 0;

    /// <summary>It has just been written, and "You:" comes next.</summary>
    public void Put() => _below = 0;

    /// <summary>Something else stands there now.</summary>
    public void Forget() => _below = null;

    /// <summary>
    /// Follows the cursor through what is written. After a person's Enter nothing goes back up, so the row is lost.
    /// </summary>
    public void Follow(string text)
    {
        for (var at = 0; at < text.Length;)
        {
            var end = text[at] is '\e' ? ScreenCodes.FindEnd(text, at) : at + 1;
            _below += text[at] is '\n' ? 1 : -ScreenCodes.CountRowsUp(text[at..end]);
            at = end;
        }
    }
}
