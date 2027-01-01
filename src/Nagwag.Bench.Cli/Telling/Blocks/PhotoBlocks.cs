using Nagwag.Bench.Cli.Telling.Drawing;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Movements.Waking.Words.Helpers;

namespace Nagwag.Bench.Cli.Telling.Blocks;

/// <summary>
/// Shows who says what of each photo: one row for each helper, and the answer below them. Of a photo in which all see
/// nobody only that is said, behind what the sensor noticed.
/// </summary>
/// <param name="say">Where a line goes.</param>
/// <param name="clock">The time, and the person's own time of day.</param>
internal sealed class PhotoBlocks(SayLine say, TimeProvider clock)
{
    /// <summary>How long a photo's first row waits for the other answer, which decides what shape it has.</summary>
    internal static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(3);

    /// <summary>How many photos are remembered, since an answer may come some photos later.</summary>
    private const int MostKept = 16;

    private readonly Lock _gate = new();
    private readonly List<Block> _blocks = [];
    private readonly BlockWords _words = new(clock);
    private int _numbers;

    /// <summary>
    /// Takes in what a helper found, and shows it as soon as the photo's shape is known. What a helper finds later in
    /// the same photo gets no row of its own.
    /// </summary>
    public void Take(HelperFinding finding)
    {
        lock (_gate)
        {
            var block = Find(finding.PhotoAt) ?? Begin(finding.PhotoAt);
            if (finding.Sees is HelperSight.Somebody) block.Who = WhoIsThere.Somebody;
            if (finding.Who is HelperName.PersonFinder)
            {
                block.Finder = finding;
                block.Waiting = clock.CreateTimer(_ => ShowLate(block), null, LongestWait, Timeout.InfiniteTimeSpan);
                return;
            }

            if (block.Model is not null) return;

            block.Model = finding;
            var isFirst = !block.IsShown;
            if (isFirst && BlockWords.TellNobody(block.Finder, finding) is { } nobody)
            {
                block.EndWaiting();
                (block.IsShown, block.Who) = (true, WhoIsThere.Nobody);
                var isOfOne = block.Finder?.Sees is null or HelperSight.CannotTell;
                say(nobody, offer: null, head: block.Head with { EndsNotice = true, IsOfOne = isOfOne });
                return;
            }

            var found = BlockWords.TellFound(finding);
            var finder = isFirst && block.Finder is { } first ? $"{BlockWords.TellFound(first)}\n" : "";
            Show(block, $"{finder}{found}");
        }
    }

    /// <summary>
    /// Shows the answer about a photo under what was found in it. It does nothing for a photo no helper told of.
    /// </summary>
    /// <param name="news">What the person is told.</param>
    /// <param name="said">The same in words, without the time and the question.</param>
    /// <param name="offer">The photo it offers; none when it offers none.</param>
    public bool TryAnswer(AwakeNews news, string said, ShownOffer? offer)
    {
        lock (_gate)
        {
            if (news.Why is not null || news.PhotoAt is not { } at || Find(at) is not { } block) return false;

            ShowWaiting(block);
            var answer = BlockWords.TellAnswer(news, said);
            // A doubt under a photo of nobody is the other way round: somebody may be there after all.
            var isDoubt = block.Who is WhoIsThere.Nobody && answer.Voice is not ChatVoice.Sure;
            say(answer with { Leaves = isDoubt ? WhoIsThere.Somebody : block.Who }, offer, news, block.Head);
            return true;
        }
    }

    /// <summary>The person wants quiet, so what still waits is never shown.</summary>
    public void Hush()
    {
        lock (_gate) _blocks.ForEach(block => block.EndWaiting());
    }

    /// <summary>
    /// The other answer takes long. Whoever the finder sees is shown now, and anything else waits on, since it is no
    /// news by itself.
    /// </summary>
    private void ShowLate(Block block)
    {
        lock (_gate)
        {
            if (block.Finder?.Sees is HelperSight.Somebody) ShowWaiting(block);
        }
    }

    /// <summary>Shows the first row of a photo that still waits for the other answer.</summary>
    private void ShowWaiting(Block block)
    {
        if (block is { Waiting: not null, Finder: { } finder }) Show(block, BlockWords.TellFound(finder));
    }

    private void Show(Block block, string rows)
    {
        block.EndWaiting();
        block.IsShown = true;
        var found = new ChatText(rows)
        {
            Hangs = true,
            HasMore = block.Model is null,
            Leaves = block.Who
        };
        say(found, offer: null, head: block.Head with { People = block.CountPeople() });
    }

    private Block? Find(DateTimeOffset at) => _blocks.Find(block => block.Head.PhotoAt == at);

    private Block Begin(DateTimeOffset at)
    {
        var block = new Block(_words.HeadOf(at, ++_numbers));
        _blocks.Add(block);
        if (_blocks.Count > MostKept)
        {
            _blocks[0].EndWaiting();
            _blocks.RemoveAt(0);
        }

        return block;
    }

    /// <summary>One photo, and how much of it the person read.</summary>
    private sealed class Block(PhotoHead head)
    {
        public PhotoHead Head => head;
        public HelperFinding? Finder { get; set; }
        public HelperFinding? Model { get; set; }
        public bool IsShown { get; set; }

        /// <summary>Who is in it, going by all that was found so far.</summary>
        public WhoIsThere Who { get; set; }

        /// <summary>What ends the wait for the other answer; none while nothing waits.</summary>
        public ITimer? Waiting { get; set; }

        /// <summary>How many people all who answered see; none when nobody does, or when they don't agree.</summary>
        public int? CountPeople()
        {
            int?[] counts = [.. new[] { Finder, Model }.OfType<HelperFinding>().Select(one => one.People).Distinct()];
            return counts is [> 0 and var people] ? people : null;
        }

        public void EndWaiting()
        {
            Waiting?.Dispose();
            Waiting = null;
        }
    }
}
