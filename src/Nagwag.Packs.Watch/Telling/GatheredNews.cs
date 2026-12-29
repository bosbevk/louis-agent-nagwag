using Nagwag.Packs.Watch.Telling.Kinds;
using static Nagwag.Packs.Watch.Telling.Kinds.NewsRule;

namespace Nagwag.Packs.Watch.Telling;

/// <summary>Everything still waiting when one subject is due.</summary>
public sealed record GatheredNews(IReadOnlyList<GatheredNews.Entry> Entries)
{
    /// <summary>One subject as it stands now, with the time of its oldest count, or none for a change alone.</summary>
    public sealed record Entry(Subject About, int Count, EyeNews Now, DateTimeOffset? Since)
    {
        /// <summary>The newest time of what is counted, or none for a change alone.</summary>
        public DateTimeOffset? LastAt { get; init; }
    }

    /// <summary>One occurrence that can still leave a count when a line tells it instead.</summary>
    internal sealed record Item(News News, TimeSpan At, TimeSpan Due);

    /// <summary>What still waits for one subject, and what the person has already heard about it.</summary>
    internal sealed class Waiting(Subject about, LineLimits limits)
    {
        private readonly List<Item> _items = [];
        private TimeSpan? _last;
        private TimeSpan? _firstCounted;
        private TimeSpan? _hourDue;
        private TimeSpan? _countDue;
        private TimeSpan? _changeDue;
        private EyeNews _now;
        private EyeNews _told;
        private News? _standing;
        private bool _ongoing;
        private bool _hadLine;

        // What the last text told of this subject, for as long as the screen may still hold that text back: the
        // occurrences in it, what the person had really heard before it, and whether it told how the subject stands.
        private readonly List<Item> _given = [];
        private EyeNews _shown;
        private bool _gaveChange;

        // The same of the text before that one, whose place the last text takes.
        private readonly HashSet<Item> _before = new(ReferenceEqualityComparer.Instance);
        private EyeNews _toldBefore;

        /// <summary>Whether this subject has something left to tell.</summary>
        public bool HasNews => _items.Count > 0 || _changeDue.HasValue;

        /// <summary>Whether this subject can start a message now.</summary>
        public bool Due(TimeSpan now) => _changeDue <= now || _countDue <= now;

        /// <summary>Whether this trouble is still with us.</summary>
        public bool Ongoing => _ongoing;

        /// <summary>How this subject stands, even during quiet.</summary>
        public EyeNews Now => _now;

        /// <summary>When the first loss began whose end the person has yet to hear.</summary>
        public DateTimeOffset? LostSince { get; private set; }

        /// <summary>Quiet drops unsaid news and ends the run for anything it stops.</summary>
        public void Hush()
        {
            if (!For(_now).QuietStops) return;
            _items.Clear();
            _countDue = null;
            _changeDue = null;
            _hadLine = false;
            ForgetRun();
        }

        /// <summary>The last text was on the screen, so nothing in it can be taken back any more.</summary>
        public void Shown()
        {
            _given.Clear();
            _shown = _told;
            _gaveChange = false;
        }

        /// <summary>The last text still waits, so what it told of this subject waits here again.</summary>
        public void TakeBack(TimeSpan now)
        {
            _before.Clear();
            _before.UnionWith(_given);
            _toldBefore = _told;
            WaitAgain(_given, now);
            _told = _shown;
            if (_gaveChange && _told != _now) _changeDue ??= now;
            _gaveChange = false;
        }

        /// <summary>Leaves out what was in the text before the last one, since the person has just read that.</summary>
        public void KeepTheNew(TimeSpan now)
        {
            _given.RemoveAll(_before.Contains);
            WaitAgain(_given, now);
            _told = _shown = _toldBefore;
            if (_gaveChange && _told != _now) _changeDue ??= now;
            _gaveChange = false;
        }

        /// <summary>A line tells this one now, and it joins the count should that line still wait later.</summary>
        public void Give(News news, TimeSpan at)
        {
            _now = news.Kind;
            _given.Add(new Item(news, at, at));
        }

        /// <summary>Puts these in front of what waits, due at once.</summary>
        private void WaitAgain(List<Item> given, TimeSpan now)
        {
            if (given.Count == 0) return;
            _firstCounted ??= given[0].At;
            _items.InsertRange(0, given);
            _countDue = now;
            given.Clear();
        }

        /// <summary>Remembers a change of hearing even when the person asked for quiet.</summary>
        public void Hear(News news)
        {
            bool lost = !Ends(news.Kind);
            if (lost) LostSince ??= news.When;
            if (_now != news.Kind)
            {
                if (lost && _ongoing && _standing is { } first) news = news with { When = first.When };
                _standing = news;
            }
            _now = news.Kind;
            _ongoing = lost;
        }

