namespace Nagwag.Packs.Watch.Movements.Looking;

/// <summary>What is known of a turn's cost.</summary>
/// <param name="Dollars">What its requests are known to have cost together, in US dollars.</param>
/// <param name="Unknown">How many requests ended with nobody knowing what they cost, as one that was cut off.</param>
/// <param name="HasPrice">Whether the model has a price at all.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0007-measure-every-request.md">the framework's ADR 0007: an unknown cost is unknown, never zero</seealso>
public sealed record TurnSpent(decimal Dollars, int Unknown = 0, bool HasPrice = true);
