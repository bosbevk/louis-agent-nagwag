namespace Nagwag.Packs.Watch.Photos.Showing;

/// <summary>
/// What already opened for the person's message, since a model may ask for the same thing twice. Whoever uses it does
/// so one call at a time.
/// </summary>
/// <param name="findMessage">Which message is being answered; none when nobody says, and then all counts anew.</param>
internal sealed class OncePerMessage(Func<string?> findMessage)
{
    private readonly HashSet<string> _opened = [];
    private string? _message;

    /// <summary>Whether this opened for the message that is being answered now.</summary>
    public bool Has(string what)
    {
        var message = findMessage();
        if (message is null || message != _message) _opened.Clear();
        _message = message;
        return _opened.Contains(what);
    }

    /// <summary>This opened for it.</summary>
    public void Note(string what) => _opened.Add(what);
}
