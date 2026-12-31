using Nagwag.Packs.Watch.Photos.Losing;

namespace Nagwag.Packs.Watch.Photos.Streaming.Following;

/// <summary>What one following of the Eye's queue goes by, and whom it tells.</summary>
/// <param name="CheckAsync">
/// What stands against asking the Eye, looked at before each ask and on each new line. An Eye that can't be reached is
/// tried again.
/// </param>
/// <param name="HearAsync">Gets each photo and each gap in order. The next one waits for it.</param>
/// <param name="PassOver">Hears how many numbers were passed over, since they are from before this began.</param>
/// <param name="MayMiss">Hears that photos may be lost which nobody can count, and why.</param>
/// <param name="Since">When it began, on the steady clock. No photo from before that is handed on.</param>
/// <param name="QuietChanges">
/// How often quiet was asked for or lifted by then. One that broke off goes on where it was only while that is the
/// same.
/// </param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record StreamRun(Func<CancellationToken, Task<StreamTrouble?>> CheckAsync,
    Func<StreamPart, Task> HearAsync, Action<long> PassOver, Action<LossCause> MayMiss, long Since, int QuietChanges);
