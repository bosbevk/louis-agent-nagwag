namespace Nagwag.Packs.Watch.Movements.Holding;

/// <summary>
/// Why a movement brought no photo, though nothing went wrong with one. But for quiet the camera wasn't even asked.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum PhotoHold
{
    /// <summary>No photo can be opened or kept on this computer.</summary>
    NoScreen,

    /// <summary>Its time was over before its turn came, or before the Eye had said how it is.</summary>
    NoTurn,

    /// <summary>The Eye said how it is, and then couldn't be reached to ask its camera.</summary>
    EyeLost,

    /// <summary>The Eye's health couldn't be read just now.</summary>
    HealthUnread,

    /// <summary>It couldn't be read when the chat opened, so nobody knows whether this is still the same Eye.</summary>
    OpeningUnread,

    /// <summary>Another Eye answers now than the one the chat opened with.</summary>
    AnotherEye,

    /// <summary>The Eye doesn't say that its camera is a pretend one, and this photo would open by itself.</summary>
    RealCamera,

    /// <summary>The Eye has opened no event at all since it started.</summary>
    NoEvent,

    /// <summary>The Eye's newest event had its one try already, or was there before the chat was.</summary>
    UsedEvent,

    /// <summary>The person asked for quiet meanwhile, so no photo is shown, not even one already taken.</summary>
    Quiet
}
