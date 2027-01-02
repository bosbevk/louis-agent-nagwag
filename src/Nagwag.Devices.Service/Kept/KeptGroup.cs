using Nagwag.Devices.Contract.Kept;

namespace Nagwag.Devices.Service.Kept;

/// <summary>
/// What one read of a watch's photos gives: the photos after a number, and every number in between that has none. Each
/// number it covers is in exactly one of the two.
/// </summary>
/// <param name="Start">
/// The start these numbers are of. Another one than the reader last saw means that the Eye was started again.
/// </param>
/// <param name="Pictures">The photos, in the order they were taken.</param>
/// <param name="Gaps">The numbers without a photo, in the same order, each run with its reason.</param>
/// <param name="ReadUpTo">
/// The last number this read covers, to ask after next time. None when the start has nothing to tell yet.
/// </param>
/// <param name="FirstHeld">The oldest photo still held, with a strip or not yet, or none when none is.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record KeptGroup(
    StartName Start,
    IReadOnlyList<KeptPicture> Pictures,
    IReadOnlyList<KeptGap> Gaps,
    KeptNumber? ReadUpTo,
    KeptNumber? FirstHeld);
