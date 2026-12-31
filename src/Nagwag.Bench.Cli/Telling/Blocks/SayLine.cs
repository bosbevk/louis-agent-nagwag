using Nagwag.Bench.Cli.Typing;
using Nagwag.Packs.Watch.Movements.Waking.Words;

namespace Nagwag.Bench.Cli.Telling.Blocks;

/// <summary>Says something in the chat, under all that was said before it. It never waits.</summary>
/// <param name="text">The line.</param>
/// <param name="offer">The photo it offers; none when it offers none.</param>
/// <param name="news">What the watchman's line is about, for the log; none for a line of the program's.</param>
/// <param name="head">What stands above it unless it does already; none when it needs nothing above it.</param>
internal delegate void SayLine(string text, ShownOffer? offer, AwakeNews? news = null, PhotoHead? head = null);
