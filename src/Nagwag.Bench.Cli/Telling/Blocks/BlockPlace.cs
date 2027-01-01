using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake;
using Nagwag.Bench.Cli.Messages.Awake.Blocks;
using Nagwag.Bench.Cli.Messages.Awake.Blocks.Holes;
using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Telling.Drawing;

namespace Nagwag.Bench.Cli.Telling.Blocks;

/// <summary>
/// Decides what stands under what on the screen: a photo's lines under what the sensor noticed, and an answer under its
/// photo. Whatever the sensors noticed is never lost, and never held longer than a moment. Only one thread may use it.
/// </summary>
/// <param name="show">Where a text goes.</param>
/// <param name="clock">The time.</param>
/// <param name="take">Has that one thread do something later.</param>
internal sealed class BlockPlace(ShowLine show, TimeProvider clock, Action<Action> take)
{
    /// <summary>
    /// How long a sensor's line waits for its photo's answer, which decides whether there is anything new. After that
    /// it is shown whatever happens.
    /// </summary>
    internal static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(10);

    /// <summary>How long what was told of who is there stands, however often a sensor notices something.</summary>
    internal static readonly TimeSpan ToldStandsFor = TimeSpan.FromMinutes(10);

    private HeldNotice? _notice;

    /// <summary>The photo whose lines stand last on the screen; none once something else was said.</summary>
    private PhotoHead? _standing;

    /// <summary>The time that photo's words stand behind; none when they stand under rows of it.</summary>
    private string? _above;

    /// <summary>When the sensor noticed what stands last on the screen alone; none for all else.</summary>
    private DateTimeOffset? _noticedLast;

    /// <summary>The newest photo with an answer, and its words for nobody; none when somebody may be there.</summary>
    private (PhotoHead Head, string? Nobody)? _answered;

    /// <summary>How many people both saw in the newest photo; none when they didn't agree, or saw nobody.</summary>
    private int? _people;

    /// <summary>The rows of a photo that shows nothing new, kept for when an answer about it still comes.</summary>
    private (PhotoHead Head, ChatText Rows)? _same;

    /// <summary>The newest time on the screen.</summary>
    private DateTimeOffset _newest;

    /// <summary>Who is there, by the last thing told, and when that was.</summary>
    private (WhoIsThere Who, long At) _told;

    /// <summary>Whether photos follow what the sensors notice, so their lines wait for them.</summary>
    public bool AwaitsPhotos { get; set; }

    /// <summary>Shows a text of no photo, or holds what a sensor noticed until its photo is known.</summary>
    public Func<ChatText, bool>? Show(ChatText text)
    {
        Release();
        if (!AwaitsPhotos || text.NoticedAt is not { } at) return ShowAlone(text);

        // It comes late now and then, when the photo that was taken for it has had its answer.
        if (_answered is var (head, nobody) && at <= head.PhotoAt)
        {
            if (nobody is not null) EndNotice(head, text.Words.TrimEnd('.'), nobody);
            return _ => false;
        }

        // It may have waited for a look already, and that counts.
        var left = LongestWait - (clock.GetUtcNow() - at);
        var due = TimeSpan.FromTicks(Math.Clamp(left.Ticks, 0, LongestWait.Ticks));
        HeldNotice? notice = null;
        var wait = clock.CreateTimer(_ => take(() => Release(notice)), null, due, Timeout.InfiniteTimeSpan);
        _notice = notice = new HeldNotice(text, at, wait);
        return next =>
        {
            if (!notice.TryReplace(next)) return false;
            // A sensor that was lost, say, is told at once.
            if (!notice.IsOneNotice) Release(notice);
            return true;
        };
    }

