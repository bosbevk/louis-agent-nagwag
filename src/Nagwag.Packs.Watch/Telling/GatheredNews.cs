using Nagwag.Packs.Watch.Telling.Kinds;
using static Nagwag.Packs.Watch.Telling.Kinds.NewsRule;

namespace Nagwag.Packs.Watch.Telling;

/// <summary>Everything still waiting when one subject is due.</summary>
public sealed record GatheredNews(IReadOnlyList<GatheredNews.Entry> Entries)
{
    /// <summary>One subject as it stands now, with the time of its oldest count, or none for a change alone.</summary>
    public sealed record Entry(Subject About, int Count, EyeNews Now, DateTimeOffset? Since);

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
            return _standing;
        }

        /// <summary>A quiet spell ends a run, leaving any time already promised to a count in place.</summary>
        public void PassTime(TimeSpan now)
        {
            if (_ongoing || _last is not { } last || now - last < limits.FreshAfter) return;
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

        /// <summary>Withdraws just this movement, unless the person has already heard its count.</summary>
        public bool Remove(News.Walk movement)
        {
            if (_items.RemoveAll(item => item.News.Movement == movement) == 0) return false;
            _countDue = _items.MinBy(item => item.Due)?.Due;
            return true;
        }

        /// <summary>Whether this answer ends the trouble altogether.</summary>
        private static bool Ends(EyeNews kind) => kind is EyeNews.EyeHeard or EyeNews.MotionHeard or EyeNews.RadarHeard
            or EyeNews.BothHeard or EyeNews.OnlyRadarHeard or EyeNews.OnlyMotionHeard;

        /// <summary>Whether the trouble is new, or its end belongs to a line the person heard.</summary>
        public bool Tell(News news, TimeSpan now)
        {
            bool ends = Ends(news.Kind);
            bool partial = news.Kind is EyeNews.RadarHeardFirst or EyeNews.MotionHeardFirst;
            if ((ends || partial) && !_ongoing) return false;
            bool first = !_last.HasValue;
            _last = now;
            if (about == Subject.Photos)
            {
                if (!first) Count(news, now);
                return first;
            }

            bool begins = !ends && !partial;
            if (begins && !_ongoing) _hadLine = first;
            Hear(news);
            bool line = begins ? first : _hadLine;
            if (ends) _hadLine = false;
            if (line) Told();
            if (_told == _now) _changeDue = null;
            else _changeDue ??= now + limits.GatherAfter;
            if (begins && !line) Count(news, now);
            return line;
        }

        /// <summary>Gives this subject's part of a message and starts its next wait from this message.</summary>
        public Entry Gather(TimeSpan now)
        {
            var oldest = _items.MinBy(item => item.At);
            var entry = new Entry(about, _items.Count, _now, oldest?.News.When);
            _items.Clear();
            _countDue = null;
            Told();
            _hourDue = about != Subject.Both && now - _firstCounted >= limits.Hour ? now + limits.Hour : null;
            return entry;
        }
    }
}
