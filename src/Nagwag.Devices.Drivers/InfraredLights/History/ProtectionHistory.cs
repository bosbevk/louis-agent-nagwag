using Nagwag.Devices.Drivers.InfraredLights.Notes;

namespace Nagwag.Devices.Drivers.InfraredLights.History;

/// <summary>
/// What the lights' protection keeps across a restart, saved whole each time: the generation recommissioning gave it,
/// whether the lights may be on, and the lockout, if one holds.
/// </summary>
/// <param name="Generation">Which recommissioning made this history, from 1 at installation.</param>
/// <param name="MayBeOn">The write-ahead marker: set before the lights go on, cleared once they are proved off.</param>
/// <param name="Lockout">The lockout that holds until a person recommissions, if any.</param>
public sealed record ProtectionHistory(int Generation, bool MayBeOn, ProtectionCause? Lockout)
{
    /// <summary>The history installation makes: the first generation, off, and nothing held.</summary>
    public static ProtectionHistory Installed { get; } = new(1, MayBeOn: false, Lockout: null);
}
