using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Typing;

/// <summary>
/// The lines a person types, each looked at before the chat gets it. A yes for the whole chat never counts as one, and
/// the lines end once the Eye is no longer the one the chat opened with.
/// </summary>
/// <remarks>
/// Decorator over the console's own reader. Every question, order and answer reaches the framework's chat through that
/// reader, and the chat offers a program no other place to step in, so this is the one spot to hold a line back.
/// </remarks>
/// <param name="typed">Where the person types. It stays its owner's to close.</param>
/// <param name="opening">The read of the Eye's health the chat opened with.</param>
/// <param name="readHealth">Reads the Eye's health now.</param>
/// <param name="notes">Where the person is told that a yes for the whole chat didn't count.</param>
/// <seealso href="https://refactoring.guru/design-patterns/decorator">Decorator</seealso>
internal sealed class TypedLines(
    TextReader typed,
    HealthRead opening,
    Func<Task<HealthRead>> readHealth,
    TextWriter notes) : TextReader
{
    /// <summary>What the framework's question takes as a yes for the rest of the chat, in any case.</summary>
    private static readonly string[] YesForTheChat = ["a", "ForThisChat"];

    /// <summary>Whether the lines ended because another Eye, or none, answers now.</summary>
    public bool HasEnded { get; private set; }

    /// <summary>The next line for the chat; none once the person's input has ended, or the Eye changed.</summary>
    public override string? ReadLine()
    {
        if (HasEnded || typed.ReadLine() is not { } line) return null;
        if (YesForTheChat.Contains(line.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            notes.WriteLine(MessageText.Format(BenchUserText.NoYesForTheChat));
            return "";
        }

        if (string.IsNullOrWhiteSpace(line)) return line;

        // The chat's own read blocks its thread too, so there is nothing to await for.
        HasEnded = !readHealth().GetAwaiter().GetResult().IsSameEyeAs(opening);
        return HasEnded ? null : line;
    }
}
