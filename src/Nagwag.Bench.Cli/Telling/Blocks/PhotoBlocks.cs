using Nagwag.Bench.Cli.Typing;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Movements.Waking.Words.Helpers;

namespace Nagwag.Bench.Cli.Telling.Blocks;

/// <summary>
/// Shows who says what of each photo: what every helper found under the photo's time and number, and the answer below
/// that. A photo in which all see nobody is one short line.
/// </summary>
/// <param name="say">Where a line goes.</param>
/// <param name="clock">The time, and the person's own time of day.</param>
internal sealed class PhotoBlocks(SayLine say, TimeProvider clock)
{
    /// <summary>How long a photo's first line waits for the other answer, which decides what shape it has.</summary>
    internal static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(3);

    /// <summary>How many photos are remembered, since an answer may come some photos later.</summary>
    private const int MostKept = 16;

    private readonly Lock _gate = new();
    private readonly List<Block> _blocks = [];
    private readonly BlockWords _words = new(clock);
    private int _numbers;

    /// <summary>Takes in what a helper found, and shows it as soon as the photo's shape is known.</summary>
    public void Take(HelperFinding finding)
    {
        lock (_gate)
        {
            var block = Find(finding.PhotoAt) ?? Begin(finding.PhotoAt);
            if (finding.Who is HelperName.PersonFinder)
            {
                block.Finder = finding;
                block.Waiting = clock.CreateTimer(_ => ShowLate(block), null, LongestWait, Timeout.InfiniteTimeSpan);
                return;
            }

            var isFirst = !block.IsShown;
            if (isFirst && _words.TellNobody(block.At, block.Head.Number, block.Finder, finding) is { } nobody)
            {
                block.EndWaiting();
                block.IsShown = true;
                say(nobody, offer: null);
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
            say(BlockWords.TellAnswer(news, said), offer, news, block.Head);
            return true;
        }
    }

    /// <summary>The person wants quiet, so what still waits is never shown.</summary>
    public void Hush()
    {
        lock (_gate) _blocks.ForEach(block => block.EndWaiting());
    }

    private void ShowLate(Block block)
    {
        lock (_gate) ShowWaiting(block);
    }

    /// <summary>Shows the first line of a photo that still waits for the other answer.</summary>
    private void ShowWaiting(Block block)
    {
        if (block is { Waiting: not null, Finder: { } finder }) Show(block, BlockWords.TellFound(finder));
    }

    private void Show(Block block, string rows)
    {
        block.EndWaiting();
        block.IsShown = true;
        say(rows, offer: null, head: block.Head);
    }

    private Block? Find(DateTimeOffset at) => _blocks.Find(block => block.At == at);

    private Block Begin(DateTimeOffset at)
    {
        var block = new Block(at, _words.HeadOf(at, ++_numbers));
        _blocks.Add(block);
        if (_blocks.Count > MostKept)
        {
            _blocks[0].EndWaiting();
            _blocks.RemoveAt(0);
        }

        return block;
    }

    /// <summary>One photo, and how much of it the person read.</summary>
    private sealed class Block(DateTimeOffset at, PhotoHead head)
    {
        public DateTimeOffset At => at;
        public PhotoHead Head => head;
        public HelperFinding? Finder { get; set; }
        public bool IsShown { get; set; }

        /// <summary>What ends the wait for the other answer; none while nothing waits.</summary>
        public ITimer? Waiting { get; set; }

        public void EndWaiting()
        {
            Waiting?.Dispose();
            Waiting = null;
        }
    }
}
