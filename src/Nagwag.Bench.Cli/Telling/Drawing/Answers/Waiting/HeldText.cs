namespace Nagwag.Bench.Cli.Telling.Drawing.Answers.Waiting;

/// <summary>A text that waits while the AI answers. It can be put in other words until it is shown.</summary>
/// <param name="text">The text.</param>
/// <param name="give">Gives it to the framework, once the answer is over.</param>
internal sealed class HeldText(ChatText text, Func<ChatText, Func<ChatText, bool>?> give)
{
    private volatile Func<ChatText, bool>? _replace;

    /// <summary>The text as it is now.</summary>
    public ChatText Text { get; private set; } = text;

    /// <summary>Whether it still waits here.</summary>
    public bool IsWaiting { get; set; } = true;

    /// <summary>When it began to wait, by its clock's own count.</summary>
    public long Since { get; set; }

    /// <summary>When it began to warn of something; none while it doesn't.</summary>
    public long? WarnsSince { get; set; }

    /// <summary>Puts this in its place while it waits here, and says whether there was still time for it.</summary>
    public bool TryChange(ChatText next)
    {
        if (IsWaiting) Text = next;
        return IsWaiting;
    }

    /// <summary>The same once the framework has it, which may still hold it back itself.</summary>
    public bool TryReplace(ChatText next) => _replace?.Invoke(next) ?? false;

    /// <summary>Gives it to the framework.</summary>
    public void Give() => _replace = give(Text);
}
