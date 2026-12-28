using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Frames;

/// <summary>
/// The state a picture was taken in and that state's generation, as the call that took it was let in under, and whether
/// it had settings of its own. It stays with the picture, so what happened since never changes how it was taken.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record FrameStamp(OperatingState State, long Generation, bool IsAdjusted)
{
    /// <summary>The stamp of a picture taken under this ticket, with settings of its own or not.</summary>
    public static FrameStamp Of(StateTicket ticket, bool isAdjusted) =>
        new(ticket.State, ticket.Generation, isAdjusted);
}
