using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake;
using Nagwag.Bench.Cli.Messages.Awake.Blocks;
using Nagwag.Bench.Cli.Messages.Awake.Blocks.Holes;
using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Telling.Drawing;

namespace Nagwag.Bench.Cli.Telling.Blocks;

/// <summary>
/// Decides what stands under what on the screen: a photo's lines under what the sensor noticed, and an answer under its
/// photo. What the sensors noticed waits for its photo, and while the last word is that nobody is there it says nothing
/// new by itself: it then stands on the screen only once somebody is seen or a look fails. Only one thread may use it.
/// </summary>
/// <param name="show">Where a text goes.</param>
/// <param name="clock">The time.</param>
/// <param name="take">Has that one thread do something later.</param>
internal sealed class BlockPlace(ShowLine show, TimeProvider clock, Action<Action> take)
{
    /// <summary>
    /// How long a sensor's line waits for its photo's answer, which decides whether there is anything new. A look that
    /// waits for another one took eleven seconds on the real Eye.
    /// </summary>
    internal static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(20);

    /// <summary>How long what was told of who is there stands, however often a sensor notices something.</summary>
    internal static readonly TimeSpan ToldStandsFor = TimeSpan.FromMinutes(10);

    /// <summary>What the sensors noticed and waits for its photo, the oldest first, which alone is shown.</summary>
    private readonly List<HeldNotice> _notices = [];

    /// <summary>The newest photo of nobody that only one of the two looked at, for when no better one comes.</summary>
    private (PhotoHead Head, string Nobody)? _half;

    /// <summary>The newest time a block on the screen begins with.</summary>
    private DateTimeOffset _newest;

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

    /// <summary>Who is there, by the last thing told, and when that was.</summary>
    private (WhoIsThere Who, long At) _told;

    /// <summary>Whether photos follow what the sensors notice, so their lines wait for them.</summary>
    public bool AwaitsPhotos { get; set; }

    /// <summary>Shows a text of no photo, or holds what a sensor noticed until its photo is known.</summary>
    public Func<ChatText, bool>? Show(ChatText text)
    {
        if (!AwaitsPhotos || text.NoticedAt is not { } at)
        {
            // A line that passes by is no reason to say again that a sensor noticed something, and a warning is.
            if (Known is not WhoIsThere.Nobody || text.IsWarning) Release();
            return ShowAlone(text);
        }

        // It comes late now and then, when the photo that was taken for it has had its answer.
        if (_answered is var (head, nobody) && at <= head.PhotoAt)
        {
            if (nobody is not null && !text.IsFromTheStart) EndNotice(head, text.Words.TrimEnd('.'), nobody, at);
            return _ => false;
        }

        // It may have waited for a look already, and that counts.
        var left = LongestWait - (clock.GetUtcNow() - at);
        var due = TimeSpan.FromTicks(Math.Clamp(left.Ticks, 0, LongestWait.Ticks));
        HeldNotice? notice = null;
        ITimer? wait = null;
        wait = clock.CreateTimer(_ => take(() => EndWait(notice, wait)), null, Timeout.InfiniteTimeSpan,
            Timeout.InfiniteTimeSpan);
        notice = new HeldNotice(text, at, wait);
        _notices.Add(notice);
        wait.Change(due, Timeout.InfiniteTimeSpan);
        return next =>
        {
            if (!notice.TryReplace(next)) return false;
            // A sensor that was lost, say, is told at once.
            if (!notice.IsOneNotice) Release();
            return true;
        };
    }

