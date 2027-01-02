using Nagwag.Bench.Cli.Telling.Drawing;

namespace Nagwag.Bench.Cli.Telling.Blocks;

/// <summary>
/// What a sensor noticed, held for a moment so that its photo's answer can stand in the same lines. Whoever gave it can
/// still change it, as they could on a screen that holds it back. Only one thread may use it.
/// </summary>
/// <param name="text">What it says.</param>
/// <param name="at">When the sensor noticed it.</param>
/// <param name="wait">What ends the holding.</param>
internal sealed class HeldNotice(ChatText text, DateTimeOffset at, IDisposable wait)
{
    private Func<ChatText, bool>? _replace;
    private bool _isHeld = true;

    /// <summary>When the sensor noticed it.</summary>
    public DateTimeOffset At => at;

    /// <summary>Whether it still is what one event's sensors noticed, and nothing was added that can't wait.</summary>
    public bool IsOneNotice => text.Voice is ChatVoice.Sensor && !text.Words.Contains('\n');

    /// <summary>Whether it was there from the sensors' first reading on.</summary>
    public bool IsFromTheStart => text.IsFromTheStart;

    /// <summary>Puts this in its place, and says no once the person could see it.</summary>
    public bool TryReplace(ChatText next)
    {
        if (!_isHeld) return _replace?.Invoke(next) ?? false;

        text = next;
        return true;
    }

    /// <summary>Ends the holding, with these words now part of another text.</summary>
    public string Take()
    {
        _isHeld = false;
        wait.Dispose();
        return text.Words.TrimEnd('.');
    }

    /// <summary>Ends the holding by showing it as it is.</summary>
    public void Show(ShowLine show)
    {
        _isHeld = false;
        wait.Dispose();
        _replace = show(text);
    }
}