    /// <summary>Shows these lines of a photo where they belong.</summary>
    public void ShowOf(PhotoHead head, ChatText text)
    {
        var noticed = _notice is { } notice && notice.At <= head.PhotoAt ? notice : null;
        var isFound = text.Hangs;
        if (head.EndsNotice || isFound) _answered = (head, head.EndsNotice ? text.Words : null);
        if (head.EndsNotice)
        {
            if (noticed is not null) _notice = null;
            EndNotice(head, noticed?.Take(), text.Words);
            return;
        }

        if (isFound && ShowsTheSame(head))
        {
            _same = (head, _same is var (same, rows) && same.Number == head.Number
                ? text with { Words = $"{rows.Words}\n{text.Words}" }
                : text);
            return;
        }

        // What it is about comes first, now that there is something to say of it after all.
        if (_same is var (earlier, held) && earlier.Number == head.Number)
        {
            _same = null;
            ShowOf(head with { People = null }, held);
            noticed = null;
        }

        var hangs = _standing?.Number == head.Number || (isFound && _noticedLast <= head.PhotoAt);
        // With no sensor's words behind it the time would stand there alone, so what is said of the photo stands there.
        if (isFound && noticed is null && !hangs) return;

        if (isFound) _people = head.People;
        if (noticed is not null) _notice = null;
        if (noticed is not null && isFound)
        {
            text = text with { Words = $"{noticed.Take()}\n{text.Words}", Hangs = false, Voice = ChatVoice.Sensor };
        }
        else
        {
            noticed?.Show(show);
            // One that comes late has no time of its own, so the times on the screen never run backwards.
            var isTimed = noticed is null && !hangs && head.PhotoAt >= _newest;
            var alone = Alone(head, text);
            var above = noticed is null && _standing?.Number == head.Number ? _above : null;
            text = isTimed
                ? alone
                : text with
                {
                    Hangs = true,
                    Alone = alone.Words,
                    Under = isFound ? null : above
                };
            _above = isTimed ? head.Time : above;
        }

        // Under a helper's rows the words begin where those rows do.
        if (isFound) _above = null;
        show(text);
        (_standing, _noticedLast) = (head, null);
        NoteTime(head.PhotoAt);
        Remember(text.Leaves);
    }

    /// <summary>Whether this photo only shows the people again whom the person read of in the last one.</summary>
    private bool ShowsTheSame(PhotoHead head) => head.People is { } people && people == _people &&
                                                 Known is WhoIsThere.Somebody && _standing?.Number != head.Number;

    private void NoteTime(DateTimeOffset? at) => _newest = at > _newest ? at.Value : _newest;

    /// <summary>Shows what still waits.</summary>
    public void Release() => Release(_notice);

    /// <summary>Who is there as the person knows it, unless they read that long ago.</summary>
    private WhoIsThere Known => clock.GetElapsedTime(_told.At) < ToldStandsFor ? _told.Who : WhoIsThere.Unsaid;

    private void Remember(WhoIsThere who) => _told = (who, clock.GetTimestamp());

    /// <summary>
    /// Says that nobody is there behind what the sensor noticed, once until there is something else. After somebody was
    /// told of it says nothing, since only a line that they are gone may end that.
    /// </summary>
    private void EndNotice(PhotoHead head, string? noticed, string nobody)
    {
        _people = null;
        if (noticed is null)
        {
            // The sensor's line stands there already, and the same again would say nothing new.
            if (_noticedLast <= head.PhotoAt && Known is WhoIsThere.Unsaid) Remember(WhoIsThere.Nobody);
            return;
        }

        if (Known is not WhoIsThere.Unsaid) return;

        var ended = new NoticedNobodyHoles(noticed, nobody);
        show(new ChatText(MessageText.Format(BlockUserText.NoticedNobody, ended)) { Voice = ChatVoice.Sensor });
        (_standing, _noticedLast) = (head, null);
        Remember(WhoIsThere.Nobody);
    }

    /// <summary>The same lines with their photo's time, for a place where nothing says it yet.</summary>
    private static ChatText Alone(PhotoHead head, ChatText text)
    {
        if (text.Hangs) return text with { Words = $"{head.Time}\n{text.Words}", Hangs = false };

        var told = new ToldHoles(head.Time, text.Words);
        return text with { Words = MessageText.Format(AwakeUserText.Told, told) };
    }

    private Func<ChatText, bool>? ShowAlone(ChatText text)
    {
        (_standing, _noticedLast, _people) = (null, null, null);
        NoteTime(text.At);
        Remember(text.Leaves);
        return show(text);
    }

    private void Release(HeldNotice? notice)
    {
        if (notice is null || notice != _notice) return;

        _notice = null;
        // Its photo has come, and shows only those the person knows to be there.
        if (_same is var (same, _) && notice.At <= same.PhotoAt && Known is WhoIsThere.Somebody)
        {
            notice.Take();
            return;
        }

        notice.Show(show);
        (_standing, _noticedLast) = (null, notice.At);
        NoteTime(notice.At);
        // Its photo may still come, and says whether nobody is there after all.
        if (Known is WhoIsThere.Nobody) Remember(WhoIsThere.Unsaid);
    }
}