        /// <summary>When a sensor comes back with the other, its own trouble ends too.</summary>
        public void Together(News news, TimeSpan now)
        {
            Hear(news);
            if (!_ongoing && _last.HasValue) _last = now;
            if (!_ongoing) _hadLine = false;
        }

        /// <summary>Remembers what the person heard and forgets a loss once its end was told.</summary>
        public void Told()
        {
            _told = _now;
            if (Ends(_now)) LostSince = null;
            _changeDue = null;
        }

        /// <summary>A line at listen means the end of the pair's trouble gets a line too.</summary>
        public void Renew()
        {
            Told();
            _hadLine = true;
        }

        /// <summary>When listening resumes, tell a loss from its start, or close a loss the person heard of.</summary>
        public News? Resume(TimeSpan now)
        {
            if (_standing is null || !_standing.Rule.QuietStops) return null;
            if (!_ongoing && _told is not (EyeNews.MotionLost or EyeNews.RadarLost)) return null;
            if (_ongoing) _last = now;
            _hadLine = _ongoing;
            Told();
            _gaveChange = true;
            return _standing;
        }

        /// <summary>A quiet spell ends a run, leaving any time already promised to a count in place.</summary>
        public void PassTime(TimeSpan now)
        {
            var freshAfter = about is Subject.Eye ? LineLimits.EyeFreshAfter : limits.FreshAfter;
            if (_ongoing || _last is not { } last || now - last < freshAfter) return;
            ForgetRun();
        }

        /// <summary>Starts the next occurrence afresh without moving a message already due.</summary>
        private void ForgetRun()
        {
            _firstCounted = null;
            _hourDue = null;
            _last = null;
        }

        /// <summary>The sensor saw a movement, alone or with the other.</summary>
        public void Notice(TimeSpan now) => _last = now;

        /// <summary>Holds one more occurrence until a message takes it or a line tells it.</summary>
        public void Count(News news, TimeSpan now)
        {
            _now = news.Kind;
            _firstCounted ??= now;
            var item = new Item(news, now, _hourDue ?? now + limits.GatherAfter);
            _items.Add(item);
            if (!_countDue.HasValue || item.Due < _countDue) _countDue = item.Due;
        }

        /// <summary>Withdraws what fits, unless the person has already heard its count.</summary>
        public bool Remove(Predicate<News> which)
        {
            if (_items.RemoveAll(item => which(item.News)) == 0) return false;
            _countDue = _items.MinBy(item => item.Due)?.Due;
            return true;
        }

        /// <summary>Whether this answer ends the trouble altogether.</summary>
        private static bool Ends(EyeNews kind) => kind is EyeNews.EyeHeard or EyeNews.MotionHeard or EyeNews.RadarHeard
            or EyeNews.BothHeard or EyeNews.OnlyRadarHeard or EyeNews.OnlyMotionHeard;

        /// <summary>Whether the trouble is new, or its end belongs to a line the person heard.</summary>
        /// <param name="news">What went wrong or right again.</param>
        /// <param name="now">The steady time.</param>
        /// <param name="counts">Whether it gets no line of its own, since the last text still waits.</param>
        public bool Tell(News news, TimeSpan now, bool counts)
        {
            bool ends = Ends(news.Kind);
            bool partial = news.Kind is EyeNews.RadarHeardFirst or EyeNews.MotionHeardFirst;
            if ((ends || partial) && !_ongoing) return false;
            bool first = !_last.HasValue;
            _last = now;
            if (about == Subject.Photos)
            {
                if (first && !counts) Give(news, now);
                else Count(news, now);
                return first && !counts;
            }

            bool begins = !ends && !partial;
            if (begins && !_ongoing) _hadLine = first;
            Hear(news);
            bool line = !counts && (begins ? first : _hadLine);
            if (ends) _hadLine = false;
            if (line)
            {
                Told();
                _gaveChange = true;
                if (begins) Give(news, now);
            }

            if (_told == _now) _changeDue = null;
            else _changeDue ??= now + limits.GatherAfter;
            if (begins && !line) Count(news, now);
            return line;
        }

        /// <summary>Gives this subject's part of a message and starts its next wait from this message.</summary>
        public Entry Gather(TimeSpan now)
        {
            var oldest = _items.MinBy(item => item.At);
            // One line that waited here may stand for several movements, and each of them counts.
            var entry = new Entry(about, _items.Sum(item => item.News.Times), _now, oldest?.News.When)
            {
                LastAt = _items.Max(item => (DateTimeOffset?)(item.News.LastAt ?? item.News.When))
            };
            _given.AddRange(_items);
            _gaveChange = _standing is not null;
            _items.Clear();
            _countDue = null;
            Told();
            _hourDue = about != Subject.Both && now - _firstCounted >= limits.Hour ? now + limits.Hour : null;
            return entry;
        }
    }
}
