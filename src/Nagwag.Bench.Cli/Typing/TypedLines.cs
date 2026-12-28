using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Typing;

/// <summary>
/// The lines a person types, each looked at before the chat gets it. They end once the Eye is no longer the one the
/// chat opened with.
/// </summary>
/// <remarks>
/// Decorator over the console's own reader. Every question, order and answer reaches the framework's chat through that
/// reader, and the chat offers a program no other place to step in, so this is the one spot to hold a line back.
/// </remarks>
/// <param name="typed">Where the person types. It stays its owner's to close.</param>
/// <param name="opening">The read of the Eye's health the chat opened with.</param>
/// <param name="readHealth">Reads the Eye's health now.</param>
/// <seealso href="https://refactoring.guru/design-patterns/decorator">Decorator</seealso>
internal sealed class TypedLines(TextReader typed, HealthRead opening, Func<Task<HealthRead>> readHealth) : TextReader
{
    private bool _wasAsked;

    /// <summary>What happens once, as the chat waits for its first line, so when it is open.</summary>
    public Action WhenFirstAsked { get; init; } = () => { };

    /// <summary>Whether the lines ended because another Eye, or none, answers now.</summary>
    public bool HasEnded { get; private set; }

    /// <summary>The next line for the chat; none once the person's input has ended, or the Eye changed.</summary>
    public override string? ReadLine()
    {
        if (!_wasAsked) WhenFirstAsked();
        _wasAsked = true;

        if (HasEnded || typed.ReadLine() is not { } line) return null;
        if (string.IsNullOrWhiteSpace(line)) return line;

        // The chat's own read blocks its thread too, so there is nothing to await for.
        HasEnded = !readHealth().GetAwaiter().GetResult().IsSameEyeAs(opening);
        return HasEnded ? null : line;
    }
}