    /// <summary>Shows these lines of a photo where they belong.</summary>
    public void ShowOf(PhotoHead head, ChatText text)
    {
        if (head is { EndsNotice: true, IsOfOne: true } && Known is WhoIsThere.Unsaid)
        {
            if (_half is not var (half, _) || half.PhotoAt < head.PhotoAt) _half = (head, text.Words);
            return;
        }

        var noticed = _notices is [var oldest, ..] && oldest.At <= head.PhotoAt ? oldest : null;
        var isFound = text.Hangs;
        // The answers don't come in the order of their photos.
        if ((head.EndsNotice || isFound) && !(head.PhotoAt < _answered?.Head.PhotoAt))
            _answered = (head, head.EndsNotice ? text.Words : null);
        if (head.EndsNotice)
        {
            EndUpTo(head, text.Words);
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
        TakeUpTo(head);
        if (noticed is not null) _newest = noticed.At;
        if (noticed is not null && isFound)
        {
            text = text with { Words = $"{noticed.Take()}\n{text.Words}", Hangs = false, Voice = ChatVoice.Sensor };
        }
        else
        {
            noticed?.Show(show);
            // One that comes late has its own time too, or it would read as if it were about what stands above it.
            var isTimed = noticed is null && !hangs;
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
            if (isTimed && head.PhotoAt > _newest) _newest = head.PhotoAt;
        }

        // Under a helper's rows the words begin where those rows do.
        if (isFound) _above = null;
        show(text);
        (_standing, _noticedLast) = (head, null);
        Remember(text.Leaves);
    }

    /// <summary>Whether this photo only shows the people again whom the person read of in the last one.</summary>
    private bool ShowsTheSame(PhotoHead head) => head.People is { } people && people == _people &&
                                                 Known is WhoIsThere.Somebody && _standing?.Number != head.Number;

    /// <summary>Shows what still waits.</summary>
    public void Release()
    {
        if (_notices is not [var notice, ..]) return;

        // One line stands for all that was noticed meanwhile.
        _notices.Clear();
        // Its photo has come, and shows only those the person knows to be there.
        if (_same is var (same, _) && notice.At <= same.PhotoAt && Known is WhoIsThere.Somebody)
        {
            notice.Take();
            return;
        }

        notice.Show(show);
        (_standing, _noticedLast, _newest) = (null, notice.At, notice.At);
        // Its photo may still come, and says whether nobody is there after all.
        if (Known is WhoIsThere.Nobody) Remember(WhoIsThere.Unsaid);
    }

    /// <summary>The person wants quiet, so what still waits is never shown.</summary>
    public void Drop()
    {
        _notices.ForEach(notice => notice.Take());
        _notices.Clear();
    }

    /// <summary>Who is there as the person knows it, unless they read that long ago.</summary>
    private WhoIsThere Known => clock.GetElapsedTime(_told.At) < ToldStandsFor ? _told.Who : WhoIsThere.Unsaid;

    private void Remember(WhoIsThere who) => _told = (who, clock.GetTimestamp());

    /// <summary>
    /// Ends all that was noticed before this photo of nobody. Only the first that wasn't there from the start is told.
    /// </summary>
    private void EndUpTo(PhotoHead head, string nobody)
    {
        var before = _notices.FindAll(one => one.At <= head.PhotoAt);
        var told = before.Find(one => !one.IsFromTheStart);
        foreach (var one in before) one.Take();
        _notices.RemoveAll(before.Contains);
        EndNotice(head, told?.Take(), nobody, told?.At);
    }

    /// <summary>
    /// Says that nobody is there behind what the sensor noticed, once until there is something else. After somebody was
    /// told of it says nothing, since only a line that they are gone may end that.
    /// </summary>
    private void EndNotice(PhotoHead head, string? noticed, string nobody, DateTimeOffset? at)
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
        (_standing, _noticedLast, _newest) = (head, null, at ?? _newest);
        Remember(WhoIsThere.Nobody);
    }

    /// <summary>The same lines with their photo's time, for a place where nothing says it yet.</summary>
    private ChatText Alone(PhotoHead head, ChatText text)
    {
        if (text.Hangs) return text with { Words = $"{head.Time}\n{text.Words}", Hangs = false };

        // A block never stands below a newer one as if it came after it.
        var isLate = head.PhotoAt < _newest && !text.Words.StartsWith(Earlier(""), StringComparison.Ordinal);
        var told = new ToldHoles(head.Time, isLate ? Earlier(text.Words) : text.Words);
        return text with { Words = MessageText.Format(AwakeUserText.Told, told) };
    }

    private static string Earlier(string said) => MessageText.Format(AwakeUserText.Earlier, new SawMoreHoles(said));

    private Func<ChatText, bool>? ShowAlone(ChatText text)
    {
        (_standing, _noticedLast, _people) = (null, null, null);
        // Words of something else, such as a photo that opened, don't change who is there.
        if (text.Leaves is not WhoIsThere.Unsaid || text.IsWarning) Remember(text.Leaves);
        return show(text);
    }

    /// <summary>Takes away all that was noticed before this photo, whose lines tell of it.</summary>
    private void TakeUpTo(PhotoHead head)
    {
        // The first one's words still go into those lines.
        foreach (var later in _notices.Skip(1).Where(one => one.At <= head.PhotoAt)) later.Take();
        _notices.RemoveAll(one => one.At <= head.PhotoAt);
    }

    /// <summary>
    /// No photo both looked at came in time. One that waits behind another, or while the last word is that nobody is
    /// there, waits on: whoever is seen and whatever goes wrong is told anyway.
    /// </summary>
    private void EndWait(HeldNotice? notice, ITimer? wait)
    {
        if (notice is null || !_notices.Contains(notice)) return;

        if (_notices[0] != notice || Known is WhoIsThere.Nobody)
        {
            wait?.Change(LongestWait, Timeout.InfiniteTimeSpan);
            return;
        }

        if (_half is var (head, nobody) && notice.At <= head.PhotoAt)
        {
            EndUpTo(head, nobody);
            return;
        }

        Release();
    }
}
