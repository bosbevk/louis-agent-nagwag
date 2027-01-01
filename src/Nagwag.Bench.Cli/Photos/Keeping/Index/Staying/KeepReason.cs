namespace Nagwag.Bench.Cli.Photos.Keeping.Index.Staying;

/// <summary>Why a photo of an event stays, or that nothing in it keeps it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum KeepReason
{
    /// <summary>A person is in it.</summary>
    Person,

    /// <summary>A person may be in it, however weak the sign of them is.</summary>
    MaybePerson,

    /// <summary>An animal is in it.</summary>
    Animal,

    /// <summary>A vehicle in it comes, drives or goes, or may do so.</summary>
    MovingVehicle,

    /// <summary>The person asked for it.</summary>
    AskedFor,

    /// <summary>The person finder or the Looking agent didn't look at all of it, or couldn't tell.</summary>
    NotChecked,

    /// <summary>Both looked, and nothing in it keeps it.</summary>
    Nothing
}
