using Nagwag.Packs.Watch.Movements.Waking.Lines;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Telling.Kinds;
using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;

namespace Nagwag.Packs.Watch.Telling.Sources;

/// <summary>
/// Stands between the sensors' own news and the person. While the AI looks after what moved, a movement's line is held:
/// dropped once a photo of it was seen, and shown as soon as nobody can look. All else is shown as it comes.
/// </summary>
/// <remarks>Somebody noticed always reaches the person, by this line or by the AI's, never by neither.</remarks>
/// <param name="show">Where a line goes. It never waits.</param>
internal sealed class MovementLines(Action<News> show) : IHeldLines
{
    private readonly Lock _gate = new();
    private readonly List<News> _held = [];

    /// <summary>The movements the last turn saw, whose other sensor may still join them.</summary>
    private HashSet<DateTimeOffset> _seen = [];

    private bool _looksAfter;
    private bool _quiet;

    /// <summary>Hands on this news, or holds it.</summary>
    public void Tell(News news)
    {
        lock (_gate)
        {
            var isMovement = news.Kind is MotionNoticed or RadarNoticed or BothNoticed;
            // In quiet the chat's own door drops it, and nothing of it may come back later.
            if (!isMovement || !_looksAfter || _quiet) show(news);
            else if (!_seen.Contains(news.When)) _held.Add(news);
        }
    }

    /// <inheritdoc />
    public void LookAfter()
    {
        lock (_gate) _looksAfter = true;
    }

    /// <inheritdoc />
    public void Saw(IReadOnlyList<Moved> moved)
    {
        lock (_gate)
        {
            _seen = [.. moved.Select(one => one.At)];
            _held.RemoveAll(news => _seen.Contains(news.When));
            _looksAfter = true;
        }
    }

    /// <inheritdoc />
    public void GiveUp()
    {
        lock (_gate)
        {
            _looksAfter = false;
            ShowHeld();
        }
    }

    /// <inheritdoc />
    public void ShowHeld()
    {
        lock (_gate)
        {
            foreach (var news in _held)
            {
                try
                {
                    show(news);
                }
                catch (Exception)
                {
                    // This line alone is lost. The log has had the movement.
                }
            }

            _held.Clear();
        }
    }

    /// <inheritdoc />
    public void SetQuiet(bool quiet)
    {
        lock (_gate)
        {
            _quiet = quiet;
            if (quiet) _held.Clear();
        }
    }
}
