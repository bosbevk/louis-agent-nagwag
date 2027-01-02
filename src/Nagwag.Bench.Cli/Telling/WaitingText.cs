using Nagwag.Bench.Cli.Telling.Drawing;

namespace Nagwag.Bench.Cli.Telling;

/// <summary>
/// The last text the door gave, which the screen may still hold back, as it does while a question is open. Only one
/// thread may use it.
/// </summary>
internal sealed class WaitingText(ShowLine show)
{
    private Func<ChatText, bool>? _replace;
    private ChatText _text = "";

    /// <summary>Whether it still waits. The screen is asked with the same words, so nothing it says changes.</summary>
    public bool IsWaiting() => TryReplace(_text);

    /// <summary>Gives the screen a new text, which is the last one from now on.</summary>
    public void Show(ChatText text)
    {
        // First, or a screen that breaks here leaves the text before it looking as if it could be replaced.
        _replace = null;
        _text = text;
        _replace = show(text);
    }

    /// <summary>Puts these words in its place. It says no once the person could see it.</summary>
    public bool TryReplace(ChatText text)
    {
        if (_replace is not { } replace || !replace(text)) return false;
        _text = text;
        return true;
    }

    /// <summary>Leaves what stands there alone from now on, however long it still waits.</summary>
    public void LetGo() => _replace = null;
}
